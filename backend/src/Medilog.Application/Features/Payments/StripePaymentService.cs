using Medilog.Application.Common.Exceptions;
using Medilog.Application.Features.Payments.Responses;
using Medilog.Application.Interfaces;
using Medilog.Domain.Common;
using Medilog.Domain.Entities;
using Medilog.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Medilog.Application.Features.Payments;

public sealed class StripePaymentService : IStripePaymentService
{
    private const string Currency = "egp";
    private readonly IPaymentService _payments;
    private readonly IPaymentStore _store;
    private readonly IStripeCheckoutGateway _gateway;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<StripePaymentService> _logger;

    public StripePaymentService(
        IPaymentService payments,
        IPaymentStore store,
        IStripeCheckoutGateway gateway,
        TimeProvider timeProvider,
        ILogger<StripePaymentService> logger)
    {
        _payments = payments;
        _store = store;
        _gateway = gateway;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<StripeCheckoutResponse> CreateCheckoutAsync(
        Guid paymentId,
        string locale,
        CancellationToken cancellationToken)
    {
        locale = locale switch
        {
            "ar" => "ar",
            "en" => "en",
            _ => throw new RequestValidationException(
                "locale",
                "The locale must be 'ar' or 'en'.",
                "RegularExpressionValidator")
        };

        await _payments.GetAsync(paymentId, cancellationToken);

        var payment = await _store.GetPaymentAsync(paymentId, cancellationToken)
            ?? throw new NotFoundException("The payment was not found.", ErrorCodes.PaymentNotFound);

        if (payment.Method != PaymentMethod.Stripe || payment.Status != PaymentStatus.Pending)
        {
            throw new ConflictException(
                "Only a pending Stripe payment can create a Checkout Session.",
                DomainErrorCodes.PaymentStripeCheckoutUnavailable);
        }

        if (payment.StripeCheckoutSessionId is { Length: > 0 } sessionId)
        {
            var existing = await _gateway.GetCheckoutSessionAsync(sessionId, cancellationToken);

            if (existing.IsLiveMode)
            {
                throw new NotConfiguredException(
                    "Stripe returned a Live Mode Checkout Session; this integration only permits Test Mode.",
                    ErrorCodes.PaymentStripeTestModeOnly);
            }

            if (!string.Equals(existing.SessionId, sessionId, StringComparison.Ordinal) ||
                existing.AmountTotal != decimal.ToInt64(checked(payment.Amount * 100m)) ||
                !string.Equals(existing.Currency, Currency, StringComparison.Ordinal))
            {
                throw new ExternalServiceException(
                    "Stripe returned a Checkout Session that does not match the stored payment.",
                    ErrorCodes.PaymentStripeUnavailable);
            }

            if (existing.Status == StripeCheckoutSessionStatus.Open &&
                existing.CheckoutUrl is { Length: > 0 } checkoutUrl)
            {
                if (existing.ExpiresAt is not { } expiration)
                {
                    throw new ExternalServiceException(
                        "Stripe did not return the Checkout Session expiration.",
                        ErrorCodes.PaymentStripeUnavailable);
                }

                payment.MarkStripeCheckoutOpen(
                    payment.StripeCheckoutGeneration,
                    sessionId,
                    expiration);
                await _store.SaveChangesAsync(cancellationToken);
                return new StripeCheckoutResponse(checkoutUrl, expiration);
            }

            if (existing.Status == StripeCheckoutSessionStatus.Complete)
            {
                throw new ConflictException(
                    "Stripe has completed this Checkout Session; payment confirmation is being processed.",
                    ErrorCodes.PaymentStripeConfirmationPending);
            }

            payment.MarkStripeCheckoutExpired(sessionId);
        }

        var retryingCreation =
            payment.StripeCheckoutSessionId is null &&
            payment.StripeCheckoutGeneration > 0 &&
            payment.StripeCheckoutState is StripeCheckoutState.Creating or StripeCheckoutState.Failed;
        var generation = retryingCreation
            ? payment.RetryStripeCheckoutCreation(locale)
            : payment.BeginStripeCheckout(locale);
        var checkoutLocale = payment.StripeCheckoutLocale ?? locale;

        await _store.SaveChangesAsync(cancellationToken);

        var amountMinor = decimal.ToInt64(checked(payment.Amount * 100m));
        StripeCheckoutSessionInfo session;
        DateTimeOffset expiresAt;

        try
        {
            session = await _gateway.CreateCheckoutSessionAsync(
                new StripeCheckoutRequest(
                    payment.Id,
                    generation,
                    amountMinor,
                    checkoutLocale,
                    $"medilog-payment-{payment.Id:N}-checkout-{generation}"),
                cancellationToken);

            if (session.IsLiveMode ||
                session.Status != StripeCheckoutSessionStatus.Open ||
                string.IsNullOrWhiteSpace(session.SessionId) ||
                string.IsNullOrWhiteSpace(session.CheckoutUrl) ||
                session.ExpiresAt is not { } sessionExpiration ||
                session.AmountTotal != amountMinor ||
                !string.Equals(session.Currency, Currency, StringComparison.Ordinal))
            {
                _logger.LogError(
                    "Stripe returned an invalid Test Mode Checkout Session for payment {PaymentId}.",
                    payment.Id);
                throw new ExternalServiceException(
                    "Stripe returned an invalid Checkout Session.",
                    ErrorCodes.PaymentStripeUnavailable);
            }

            expiresAt = sessionExpiration;
        }
        catch (Exception exception) when (
            exception is ExternalServiceException or NotConfiguredException)
        {
            if (payment.MarkStripeCheckoutCreationFailed(generation))
            {
                await _store.SaveChangesAsync(cancellationToken);
            }

            throw;
        }

        payment.SetStripeCheckoutSession(generation, session.SessionId, expiresAt);
        payment.StripePaymentIntentId = session.PaymentIntentId;
        await _store.SaveChangesAsync(cancellationToken);

        return new StripeCheckoutResponse(session.CheckoutUrl, expiresAt);
    }

    public async Task ProcessWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken)
    {
        var notification = _gateway.VerifyWebhook(payload, signature);

        if (await _store.HasStripeWebhookEventAsync(notification.EventId, cancellationToken))
        {
            return;
        }

        var webhookEvent = new StripeWebhookEvent
        {
            EventId = notification.EventId,
            EventType = notification.EventType
        };

        if (!notification.IsLiveMode)
        {
            switch (notification.Kind)
            {
                case StripeWebhookKind.CheckoutCompleted:
                    await ProcessCompletedAsync(notification, cancellationToken);
                    break;
                case StripeWebhookKind.CheckoutExpired:
                    await ProcessExpiredAsync(notification, cancellationToken);
                    break;
                case StripeWebhookKind.PaymentFailed:
                    await ProcessFailedAsync(notification, cancellationToken);
                    break;
                case StripeWebhookKind.Unhandled:
                    break;
            }
        }
        else
        {
            _logger.LogWarning(
                "Ignored Live Mode Stripe event {EventId}; this integration only permits Test Mode.",
                notification.EventId);
        }

        await _store.AddStripeWebhookEventAsync(webhookEvent, cancellationToken);

        try
        {
            await _store.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateStripeWebhookEventException)
        {
            // Concurrent delivery of the same event is an idempotent no-op.
        }
    }

