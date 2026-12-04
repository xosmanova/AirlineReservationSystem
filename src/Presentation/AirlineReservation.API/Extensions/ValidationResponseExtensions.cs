using System.Text;
using AirlineReservation.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AirlineReservation.API.Extensions;

/// <summary>
/// One response shape for every validation failure: FluentValidation (AppValidationException) and
/// MVC model binding (malformed JSON, wrong types, missing body) both return ApiResponse with
/// <c>errors</c> (flat list), <c>fieldErrors</c> (per field) and code VALIDATION_FAILED.
/// </summary>
public static class ValidationResponseExtensions
{
    public const string ValidationMessage = "Validation errors occurred.";

    /// <summary>Replaces [ApiController]'s ProblemDetails 400 with the ApiResponse format.</summary>
    public static IMvcBuilder AddApiResponseModelValidation(this IMvcBuilder builder) =>
        builder.ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
                new BadRequestObjectResult(FromModelState(context.ModelState));
        });

    public static ApiResponse FromModelState(ModelStateDictionary modelState)
    {
        var errors = modelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "The value is invalid." : e.ErrorMessage)
                    .ToArray());

        return FromFieldErrors(errors);
    }

    public static ApiResponse FromFieldErrors(IDictionary<string, string[]> errors)
    {
        var fieldErrors = errors
            .GroupBy(entry => ToFieldName(entry.Key), StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.SelectMany(entry => entry.Value).Distinct().ToArray(),
                StringComparer.Ordinal);

        var response = ApiResponse.FailureResult(
            fieldErrors.Values.SelectMany(messages => messages).ToList(),
            ValidationMessage,
            StatusCodes.Status400BadRequest,
            ApiCodes.ValidationFailed);
        response.FieldErrors = fieldErrors;
        return response;
    }

    /// <summary>
    /// Maps a validator or model-state key to the request's JSON path:
    /// "Passengers[0].FirstName" -> "passengers[0].firstName", "$.contact.email" -> "contact.email",
    /// "Dto.Comment" -> "comment" (commands that wrap the request body in a Dto property).
    /// "$" (the body as a whole) and "" become "body".
    /// </summary>
    public static string ToFieldName(string key)
    {
        var path = key.Trim();
        if (path.StartsWith("$.", StringComparison.Ordinal))
        {
            path = path[2..];
        }
        else if (path == "$")
        {
            path = string.Empty;
        }

        if (path.StartsWith("Dto.", StringComparison.Ordinal))
        {
            path = path[4..];
        }

        if (path.Length == 0)
        {
            return "body";
        }

        var result = new StringBuilder(path.Length);
        var segmentStart = true;
        foreach (var ch in path)
        {
            result.Append(segmentStart ? char.ToLowerInvariant(ch) : ch);
            segmentStart = ch == '.';
        }

        return result.ToString();
    }
}
