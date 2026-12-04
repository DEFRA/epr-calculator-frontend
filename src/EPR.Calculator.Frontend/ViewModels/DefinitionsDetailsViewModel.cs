namespace EPR.Calculator.Frontend.ViewModels;

public record DefinitionDetail(string Name, string Description);

public record DefinitionsDetailsViewModel(
    string Summary,
    IReadOnlyList<DefinitionDetail> Definitions
);

