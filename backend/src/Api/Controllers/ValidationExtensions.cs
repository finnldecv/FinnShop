using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Api.Controllers;

internal static class ValidationExtensions
{
    public static ActionResult ValidationFailed(this ControllerBase controller, ValidationResult validation)
    {
        var errors = validation.Errors
            .GroupBy(e => ToCamelCase(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        return controller.ValidationProblem(new ValidationProblemDetails(errors));
    }

    public static ActionResult ValidationFailed(this ControllerBase controller, string field, string message) =>
        controller.ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { [field] = [message] }));

    private static string ToCamelCase(string value) =>
        value.Length == 0 ? value : char.ToLowerInvariant(value[0]) + value[1..];
}
