using System.Net;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EPR.Calculator.Frontend.UnitTests.Services;

[TestClass]
public class BillingDecisionServiceTests
{
    private const int RunId = 345;

    private Mock<IEprCalculatorApiService> apiService = null!;
    private BillingDecisionService service = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        apiService = new Mock<IEprCalculatorApiService>();
        service = new BillingDecisionService(apiService.Object, NullLogger<BillingDecisionService>.Instance);
    }

    [TestMethod]
    public async Task SaveAsync_PutsTheDecisionForTheOrganisationsToTheRun()
    {
        // Arrange
        ProducerBillingInstructionsHttpPutRequestDto? actualBody = null;
        SetupPutResponse(HttpStatusCode.OK, body => actualBody = body);

        // Act
        await service.SaveAsync(RunId, [11, 22], BillingStatus.Rejected, "Invalid billing data");

        // Assert
        apiService.Verify(api => api.CallApi(
            HttpMethod.Put,
            $"v2/producerBillingInstructions/{RunId}",
            It.IsAny<IDictionary<string, string?>>(),
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.IsNotNull(actualBody);
        CollectionAssert.AreEqual(new[] { 11, 22 }, actualBody.OrganisationIds.ToArray());
        Assert.AreEqual("Rejected", actualBody.Status);
        Assert.AreEqual("Invalid billing data", actualBody.ReasonForRejection);
    }

    [TestMethod]
    public async Task SaveAsync_WhenApiSucceeds_ReturnsTrue()
    {
        // Arrange
        SetupPutResponse(HttpStatusCode.OK);

        // Act
        var saved = await service.SaveAsync(RunId, [11], BillingStatus.Accepted, reasonForRejection: null);

        // Assert
        Assert.IsTrue(saved);
    }

    [TestMethod]
    public async Task SaveAsync_WhenApiFails_ReturnsFalse()
    {
        // Arrange
        SetupPutResponse(HttpStatusCode.InternalServerError);

        // Act
        var saved = await service.SaveAsync(RunId, [11], BillingStatus.Accepted, reasonForRejection: null);

        // Assert
        Assert.IsFalse(saved);
    }

    private void SetupPutResponse(HttpStatusCode statusCode, Action<ProducerBillingInstructionsHttpPutRequestDto?>? captureBody = null)
    {
        apiService.Setup(api => api.CallApi(
                It.IsAny<HttpMethod>(),
                It.IsAny<string>(),
                It.IsAny<IDictionary<string, string?>>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .Callback<HttpMethod, string, IDictionary<string, string?>?, object?, CancellationToken>((_, _, _, body, _) =>
                captureBody?.Invoke(body as ProducerBillingInstructionsHttpPutRequestDto))
            .ReturnsAsync(new HttpResponseMessage(statusCode));
    }
}
