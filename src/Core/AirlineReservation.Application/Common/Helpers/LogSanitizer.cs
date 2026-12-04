using System.Text.RegularExpressions;

namespace AirlineReservation.Application.Common.Helpers;

/// <summary>
/// Masks personal data in free text before it is written to a log (exception messages and the like):
/// e-mail addresses, phone numbers and passport-like codes. Structured log arguments that are
/// safe by design (ids, transaction references) are not passed through here.
/// Over-masking is acceptable in logs; leaking is not.
/// </summary>
public static partial class LogSanitizer
{
    // local@domain.tld
    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    // +994 50 123 45 67, (050) 123-45-67, 0501234567: at least 9 digits with separators
    [GeneratedRegex(@"(?<![\w+])\+?\d(?:[\s\-()]*\d){8,}(?!\w)", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneRegex();

    // C12345678, AA1234567: 7-12 letters and digits containing both (passport, document numbers);
    // 6-character PNRs and flight numbers stay readable
    [GeneratedRegex(@"\b(?=[A-Za-z0-9]*\d)(?=[A-Za-z0-9]*[A-Za-z])[A-Za-z0-9]{7,12}\b", RegexOptions.CultureInvariant)]
    private static partial Regex PassportLikeRegex();

    public static string Mask(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var masked = EmailRegex().Replace(text, m => ContactMaskHelper.MaskEmail(m.Value));
        masked = PhoneRegex().Replace(masked, m => ContactMaskHelper.MaskPhone(m.Value));
        return PassportLikeRegex().Replace(masked, m => PassportNumberHelper.Mask(m.Value));
    }
}
