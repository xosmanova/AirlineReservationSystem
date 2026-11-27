namespace AirlineReservation.Admin.Tests;

using AirlineReservation.Admin.Models.Common;
using Xunit;

public class PaginationModelTests
{
    [Fact]
    public void PaginationModel_Calculates_HasPreviousAndNext_Correctly()
    {
        var model = new PaginationModel
        {
            CurrentPage = 2,
            TotalPages = 5,
            PageSize = 10,
            TotalItems = 50
        };

        Assert.True(model.HasPreviousPage);
        Assert.True(model.HasNextPage);
    }

    [Fact]
    public void PaginationModel_FirstPage_HasNoPreviousPage()
    {
        var model = new PaginationModel
        {
            CurrentPage = 1,
            TotalPages = 3,
            PageSize = 10,
            TotalItems = 30
        };

        Assert.False(model.HasPreviousPage);
        Assert.True(model.HasNextPage);
    }

    [Fact]
    public void PaginationModel_LastPage_HasNoNextPage()
    {
        var model = new PaginationModel
        {
            CurrentPage = 4,
            TotalPages = 4,
            PageSize = 10,
            TotalItems = 40
        };

        Assert.True(model.HasPreviousPage);
        Assert.False(model.HasNextPage);
    }
}
