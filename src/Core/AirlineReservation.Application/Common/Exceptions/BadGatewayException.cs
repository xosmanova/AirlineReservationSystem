namespace AirlineReservation.Application.Common.Exceptions;

/// <summary>
/// Exception thrown when an upstream service (such as a payment gateway) fails to communicate
/// or times out, resulting in an unknown transaction outcome requiring HTTP 502 Bad Gateway.
/// </summary>
public class BadGatewayException : AppException
{
    public BadGatewayException(string message) : base(message)
    {
    }

    public BadGatewayException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
