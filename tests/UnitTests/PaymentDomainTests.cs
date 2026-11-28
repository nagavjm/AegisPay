using AegisPay.Payment.Domain;

namespace AegisPay.UnitTests;

public sealed class PaymentDomainTests
{
    [Fact]
    public void MarkSucceeded_AndRefund_RaisesExpectedDomainEvents()
    {
        var utcNow = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        var payment = PaymentTransaction.Create(Guid.NewGuid(), Guid.NewGuid(), 150m, "usd", "idem-1");

        payment.MarkSucceeded("SIM-12345", utcNow);
        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.Contains(payment.DomainEvents, e => e is PaymentSucceededDomainEvent);

        var refundResult = payment.Refund("Order cancelled", utcNow);
        Assert.True(refundResult.IsSuccess);
        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        Assert.Contains(payment.DomainEvents, e => e is PaymentRefundedDomainEvent);
    }

    [Fact]
    public void Refund_PendingPayment_ReturnsFailure()
    {
        var payment = PaymentTransaction.Create(Guid.NewGuid(), Guid.NewGuid(), 150m, "USD", "idem-2");
        var result = payment.Refund("Invalid refund", DateTime.UtcNow);

        Assert.True(result.IsFailure);
        Assert.Equal("PAYMENT_CANNOT_REFUND", result.Error.Code);
    }
}
