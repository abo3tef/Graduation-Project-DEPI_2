namespace Medilog.Domain.Enums;

/// <summary>
/// How a payment was collected (Q-21). Stored by name, not by number.
/// </summary>
public enum PaymentMethod
{
    Cash,
    Card,
    Stripe
}
