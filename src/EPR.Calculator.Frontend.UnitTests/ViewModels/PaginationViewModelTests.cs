using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.UnitTests.ViewModels;

[TestClass]
public class PaginationViewModelTests
{
    [TestMethod]
    [DataRow(1, 1, new[] { 1 })]
    [DataRow(1, 371, new[] { 1, 2, 0, 371 })]
    [DataRow(5, 371, new[] { 1, 0, 4, 5, 6, 0, 371 })]
    [DataRow(371, 371, new[] { 1, 0, 370, 371 })]
    [DataRow(3, 5, new[] { 1, 2, 3, 4, 5 })]
    [DataRow(4, 7, new[] { 1, 2, 3, 4, 5, 6, 7 })]
    [DataRow(5, 9, new[] { 1, 0, 4, 5, 6, 0, 9 })]
    public void PageItems_ShowsTheFirstLastCurrentAndAdjacentPages_WithGapsAsEllipses(int page, int totalPages, int[] expected)
    {
        // Arrange
        var pagination = new PaginationViewModel { Page = page, PageSize = 10, Total = totalPages * 10 };

        // Act
        var items = pagination.PageItems.Select(item => item ?? 0).ToArray();

        // Assert
        CollectionAssert.AreEqual(expected, items);
    }

    [TestMethod]
    [DataRow(1, 10, 23, 1, 10)]
    [DataRow(3, 10, 23, 21, 23)]
    [DataRow(9, 10, 23, 0, 0)]
    [DataRow(1, 10, 0, 0, 0)]
    public void StartAndEndRecord_CoverTheCurrentPage_AndAreZeroPastTheEnd(int page, int pageSize, int total, int expectedStart, int expectedEnd)
    {
        // Arrange
        var pagination = new PaginationViewModel { Page = page, PageSize = pageSize, Total = total };

        // Assert
        Assert.AreEqual(expectedStart, pagination.StartRecord);
        Assert.AreEqual(expectedEnd, pagination.EndRecord);
    }
}
