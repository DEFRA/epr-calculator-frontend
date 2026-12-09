using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;
using Moq;

namespace EPR.Calculator.Frontend.UnitTests.Services;

[TestClass]
public class EprCalculatorApiServiceTests
{
    private const string BaseApiUrl = "https://calculator-api.local/";
    private const string DefaultScopes = "scope.read scope.write";
    private const string AccessToken = "access-token";

    private Mock<IHttpClientFactory> _httpClientFactory = null!;
    private HttpClient _httpClient = null!;
    private CapturingMessageHandler _messageHandler = null!;
    private Mock<ITokenAcquisition> _tokenAcquisition = null!;
    private EprCalculatorApiService _service = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        _messageHandler = new CapturingMessageHandler();
        _httpClient = new HttpClient(_messageHandler);

        _httpClientFactory = new Mock<IHttpClientFactory>();
        _httpClientFactory
            .Setup(factory => factory.CreateClient(It.IsAny<string>()))
            .Returns(_httpClient);

        _tokenAcquisition = new Mock<ITokenAcquisition>();
        _tokenAcquisition
            .Setup(token => token.GetAccessTokenForUserAsync(
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<TokenAcquisitionOptions>()))
            .ReturnsAsync(AccessToken);

        _service = CreateService();
    }

    [TestMethod]
    public async Task CallApi_BuildsRequestWithQueryBodyAndAuthorization()
    {
        // Arrange
        const string relativePath = "v1/calculatorRuns";
        var queryParams = new Dictionary<string, string?>
        {
            ["status"] = "open",
            ["page"] = "2",
        };
        var body = new TestRequestBody { RunName = "Billing Run 2026" };
        _messageHandler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.Accepted);

        // Act
        var response = await _service.CallApi(HttpMethod.Post, relativePath, queryParams, body);

        // Assert
        Assert.AreEqual(HttpStatusCode.Accepted, response.StatusCode);
        Assert.IsNotNull(_messageHandler.LastRequest);
        Assert.AreEqual(HttpMethod.Post, _messageHandler.LastRequest!.Method);
        Assert.AreEqual("/v1/calculatorRuns", _messageHandler.LastRequest.RequestUri?.AbsolutePath);

        var parsedQuery = QueryHelpers.ParseQuery(_messageHandler.LastRequest.RequestUri?.Query ?? string.Empty);
        Assert.AreEqual("open", parsedQuery["status"].ToString());
        Assert.AreEqual("2", parsedQuery["page"].ToString());

        var requestBodyJson = await _messageHandler.LastRequest.Content!.ReadAsStringAsync();
        var requestBody = JsonSerializer.Deserialize<TestRequestBody>(
            requestBodyJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.IsNotNull(requestBody);
        Assert.AreEqual("Billing Run 2026", requestBody.RunName);

        Assert.IsTrue(_httpClient.DefaultRequestHeaders.Contains("Authorization"));
        Assert.AreEqual("Bearer access-token", _httpClient.DefaultRequestHeaders.GetValues("Authorization").Single());

        _tokenAcquisition.Verify(token => token.GetAccessTokenForUserAsync(
            It.Is<IEnumerable<string>>(scopes => scopes.SequenceEqual(new[] { "scope.read", "scope.write" })),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<ClaimsPrincipal>(),
            It.IsAny<TokenAcquisitionOptions>()), Times.Once);
    }

    [TestMethod]
    public async Task CallApi_DoesNotAcquireToken_WhenAuthorizationHeaderAlreadyExists()
    {
        // Arrange
        _httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer pre-existing-token");
        _messageHandler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.OK);

        // Act
        var response = await _service.CallApi(HttpMethod.Get, "v1/calculatorRuns/45");

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        _tokenAcquisition.Verify(token => token.GetAccessTokenForUserAsync(
            It.IsAny<IEnumerable<string>>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<ClaimsPrincipal>(),
            It.IsAny<TokenAcquisitionOptions>()), Times.Never);
    }

    [TestMethod]
    public async Task CallApi_ThrowsException_WhenScopesAreMissing()
    {
        // Arrange
        var serviceWithoutScopes = CreateService(BuildConfiguration(string.Empty));

        // Act
        var action = async () => await serviceWithoutScopes.CallApi(HttpMethod.Get, "v1/calculatorRuns/45");

        // Assert
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(action);
    }

    [TestMethod]
    public async Task Get_ReturnsDeserializedPayload_WhenResponseIsSuccessful()
    {
        // Arrange
        var expectedPayload = new TestResponseBody { Id = 11, Name = "run-11" };
        _messageHandler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(expectedPayload),
        };

        // Act
        var result = await _service.Get<TestResponseBody>("v1/calculatorRuns/11");

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(11, result.Id);
        Assert.AreEqual("run-11", result.Name);
    }

    [TestMethod]
    public async Task Get_ReturnsNull_WhenResponseIsNotSuccessful()
    {
        // Arrange
        _messageHandler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.BadRequest);

        // Act
        var result = await _service.Get<TestResponseBody>("v1/calculatorRuns/11");

        // Assert
        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task DeleteCalculatorRun_Throws_WhenApiReturnsFailure()
    {
        // Arrange
        _messageHandler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.InternalServerError);

        // Act
        var action = async () => await _service.DeleteCalculatorRun(78);

        // Assert
        await Assert.ThrowsExceptionAsync<HttpRequestException>(action);
        Assert.IsNotNull(_messageHandler.LastRequest);
        Assert.AreEqual(HttpMethod.Delete, _messageHandler.LastRequest!.Method);
        Assert.AreEqual("/v1/calculatorRuns/78", _messageHandler.LastRequest.RequestUri?.AbsolutePath);
    }

    [TestMethod]
    public async Task DeleteCalculatorRun_SendsDeleteRequest_WhenApiReturnsSuccess()
    {
        // Arrange
        _messageHandler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.NoContent);

        // Act
        await _service.DeleteCalculatorRun(78);

        // Assert
        Assert.IsNotNull(_messageHandler.LastRequest);
        Assert.AreEqual(HttpMethod.Delete, _messageHandler.LastRequest!.Method);
        Assert.AreEqual("/v1/calculatorRuns/78", _messageHandler.LastRequest.RequestUri?.AbsolutePath);
    }

    [TestMethod]
    public async Task GetBillingDecisions_AsksForOneRecordWithASearchQuery_AndReturnsTheRunTotals()
    {
        // Arrange
        string? body = null;
        _messageHandler.ResponseFactory = request =>
        {
            body = request.Content!.ReadAsStringAsync().Result;
            return JsonResponse(HttpStatusCode.OK, new ProducerBillingInstructionsResponseDto
            {
                TotalAcceptedRecords = 3, TotalRejectedRecords = 2, TotalNoactionRecords = 1, TotalPendingRecords = 4
            });
        };

        // Act
        var decisions = await _service.GetBillingDecisions(78);

        // Assert
        Assert.AreEqual(HttpMethod.Post, _messageHandler.LastRequest!.Method);
        Assert.AreEqual("/v1/producerBillingInstructions/78", _messageHandler.LastRequest.RequestUri?.AbsolutePath);
        using var json = JsonDocument.Parse(body!);
        Assert.AreEqual(JsonValueKind.Object, json.RootElement.GetProperty("searchQuery").ValueKind);
        Assert.AreEqual(1, json.RootElement.GetProperty("pageSize").GetInt32());
        Assert.AreEqual(new BillingDecisionsViewModel { Accepted = 3, Rejected = 2, NoAction = 1, Pending = 4 }, decisions);
    }

    [TestMethod]
    public async Task GetBillingDecisions_Throws_WhenApiReturnsFailure()
    {
        // Arrange
        _messageHandler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.InternalServerError);

        // Act & Assert
        await Assert.ThrowsExceptionAsync<HttpRequestException>(() => _service.GetBillingDecisions(78));
    }

    [TestMethod]
    public async Task GetCalculatorRun_ByRunId_ReturnsDeserializedRun_WhenResponseIsSuccessful()
    {
        // Arrange
        var expectedRun = new CalculatorRunDto { RunId = 42, RunName = "Billing Run 42" };
        _messageHandler.ResponseFactory = _ => JsonResponse(HttpStatusCode.OK, expectedRun);

        // Act
        var result = await _service.GetCalculatorRun(42);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(42, result.RunId);
        Assert.AreEqual("Billing Run 42", result.RunName);
        Assert.IsNotNull(_messageHandler.LastRequest);
        Assert.AreEqual("/v1/calculatorRuns/42", _messageHandler.LastRequest!.RequestUri?.AbsolutePath);
    }

    [TestMethod]
    [DataRow("2026-09-10T10:57:49", DisplayName = "A missing offset is assumed to be UTC")]
    [DataRow("2026-09-10T10:57:49Z", DisplayName = "A UTC offset is preserved")]
    [DataRow("2026-09-10T11:57:49+01:00", DisplayName = "A non-UTC offset is converted to UTC")]
    public async Task GetCalculatorRun_ReturnsUtcDateTimes(string timestamp)
    {
        // Arrange
        var expected = new DateTime(2026, 9, 10, 10, 57, 49, DateTimeKind.Utc);
        _messageHandler.ResponseFactory = _ => RawJsonResponse(
            $"{{\"runId\":42,\"createdAt\":\"{timestamp}\",\"updatedAt\":\"{timestamp}\"}}");

        // Act
        var result = await _service.GetCalculatorRun(42);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(DateTimeKind.Utc, result.CreatedAt.Kind);
        Assert.AreEqual(expected, result.CreatedAt);
        Assert.IsNotNull(result.UpdatedAt);
        Assert.AreEqual(DateTimeKind.Utc, result.UpdatedAt.Value.Kind);
        Assert.AreEqual(expected, result.UpdatedAt.Value);
    }

    [TestMethod]
    public async Task FindCalculatorRuns_ReturnsUtcDateTimes_WhenApiOmitsTimeZoneInformation()
    {
        // Arrange
        _messageHandler.ResponseFactory = _ => RawJsonResponse(
            "{\"records\":[{\"runId\":1,\"createdAt\":\"2026-09-10T10:57:49\"}],\"totalRecords\":1,\"page\":1,\"pageSize\":10}");

        // Act
        var result = await _service.FindCalculatorRuns(new RelativeYear(2026), 1, 10, CalculatorRunsSort.Newest);

        // Assert
        Assert.AreEqual(1, result.Records.Count);
        Assert.AreEqual(DateTimeKind.Utc, result.Records[0].CreatedAt.Kind);
        Assert.AreEqual(new DateTime(2026, 9, 10, 10, 57, 49, DateTimeKind.Utc), result.Records[0].CreatedAt);
    }

    [TestMethod]
    public async Task FindCalculatorRuns_ReturnsRuns_WhenResponseIsSuccessful()
    {
        // Arrange
        var relativeYear = new RelativeYear(2026);
        var expectedRuns = new CalculatorRunsPageDto
        {
            Records =
            [
                new CalculatorRunDto { RunId = 1, RunName = "run-1" },
                new CalculatorRunDto { RunId = 2, RunName = "run-2" },
            ],
            TotalRecords = 27,
            PageNumber = 2,
            PageSize = 25
        };
        _messageHandler.ResponseFactory = _ => JsonResponse(HttpStatusCode.OK, expectedRuns);

        // Act
        var result = await _service.FindCalculatorRuns(relativeYear, 2, 25, CalculatorRunsSort.Oldest);

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 2 }, result.Records.Select(run => run.RunId).ToArray());
        Assert.AreEqual(27, result.TotalRecords);
        Assert.IsNotNull(_messageHandler.LastRequest);
        Assert.AreEqual(HttpMethod.Get, _messageHandler.LastRequest!.Method);
        Assert.AreEqual("/v1/calculatorRuns", _messageHandler.LastRequest.RequestUri?.AbsolutePath);

        var query = QueryHelpers.ParseQuery(_messageHandler.LastRequest.RequestUri!.Query);
        Assert.AreEqual(relativeYear.ToString(), query["relativeYear"].ToString());
        Assert.AreEqual("2", query["pageNumber"].ToString());
        Assert.AreEqual("25", query["pageSize"].ToString());
        Assert.AreEqual("Oldest", query["sort"].ToString());
    }

    [TestMethod]
    public async Task FindCalculatorRuns_ReturnsEmptyList_WhenResponseIsNotSuccessful()
    {
        // Arrange
        _messageHandler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.InternalServerError);

        // Act
        var result = await _service.FindCalculatorRuns(new RelativeYear(2026), 3, 10, CalculatorRunsSort.Newest);

        // Assert
        Assert.AreEqual(0, result.Records.Count);
        Assert.AreEqual(0, result.TotalRecords);
        Assert.AreEqual(3, result.PageNumber);
    }

    [TestMethod]
    public async Task CheckIfRunNameExists_True_WhenFound()
    {
        // Arrange
        var expectedRuns = new CalculatorRunsPageDto
        {
            Records = [new CalculatorRunDto { RunId = 1, RunName = "run-1" }],
            TotalRecords = 1,
            PageNumber = 1,
            PageSize = 1
        };
        _messageHandler.ResponseFactory = _ => JsonResponse(HttpStatusCode.OK, expectedRuns);

        // Act
        var runExists = await _service.CheckIfRunNameExists("run-1");

        // Assert
        Assert.IsTrue(runExists);
        Assert.IsNotNull(_messageHandler.LastRequest);
        Assert.AreEqual(HttpMethod.Get, _messageHandler.LastRequest!.Method);
        Assert.AreEqual("/v1/calculatorRuns", _messageHandler.LastRequest.RequestUri?.AbsolutePath);

        var query = QueryHelpers.ParseQuery(_messageHandler.LastRequest.RequestUri!.Query);
        Assert.AreEqual("run-1", query["runName"].ToString());
        Assert.AreEqual("true", query["includeDeleted"].ToString());
        Assert.AreEqual("1", query["pageSize"].ToString());
    }

    [TestMethod]
    public async Task CheckIfRunNameExists_False_WhenNotFound()
    {
        // Arrange
        var expectedRuns = new CalculatorRunsPageDto { PageNumber = 1, PageSize = 1 };
        _messageHandler.ResponseFactory = _ => JsonResponse(HttpStatusCode.OK, expectedRuns);

        // Act
        var runExists = await _service.CheckIfRunNameExists("run-1");

        // Assert
        Assert.IsFalse(runExists);
    }

    [TestMethod]
    public async Task FindRelativeYears_ReturnsYears_WhenResponseIsSuccessful()
    {
        // Arrange
        var expectedYears = new[] { new RelativeYear(2025), new RelativeYear(2026) };
        _messageHandler.ResponseFactory = _ => JsonResponse(HttpStatusCode.OK, expectedYears);

        // Act
        var result = await _service.FindRelativeYears();

        // Assert
        CollectionAssert.AreEqual(new[] { 2025, 2026 }, result.Select(year => year.Value).ToArray());
        Assert.IsNotNull(_messageHandler.LastRequest);
        Assert.AreEqual(HttpMethod.Get, _messageHandler.LastRequest!.Method);
        Assert.AreEqual("/v1/RelativeYears", _messageHandler.LastRequest.RequestUri?.AbsolutePath);
    }

    [TestMethod]
    public async Task FindRelativeYears_ReturnsEmptyList_WhenResponseIsNotSuccessful()
    {
        // Arrange
        _messageHandler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

        // Act
        var result = await _service.FindRelativeYears();

        // Assert
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task CallApi_ThrowsChallengeException_WhenInteractiveSignInIsRequired()
    {
        // Arrange
        _tokenAcquisition
            .Setup(token => token.GetAccessTokenForUserAsync(
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<TokenAcquisitionOptions>()))
            .ThrowsAsync(new MsalUiRequiredException("ui_required", "Interaction required"));

        // Act
        var action = async () => await _service.CallApi(HttpMethod.Get, "v1/calculatorRuns/45");

        // Assert
        await Assert.ThrowsExceptionAsync<MicrosoftIdentityWebChallengeUserException>(action);
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, object payload)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = JsonContent.Create(payload),
        };
    }

    private static HttpResponseMessage RawJsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
    }

    private static IConfiguration BuildConfiguration(string? scopes = DefaultScopes)
    {
        var values = new Dictionary<string, string?>
        {
            ["EprCalculatorApiService:BaseUrl"] = BaseApiUrl,
            ["DownstreamApi:Scopes"] = scopes,
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    private EprCalculatorApiService CreateService(IConfiguration? configuration = null)
    {
        return new EprCalculatorApiService(
            configuration ?? BuildConfiguration(),
            NullLogger<EprCalculatorApiService>.Instance,
            _httpClientFactory.Object,
            _tokenAcquisition.Object);
    }

    private sealed class TestRequestBody
    {
        public string RunName { get; init; } = string.Empty;
    }

    private sealed class TestResponseBody
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    private sealed class FindCalculatorRunsRequestBody
    {
        public int RelativeYear { get; init; }
    }

    private sealed class CapturingMessageHandler : HttpMessageHandler
    {
        public Func<HttpRequestMessage, HttpResponseMessage> ResponseFactory { get; set; } =
            _ => new HttpResponseMessage(HttpStatusCode.OK);

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(ResponseFactory(request));
        }
    }
}