    private async Task ProcessCompletedAsync(
        StripeWebhookNotification notification,
        CancellationToken cancellationToken)
    {
        if (notification.PaymentId is not { } paymentId ||
            notification.Generation is not { } generation ||
            string.IsNullOrWhiteSpace(notification.SessionId))
        {
            LogIgnoredEvent(notification, "required payment metadata was missing");
            return;
        }

        var payment = await _store.GetPaymentByStripeSessionIdAsync(
            notification.SessionId,
            cancellationToken);

        if (payment is null ||
            payment.Id != paymentId ||
            payment.StripeCheckoutGeneration != generation ||
            notification.PaymentStatus != "paid" ||
            notification.AmountTotal != decimal.ToInt64(checked(payment.Amount * 100m)) ||
            !string.Equals(notification.Currency, Currency, StringComparison.Ordinal) ||
            payment.Method != PaymentMethod.Stripe)
        {
            LogIgnoredEvent(notification, "the session, amount, currency, or payment status did not match");
            return;
        }

        if (!payment.MarkStripePaymentPaid(
                generation,
                notification.SessionId,
                notification.PaymentIntentId,
                _timeProvider.GetUtcNow()))
        {
            LogIgnoredEvent(notification, "the payment no longer accepts this session");
        }
    }

    private async Task ProcessExpiredAsync(
        StripeWebhookNotification notification,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(notification.SessionId))
        {
            LogIgnoredEvent(notification, "the Checkout Session id was missing");
            return;
        }

        var payment = await _store.GetPaymentByStripeSessionIdAsync(
            notification.SessionId,
            cancellationToken);

        if (payment is null ||
            payment.Id != notification.PaymentId ||
            payment.StripeCheckoutGeneration != notification.Generation ||
            !payment.MarkStripeCheckoutExpired(notification.SessionId))
        {
            LogIgnoredEvent(notification, "the Checkout Session is not the current payment session");
        }
    }

    private async Task ProcessFailedAsync(
        StripeWebhookNotification notification,
        CancellationToken cancellationToken)
    {
        if (notification.PaymentId is not { } paymentId ||
            notification.Generation is not { } generation)
        {
            LogIgnoredEvent(notification, "payment metadata was missing");
            return;
        }

        var payment = await _store.GetPaymentAsync(paymentId, cancellationToken);

        if (payment is null ||
            payment.StripeCheckoutGeneration != generation ||
            string.IsNullOrWhiteSpace(notification.PaymentIntentId) ||
            !string.Equals(
                payment.StripePaymentIntentId,
                notification.PaymentIntentId,
                StringComparison.Ordinal) ||
            !payment.MarkStripePaymentFailed(generation, notification.PaymentIntentId))
        {
            LogIgnoredEvent(notification, "the failed payment intent is not current");
        }
    }

    private void LogIgnoredEvent(StripeWebhookNotification notification, string reason) =>
        _logger.LogWarning(
            "Ignored Stripe event {EventId} ({EventType}): {Reason}.",
            notification.EventId,
            notification.EventType,
            reason);
}
