using Shop.Application.Orders;

namespace Shop.Infrastructure.Orders;

/// <summary>Stand-in for a payment provider: <c>tok_success</c> succeeds, every other token fails.</summary>
public class MockPaymentGateway : IPaymentGateway
{
    public const string SuccessToken = "tok_success";
    public const string FailToken = "tok_fail";

    public Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(request.Token switch
        {
            SuccessToken => new PaymentResult(true, Reference: $"mock_{Guid.NewGuid():N}"),
            FailToken => new PaymentResult(false, FailureReason: "Your card was declined."),
            _ => new PaymentResult(false, FailureReason: "The payment token is not valid."),
        });
}
