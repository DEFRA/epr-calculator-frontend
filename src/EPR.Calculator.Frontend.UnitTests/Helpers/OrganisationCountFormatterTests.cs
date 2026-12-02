using EPR.Calculator.Frontend.Helpers;

namespace EPR.Calculator.Frontend.UnitTests.Helpers;

[TestClass]
public class OrganisationCountFormatterTests
{
    [DataTestMethod]
    [DataRow(1, "1 organisation")]
    [DataRow(3, "3 organisations")]
    [DataRow(3705, "3,705 organisations")]
    public void Describe_ReturnsCountWithNoun(int count, string expected)
    {
        Assert.AreEqual(expected, OrganisationCountFormatter.Describe(count));
    }
}
