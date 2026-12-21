using AutoFixture;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.UnitTests.ViewModels;

[TestClass]
public class CalculationRunDeleteViewModelTests
{
    private readonly Fixture fixture = new();

    [TestMethod]
    [DataRow(RunClassification.None, false, "You cannot undo this deletion.")]
    [DataRow(RunClassification.Test, false, "You cannot undo this deletion.")]
    [DataRow(RunClassification.Test, true, "You cannot undo this deletion.")]
    [DataRow(RunClassification.Initial, false, "You cannot undo this deletion. Any billing decisions for this calculation will be lost.")]
    [DataRow(RunClassification.Recalculation, false, "You cannot undo this deletion. Any billing decisions for this calculation will be lost.")]
    [DataRow(RunClassification.Initial, true, "You cannot undo this deletion. Any billing decisions or draft billing file for this calculation will be lost.")]
    [DataRow(RunClassification.Recalculation, true, "You cannot undo this deletion. Any billing decisions or draft billing file for this calculation will be lost.")]
    public void Warning_DescribesWhatWillBeLost(RunClassification classification, bool hasDraftBillingFile, string expected)
    {
        var viewModel = fixture.Build<CalculationRunDeleteViewModel>()
            .With(model => model.RunClassification, classification)
            .With(model => model.HasDraftBillingFile, hasDraftBillingFile)
            .Create();

        Assert.AreEqual(expected, viewModel.Warning);
    }

    [TestMethod]
    [DataRow(RunClassification.None, "Unclassified")]
    [DataRow(RunClassification.Test, "Test")]
    [DataRow(RunClassification.Initial, "Initial")]
    [DataRow(RunClassification.Recalculation, "Recalculation")]
    public void ClassificationLabel_NamesTheClassification(RunClassification classification, string expected)
    {
        var viewModel = fixture.Build<CalculationRunDeleteViewModel>()
            .With(model => model.RunClassification, classification)
            .Create();

        Assert.AreEqual(expected, viewModel.ClassificationLabel);
    }
}
