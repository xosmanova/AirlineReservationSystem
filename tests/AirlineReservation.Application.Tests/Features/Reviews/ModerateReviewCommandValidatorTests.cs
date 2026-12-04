using AirlineReservation.Application.DTOs.Review;
using AirlineReservation.Application.Features.Reviews.Commands.ModerateReview;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Reviews;

public class ModerateReviewCommandValidatorTests
{
    private readonly ModerateReviewCommandValidator _validator = new();

    private bool IsValid(ReviewStatus status, string? notes = null, int id = 1) =>
        _validator.Validate(new ModerateReviewCommand(id, new ModerateReviewDto { Status = status, ModeratorNotes = notes })).IsValid;

    [Theory]
    [InlineData(ReviewStatus.Approved)]
    [InlineData(ReviewStatus.Rejected)]
    public void ApproveOrReject_IsValid(ReviewStatus status) => Assert.True(IsValid(status));

    [Theory]
    [InlineData(ReviewStatus.Pending)]
    [InlineData((ReviewStatus)99)]
    public void PendingOrUnknownStatus_IsRejected(ReviewStatus status) => Assert.False(IsValid(status));

    [Fact]
    public void NotesUpTo500_AreValid_Above500_Rejected()
    {
        Assert.True(IsValid(ReviewStatus.Rejected, new string('x', 500)));
        Assert.False(IsValid(ReviewStatus.Rejected, new string('x', 501)));
    }

    [Fact]
    public void NonPositiveId_OrMissingDto_IsRejected()
    {
        Assert.False(IsValid(ReviewStatus.Approved, id: 0));
        Assert.False(_validator.Validate(new ModerateReviewCommand(1, null!)).IsValid);
    }
}
