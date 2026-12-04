namespace AirlineReservation.Application.Common.Exceptions;

/// <summary>
/// Thrown when sign-in is refused because the account is temporarily locked after too many
/// failed password attempts. Mapped to HTTP 429 Too Many Requests.
/// </summary>
public class AccountLockedException : AppException
{
    public AccountLockedException(string message) : base(message)
    {
    }
}
