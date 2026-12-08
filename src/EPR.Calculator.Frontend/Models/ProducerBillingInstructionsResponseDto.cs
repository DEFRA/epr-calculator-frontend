using System.Text.Json.Serialization;

namespace EPR.Calculator.Frontend.Models;

/// <summary>
/// Represents a paginated response containing producer billing instructions for a calculation run.
/// </summary>
public record ProducerBillingInstructionsResponseDto
{
    /// <summary>
    /// Gets the list of producer billing instruction records.
    /// </summary>
    [JsonPropertyName("records")]
    public List<ProducerBillingInstructionsDto> Records { get; init; } = new();

    /// <summary>
    /// Gets the total number of records available for the query.
    /// </summary>
    [JsonPropertyName("totalRecords")]
    public int TotalRecords { get; init; }

    /// <summary>
    ///  Gets the total Accepted number of records available for the query.
    /// </summary>
    [JsonPropertyName("totalAcceptedRecords")]
    public int TotalAcceptedRecords { get; init; }

    /// <summary>
    ///  Gets the total Rejected number of records available for the query.
    /// </summary>
    [JsonPropertyName("totalRejectedRecords")]
    public int TotalRejectedRecords { get; init; }

    /// <summary>
    ///  Gets the total Pending number of records available for the query.
    /// </summary>
    [JsonPropertyName("totalPendingRecords")]
    public int TotalPendingRecords { get; init; }

    /// <summary>
    ///  Gets the total number of records with no status, i.e. those that cannot be accepted or rejected.
    /// </summary>
    [JsonPropertyName("totalNoStatusRecords")]
    public int TotalNoStatusRecords { get; init; }

    /// <summary>
    /// Gets the total number of records with No Action billing instruction.
    /// </summary>
    [JsonPropertyName("totalNoActionRecords")]
    public int TotalNoactionRecords { get; init; }

    /// <summary>
    /// Gets the total number of records with Initial billing instruction.
    /// </summary>
    [JsonPropertyName("totalInitialRecords")]
    public int TotalInitialRecords { get; init; }

    /// <summary>
    /// Gets the total number of records with Delta billing instruction.
    /// </summary>
    [JsonPropertyName("totalDeltaRecords")]
    public int TotalDeltaRecords { get; init; }

    /// <summary>
    /// Gets the total number of records with Rebill billing instruction.
    /// </summary>
    [JsonPropertyName("totalRebillRecords")]
    public int TotalRebillRecords { get; init; }

    /// <summary>
    /// Gets the total number of records with Cancel Bill billing instruction.
    /// </summary>
    [JsonPropertyName("totalCancelBillRecords")]
    public int TotalCancelbillRecords { get; init; }

    /// <summary>
    /// Gets the unique identifier for the calculation run.
    /// </summary>
    [JsonPropertyName("calculatorRunId")]
    public int CalculatorRunId { get; init; }

    /// <summary>
    /// Gets the name of the calculation run.
    /// </summary>
    [JsonPropertyName("runName")]
    public string? RunName { get; init; }

    /// <summary>
    /// Gets the current page number in the paginated response.
    /// </summary>
    [JsonPropertyName("pageNumber")]
    public int? PageNumber { get; init; }

    /// <summary>
    /// Gets the number of records per page in the paginated response.
    /// </summary>
    [JsonPropertyName("pageSize")]
    public int? PageSize { get; init; }

    [JsonPropertyName("allProducerIds")]
    public IEnumerable<int> AllProducerIds { get; init; } = [];
}
