namespace Shop.Application.Orders;

public record PaymentRequest(decimal Amount, string Token, string IdempotencyKey);

public record PaymentResult(bool Succeeded, string? Reference = null, string? FailureReason = null);

public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken cancellationToken);
}
