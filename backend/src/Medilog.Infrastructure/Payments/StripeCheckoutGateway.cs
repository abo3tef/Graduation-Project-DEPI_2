using Medilog.Application.Common.Exceptions;
using Medilog.Application.Features.Payments;
using Medilog.Application.Interfaces;
using Stripe;
using Stripe.Checkout;

namespace Medilog.Infrastructure.Payments;

internal sealed class StripeCheckoutGateway : IStripeCheckoutGateway
{
    private const string Currency = "egp";
    private readonly StripeOptions _options;

    public StripeCheckoutGateway(StripeOptions options)
    {
        _options = options;
    }

    public async Task<StripeCheckoutSessionInfo> CreateCheckoutSessionAsync(
        StripeCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        var client = CreateClient();
        var baseUrl = _options.RequireFrontendBaseUrl();
        var metadata = new Dictionary<string, string>
        {
            ["paymentId"] = request.PaymentId.ToString("D"),
            ["generation"] = request.Generation.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
        var sessionOptions = new SessionCreateOptions
        {
            Mode = "payment",
            AllowedPaymentMethodTypes = ["card"],
            SuccessUrl = $"{baseUrl}/{request.Locale}/payments/checkout/success?session_id={{CHECKOUT_SESSION_ID}}",
            CancelUrl = $"{baseUrl}/{request.Locale}/payments/checkout/cancel",
            ClientReferenceId = request.PaymentId.ToString("D"),
            Metadata = metadata,
            PaymentIntentData = new SessionPaymentIntentDataOptions
            {
                Metadata = metadata
            },
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = Currency,
                        UnitAmount = request.AmountMinor,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = "Medilog appointment payment"
                        }
                    }
                }
            ]
        };

        try
        {
            var service = new SessionService(client);
            var session = await service.CreateAsync(
                sessionOptions,
                new RequestOptions { IdempotencyKey = request.IdempotencyKey },
                cancellationToken);

            return ToInfo(session);
        }
        catch (StripeException exception)
        {
            throw new ExternalServiceException(
                "Stripe could not create the Test Mode Checkout Session.",
                ErrorCodes.PaymentStripeUnavailable,
                exception);
        }
    }

    public async Task<StripeCheckoutSessionInfo> GetCheckoutSessionAsync(
        string sessionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var service = new SessionService(CreateClient());
            return ToInfo(await service.GetAsync(sessionId, cancellationToken: cancellationToken));
        }
        catch (StripeException exception)
        {
            throw new ExternalServiceException(
                "Stripe could not retrieve the Checkout Session.",
                ErrorCodes.PaymentStripeUnavailable,
                exception);
        }
    }

    public StripeWebhookNotification VerifyWebhook(string payload, string signature)
    {
        Event stripeEvent;

        try
        {
            stripeEvent = EventUtility.ConstructEvent(payload, signature, _options.RequireWebhookSecret());
        }
        catch (StripeException)
        {
            throw new StripeWebhookVerificationException();
        }

        return stripeEvent.Type switch
        {
            "checkout.session.completed" when stripeEvent.Data.Object is Session session =>
                FromSessionEvent(stripeEvent, session, StripeWebhookKind.CheckoutCompleted),
            "checkout.session.expired" when stripeEvent.Data.Object is Session session =>
                FromSessionEvent(stripeEvent, session, StripeWebhookKind.CheckoutExpired),
            "payment_intent.payment_failed" when stripeEvent.Data.Object is PaymentIntent intent =>
                FromPaymentIntentFailure(stripeEvent, intent),
            _ => new StripeWebhookNotification(
                stripeEvent.Id,
                stripeEvent.Type,
                StripeWebhookKind.Unhandled,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                stripeEvent.Livemode)
        };
    }

    private StripeClient CreateClient() => new(_options.RequireTestSecretKey());

    private static StripeCheckoutSessionInfo ToInfo(Session session) =>
        new(
            session.Id,
            session.Url,
            session.Status switch
            {
                "open" => StripeCheckoutSessionStatus.Open,
                "complete" => StripeCheckoutSessionStatus.Complete,
                "expired" => StripeCheckoutSessionStatus.Expired,
                _ => throw new ExternalServiceException(
                    "Stripe returned an unsupported Checkout Session state.",
                    ErrorCodes.PaymentStripeUnavailable)
            },
            session.PaymentStatus,
            session.PaymentIntentId,
            session.AmountTotal,
            session.Currency,
            session.ExpiresAt,
            session.Livemode);

    private static StripeWebhookNotification FromSessionEvent(
        Event stripeEvent,
        Session session,
        StripeWebhookKind kind) =>
        new(
            stripeEvent.Id,
            stripeEvent.Type,
            kind,
            ReadPaymentId(session.Metadata),
            ReadGeneration(session.Metadata),
            session.Id,
            session.PaymentIntentId,
            session.AmountTotal,
            session.Currency,
            session.PaymentStatus,
            session.Livemode);

    private static StripeWebhookNotification FromPaymentIntentFailure(
        Event stripeEvent,
        PaymentIntent intent) =>
        new(
            stripeEvent.Id,
            stripeEvent.Type,
            StripeWebhookKind.PaymentFailed,
            ReadPaymentId(intent.Metadata),
            ReadGeneration(intent.Metadata),
            null,
            intent.Id,
            null,
            null,
            null,
            intent.Livemode);

    private static Guid? ReadPaymentId(IDictionary<string, string> metadata) =>
        metadata.TryGetValue("paymentId", out var value) &&
        Guid.TryParse(value, out var paymentId)
            ? paymentId
            : null;

    private static int? ReadGeneration(IDictionary<string, string> metadata) =>
        metadata.TryGetValue("generation", out var value) &&
        int.TryParse(value, System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture, out var generation)
            ? generation
            : null;
}
