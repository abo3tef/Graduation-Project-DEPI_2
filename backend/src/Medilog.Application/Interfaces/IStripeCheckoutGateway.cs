namespace Medilog.Application.Interfaces;

public sealed record StripeCheckoutRequest(
    Guid PaymentId,
    int Generation,
    long AmountMinor,
    string Locale,
    string IdempotencyKey);

public enum StripeCheckoutSessionStatus
{
    Open,
    Complete,
    Expired
}

public sealed record StripeCheckoutSessionInfo(
    string SessionId,
    string? CheckoutUrl,
    StripeCheckoutSessionStatus Status,
    string? PaymentStatus,
    string? PaymentIntentId,
    long? AmountTotal,
    string? Currency,
    DateTimeOffset? ExpiresAt,
    bool IsLiveMode);

public enum StripeWebhookKind
{
    CheckoutCompleted,
    CheckoutExpired,
    PaymentFailed,
    Unhandled
}

public sealed record StripeWebhookNotification(
    string EventId,
    string EventType,
    StripeWebhookKind Kind,
    Guid? PaymentId,
    int? Generation,
    string? SessionId,
    string? PaymentIntentId,
    long? AmountTotal,
    string? Currency,
    string? PaymentStatus,
    bool IsLiveMode);

public interface IStripeCheckoutGateway
{
    Task<StripeCheckoutSessionInfo> CreateCheckoutSessionAsync(
        StripeCheckoutRequest request,
        CancellationToken cancellationToken);

    Task<StripeCheckoutSessionInfo> GetCheckoutSessionAsync(
        string sessionId,
        CancellationToken cancellationToken);

    StripeWebhookNotification VerifyWebhook(string payload, string signature);
}
