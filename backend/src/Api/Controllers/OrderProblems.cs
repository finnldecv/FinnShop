using Microsoft.AspNetCore.Mvc;
using Shop.Application.Orders;

namespace Shop.Api.Controllers;

internal static class OrderProblems
{
    /// <summary>ProblemDetails with a machine-readable <c>code</c> extension, e.g. <c>payment_failed</c>.</summary>
    public static ObjectResult Failure<T>(OrderResult<T> result)
    {
        var (status, code) = result.Error switch
        {
            OrderError.EmptyCart => (StatusCodes.Status400BadRequest, "empty_cart"),
            OrderError.ItemsUnavailable => (StatusCodes.Status400BadRequest, "items_unavailable"),
            OrderError.InsufficientStock => (StatusCodes.Status409Conflict, "insufficient_stock"),
            OrderError.PaymentFailed => (StatusCodes.Status402PaymentRequired, "payment_failed"),
            OrderError.NotFound => (StatusCodes.Status404NotFound, "order_not_found"),
            OrderError.InvalidTransition => (StatusCodes.Status409Conflict, "invalid_status_transition"),
            _ => (StatusCodes.Status500InternalServerError, "unexpected_error"),
        };

        var problem = new ProblemDetails { Status = status, Title = result.Message };
        problem.Extensions["code"] = code;
        if (result.Shortages is { Count: > 0 })
        {
            problem.Extensions["products"] = result.Shortages;
        }

        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }
}
