using System.Text.Json;
using AirlineReservation.Application.Common.Models;
using Xunit;

namespace AirlineReservation.Application.Tests.Common;

public class ApiResponseSerializationTests
{
    private static readonly JsonSerializerOptions WebOptions = new(JsonSerializerDefaults.Web);

    private static bool HasCode(object response) =>
        JsonDocument.Parse(JsonSerializer.Serialize(response, response.GetType(), WebOptions)).RootElement.TryGetProperty("code", out _);

    [Fact]
    public void NullCode_IsNotWritten()
    {
        Assert.False(HasCode(ApiResponse<int>.SuccessResult(1)));
        Assert.False(HasCode(ApiResponse.SuccessResult()));
        Assert.False(HasCode(ApiResponse.FailureResult("bad")));
    }

    [Fact]
    public void Code_IsWrittenWhenSet()
    {
        var json = JsonSerializer.Serialize(ApiResponse.FailureResult("taken", statusCode: 409, code: ApiCodes.SeatTaken), WebOptions);

        Assert.Equal(ApiCodes.SeatTaken, JsonDocument.Parse(json).RootElement.GetProperty("code").GetString());
        Assert.True(HasCode(ApiResponse<int>.SuccessResult(1, code: ApiCodes.ReviewSubmitted)));
    }
}
