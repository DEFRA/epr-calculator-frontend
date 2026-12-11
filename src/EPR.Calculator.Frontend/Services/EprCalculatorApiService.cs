using System.Globalization;
using System.Text.Json;
using EPR.Calculator.Frontend.Converters;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;

namespace EPR.Calculator.Frontend.Services;

public interface IEprCalculatorApiService
{
    Task<HttpResponseMessage> CallApi(HttpMethod httpMethod, string relativePath, IDictionary<string, string?>? queryParams = null, object? body = null, CancellationToken cancellationToken = default);
    Task<CalculatorRunDto?> GetCalculatorRun(int runId);
    Task<Boolean> CheckIfRunNameExists(string runName);
    Task<CalculatorRunsPageDto> FindCalculatorRuns(RelativeYear relativeYear, int page, int pageSize, CalculatorRunsSort sort);
    Task<List<RelativeYear>> FindRelativeYears();
    Task DeleteCalculatorRun(int runId);
    Task<BillingDecisionsViewModel> GetBillingDecisions(int runId);

    Task<T?> Get<T>(string relativePath, IDictionary<string, string?>? queryParams = null, CancellationToken cancellationToken = default)
        where T : class;
}

public class EprCalculatorApiService(
    IConfiguration configuration,
    ILogger<EprCalculatorApiService> logger,
    IHttpClientFactory clientFactory,
    ITokenAcquisition tokenAcquisition)
    : IEprCalculatorApiService
{
    /// <summary>
    ///     The serialisation settings to use for every request and response body exchanged with the API.
    /// </summary>
    /// <remarks>
    ///     These are the defaults <see cref="System.Net.Http.Json" /> would apply anyway
    ///     (<see cref="JsonSerializerDefaults.Web" />), plus <see cref="UtcDateTimeJsonConverter" /> so that
    ///     timestamps returned without an offset aren't left as <see cref="DateTimeKind.Unspecified" />.
    /// </remarks>
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new UtcDateTimeJsonConverter() },
    };

    private readonly Uri baseUri = new(configuration.GetRequiredSection("EprCalculatorApiService").GetValue<string>("BaseUrl")!);

    /// <inheritdoc />
    public async Task<HttpResponseMessage> CallApi(
        HttpMethod httpMethod,
        string relativePath,
        IDictionary<string, string?>? queryParams = null,
        object? body = null,
        CancellationToken cancellationToken = default)
    {
        var uri = queryParams is { Count: > 0 }
            ? new Uri(QueryHelpers.AddQueryString(new Uri(baseUri, relativePath).ToString(), queryParams))
            : new Uri(baseUri, relativePath);

        var request = new HttpRequestMessage(httpMethod, uri);

        if (body is not null)
            request.Content = JsonContent.Create(body, options: SerializerOptions);

        var client = await GetHttpClient();
        return await client.SendAsync(request, cancellationToken);
    }

    public Task<CalculatorRunDto?> GetCalculatorRun(int runId)
    {
        return Get<CalculatorRunDto>($"v1/calculatorRuns/{runId}");
    }

    public async Task<bool> CheckIfRunNameExists(string runName)
    {
        var response = await CallApi(
            HttpMethod.Get,
            "v1/calculatorRuns",
            queryParams: new Dictionary<string, string?>
            {
                ["runName"] = runName,
                ["includeDeleted"] = "true",
                ["pageSize"] = "1"
            });

        response.EnsureSuccessStatusCode();

        var calculatorRuns = await response.Content.ReadFromJsonAsync<CalculatorRunsPageDto>(SerializerOptions);

        return calculatorRuns?.TotalRecords > 0;
    }

    public async Task<CalculatorRunsPageDto> FindCalculatorRuns(RelativeYear relativeYear, int page, int pageSize, CalculatorRunsSort sort)
    {
        var response = await CallApi(
            HttpMethod.Get,
            "v1/calculatorRuns",
            queryParams: new Dictionary<string, string?>
            {
                ["relativeYear"] = relativeYear.ToString(),
                ["pageNumber"] = page.ToString(CultureInfo.InvariantCulture),
                ["pageSize"] = pageSize.ToString(CultureInfo.InvariantCulture),
                ["sort"] = sort.ToString()
            });

        if (response.IsSuccessStatusCode)
            return await response.Content.ReadFromJsonAsync<CalculatorRunsPageDto>(SerializerOptions)
                   ?? new CalculatorRunsPageDto { PageNumber = page, PageSize = pageSize };

        logger.LogError("Unable to call `get` `v1/calculatorRuns` from API: {StatusCode}", response.StatusCode);
        return new CalculatorRunsPageDto { PageNumber = page, PageSize = pageSize };
    }

    public async Task<List<RelativeYear>> FindRelativeYears()
    {
        var response = await CallApi(HttpMethod.Get, "v1/RelativeYears");

        if (response.IsSuccessStatusCode)
            return await response.Content.ReadFromJsonAsync<List<RelativeYear>>(SerializerOptions) ?? [];

        logger.LogError("Unable to call `get` `v1/RelativeYears` from API: {StatusCode}", response.StatusCode);
        return [];
    }

    public async Task DeleteCalculatorRun(int runId)
    {
        var response = await CallApi(HttpMethod.Delete, $"v1/calculatorRuns/{runId}");
        response.EnsureSuccessStatusCode();
    }

    public async Task<BillingDecisionsViewModel> GetBillingDecisions(int runId)
    {
        // The totals are for the whole run whatever the page and filters, so one record is enough.
        var response = await CallApi(
            HttpMethod.Post,
            $"v1/producerBillingInstructions/{runId}",
            body: new ProducerBillingInstructionsRequestDto { SearchQuery = new(), PageNumber = 1, PageSize = 1 });
        response.EnsureSuccessStatusCode();

        var billingData = await response.Content.ReadFromJsonAsync<ProducerBillingInstructionsResponseDto>(SerializerOptions);

        return BillingDecisionsViewModel.From(billingData!);
    }

    public async Task<T?> Get<T>(
        string relativePath,
        IDictionary<string, string?>? queryParams = null,
        CancellationToken cancellationToken = default)
        where T : class
    {
        var response = await CallApi(HttpMethod.Get, relativePath, queryParams, cancellationToken: cancellationToken);

        if (response.IsSuccessStatusCode)
            return await response.Content.ReadFromJsonAsync<T>(SerializerOptions, cancellationToken: cancellationToken);

        return null;
    }

    private async Task<string> AcquireToken()
    {
        var scopes = configuration["DownstreamApi:Scopes"]?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [];

        if (scopes.Length == 0)
            throw new InvalidOperationException("DownstreamApi:Scopes is null or empty. Please check the configuration settings.");

        try
        {
            var token = await tokenAcquisition.GetAccessTokenForUserAsync(scopes);
            return $"Bearer {token}";
        }
        catch (MsalUiRequiredException ex)
        {
            throw new MicrosoftIdentityWebChallengeUserException(ex, scopes);
        }
    }

    private async Task<HttpClient> GetHttpClient()
    {
        var client = clientFactory.CreateClient();

        if (!client.DefaultRequestHeaders.Contains("Authorization"))
        {
            var accessToken = await AcquireToken();
            client.DefaultRequestHeaders.Add("Authorization", accessToken);
        }

        return client;
    }
}
