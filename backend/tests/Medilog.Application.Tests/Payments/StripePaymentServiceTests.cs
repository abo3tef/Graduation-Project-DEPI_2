using Medilog.Application.Common.Exceptions;
using Medilog.Application.Features.Payments;
using Medilog.Application.Interfaces;
using Medilog.Application.Tests.Support;
using Medilog.Domain.Common;
using Medilog.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace Medilog.Application.Tests.Payments;

public sealed class StripePaymentServiceTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task Checkout_uses_the_stored_amount_and_only_the_payment_id()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorA,
            scenario.PatientA,
            scenario.AppointmentA,
            amount: 123.45m,
            method: PaymentMethod.Stripe);
        var gateway = new FakeStripeCheckoutGateway
        {
            CreatedSession = new StripeCheckoutSessionInfo(
                "cs_test_123",
                "https://checkout.stripe.test/session",
                StripeCheckoutSessionStatus.Open,
                "unpaid",
                "pi_test_123",
                12345,
                "egp",
                PaymentScenario.Now.AddHours(1),
                false)
        };
        var service = CreateService(scenario, gateway);

        var response = await service.CreateCheckoutAsync(payment.Id, "ar", None);

        Assert.Equal("https://checkout.stripe.test/session", response.CheckoutUrl);
        Assert.Equal(12345, Assert.Single(gateway.CreateRequests).AmountMinor);
        Assert.Equal("ar", Assert.Single(gateway.CreateRequests).Locale);
        Assert.Equal(StripeCheckoutState.Open, payment.StripeCheckoutState);
        Assert.Equal("cs_test_123", payment.StripeCheckoutSessionId);
    }

    [Fact]
    public async Task Checkout_does_not_disclose_a_payment_outside_the_actors_scope()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorB,
            scenario.PatientB,
            scenario.AppointmentB,
            method: PaymentMethod.Stripe);
        var gateway = new FakeStripeCheckoutGateway();
        var service = CreateService(scenario, gateway);

        var error = await Assert.ThrowsAsync<NotFoundException>(
            () => service.CreateCheckoutAsync(payment.Id, "en", None));

        Assert.Equal(ErrorCodes.PaymentNotFound, error.Code);
        Assert.Empty(gateway.CreateRequests);
    }

    [Fact]
    public async Task Checkout_reuses_the_matching_open_session()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorA,
            scenario.PatientA,
            scenario.AppointmentA,
            amount: 123.45m,
            method: PaymentMethod.Stripe);
        var generation = payment.BeginStripeCheckout("en");
        payment.SetStripeCheckoutSession(
            generation,
            "cs_test_123",
            PaymentScenario.Now.AddHours(1));
        var gateway = new FakeStripeCheckoutGateway
        {
            CreatedSession = new StripeCheckoutSessionInfo(
                "cs_test_123",
                "https://checkout.stripe.test/session",
                StripeCheckoutSessionStatus.Open,
                "unpaid",
                "pi_test_123",
                12345,
                "egp",
                PaymentScenario.Now.AddHours(1),
                false)
        };
        var service = CreateService(scenario, gateway);

        var response = await service.CreateCheckoutAsync(payment.Id, "en", None);

        Assert.Equal("https://checkout.stripe.test/session", response.CheckoutUrl);
        Assert.Empty(gateway.CreateRequests);
    }

    [Fact]
    public async Task Checkout_refuses_to_reuse_a_session_for_a_different_amount()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorA,
            scenario.PatientA,
            scenario.AppointmentA,
            amount: 123.45m,
            method: PaymentMethod.Stripe);
        payment.BeginStripeCheckout("en");
        payment.StripeCheckoutSessionId = "cs_test_123";
        payment.StripeCheckoutState = StripeCheckoutState.Open;
        var gateway = new FakeStripeCheckoutGateway
        {
            CreatedSession = new StripeCheckoutSessionInfo(
                "cs_test_123",
                "https://checkout.stripe.test/session",
                StripeCheckoutSessionStatus.Open,
                "unpaid",
                "pi_test_123",
                99999,
                "egp",
                PaymentScenario.Now.AddHours(1),
                false)
        };
        var service = CreateService(scenario, gateway);

        var error = await Assert.ThrowsAsync<ExternalServiceException>(
            () => service.CreateCheckoutAsync(payment.Id, "en", None));

        Assert.Equal(ErrorCodes.PaymentStripeUnavailable, error.Code);
        Assert.Empty(gateway.CreateRequests);
    }

    [Fact]
    public async Task Checkout_rejects_an_unsupported_return_locale()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorA,
            scenario.PatientA,
            scenario.AppointmentA,
            method: PaymentMethod.Stripe);
        var gateway = new FakeStripeCheckoutGateway();
        var service = CreateService(scenario, gateway);

        var error = await Assert.ThrowsAsync<RequestValidationException>(
            () => service.CreateCheckoutAsync(payment.Id, "en/other", None));

        Assert.Equal(ErrorCodes.ValidationFailed, error.Code);
        Assert.Empty(gateway.CreateRequests);
    }

    [Fact]
    public async Task Failed_checkout_creation_can_retry_with_the_same_generation_key_and_locale()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorA,
            scenario.PatientA,
            scenario.AppointmentA,
            amount: 123.45m,
            method: PaymentMethod.Stripe);
        var gateway = new FakeStripeCheckoutGateway
        {
            CreatedSession = new StripeCheckoutSessionInfo(
                "cs_test_retry",
                "https://checkout.stripe.test/retry",
                StripeCheckoutSessionStatus.Open,
                "unpaid",
                "pi_test_retry",
                12345,
                "egp",
                PaymentScenario.Now.AddHours(1),
                false)
        };
        gateway.CreateFailures.Enqueue(
            new ExternalServiceException("Temporary Stripe failure.", ErrorCodes.PaymentStripeUnavailable));
        var service = CreateService(scenario, gateway);

        await Assert.ThrowsAsync<ExternalServiceException>(
            () => service.CreateCheckoutAsync(payment.Id, "ar", None));

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(StripeCheckoutState.Failed, payment.StripeCheckoutState);
        Assert.Equal(1, payment.StripeCheckoutGeneration);
        Assert.Null(payment.StripeCheckoutSessionId);
        Assert.Equal("ar", payment.StripeCheckoutLocale);
        Assert.Throws<DomainException>(
            () => payment.UpdateDetails(200m, PaymentMethod.Cash, null));

        var response = await service.CreateCheckoutAsync(payment.Id, "en", None);

        Assert.Equal("https://checkout.stripe.test/retry", response.CheckoutUrl);
        Assert.Equal(StripeCheckoutState.Open, payment.StripeCheckoutState);
        Assert.Equal(1, payment.StripeCheckoutGeneration);
        Assert.Equal("cs_test_retry", payment.StripeCheckoutSessionId);
        Assert.Equal(2, gateway.CreateRequests.Count);
        Assert.All(gateway.CreateRequests, request =>
        {
            Assert.Equal(1, request.Generation);
            Assert.Equal("ar", request.Locale);
            Assert.Equal(gateway.CreateRequests[0].IdempotencyKey, request.IdempotencyKey);
        });
    }

    [Fact]
    public async Task Verified_completion_marks_paid_and_duplicate_delivery_is_idempotent()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorA,
            scenario.PatientA,
            scenario.AppointmentA,
            amount: 123.45m,
            method: PaymentMethod.Stripe);
        var generation = payment.BeginStripeCheckout("en");
        payment.SetStripeCheckoutSession(
            generation,
            "cs_test_123",
            PaymentScenario.Now.AddHours(1));
        payment.StripePaymentIntentId = "pi_test_123";
        var gateway = new FakeStripeCheckoutGateway
        {
            Notification = new StripeWebhookNotification(
                "evt_test_123",
                "checkout.session.completed",
                StripeWebhookKind.CheckoutCompleted,
                payment.Id,
                generation,
                "cs_test_123",
                "pi_test_123",
                12345,
                "egp",
                "paid",
                false)
        };
        var service = CreateService(scenario, gateway);

        await service.ProcessWebhookAsync("payload", "signature", None);
        await service.ProcessWebhookAsync("payload", "signature", None);

        Assert.Equal(PaymentStatus.Paid, payment.Status);
        Assert.Equal(StripeCheckoutState.Completed, payment.StripeCheckoutState);
        Assert.Equal(PaymentScenario.Now, payment.PaidAtUtc);
        Assert.Single(scenario.Store.StripeWebhookEvents);
    }

    [Fact]
    public async Task Completion_with_a_mismatched_amount_does_not_mark_the_payment_paid()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorA,
            scenario.PatientA,
            scenario.AppointmentA,
            amount: 123.45m,
            method: PaymentMethod.Stripe);
        var generation = payment.BeginStripeCheckout("en");
        payment.SetStripeCheckoutSession(generation, "cs_test_123", PaymentScenario.Now.AddHours(1));
        var gateway = new FakeStripeCheckoutGateway
        {
            Notification = new StripeWebhookNotification(
                "evt_test_456",
                "checkout.session.completed",
                StripeWebhookKind.CheckoutCompleted,
                payment.Id,
                generation,
                "cs_test_123",
                "pi_test_123",
                12344,
                "egp",
                "paid",
                false)
        };
        var service = CreateService(scenario, gateway);

        await service.ProcessWebhookAsync("payload", "signature", None);

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(StripeCheckoutState.Open, payment.StripeCheckoutState);
    }

    [Fact]
    public async Task Failure_for_an_unassociated_payment_intent_is_ignored()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorA,
            scenario.PatientA,
            scenario.AppointmentA,
            method: PaymentMethod.Stripe);
        var generation = payment.BeginStripeCheckout("en");
        payment.SetStripeCheckoutSession(generation, "cs_test_123", PaymentScenario.Now.AddHours(1));
        payment.StripePaymentIntentId = "pi_current";
        var gateway = new FakeStripeCheckoutGateway
        {
            Notification = new StripeWebhookNotification(
                "evt_test_failed",
                "payment_intent.payment_failed",
                StripeWebhookKind.PaymentFailed,
                payment.Id,
                generation,
                null,
                "pi_other",
                null,
                null,
                null,
                false)
        };
        var service = CreateService(scenario, gateway);

        await service.ProcessWebhookAsync("payload", "signature", None);

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(StripeCheckoutState.Open, payment.StripeCheckoutState);
        Assert.Equal("pi_current", payment.StripePaymentIntentId);
    }

    [Fact]
    public async Task Associated_payment_intent_failure_keeps_payment_pending_and_marks_attempt_failed()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorA,
            scenario.PatientA,
            scenario.AppointmentA,
            method: PaymentMethod.Stripe);
        var generation = payment.BeginStripeCheckout("en");
        payment.SetStripeCheckoutSession(generation, "cs_test_123", PaymentScenario.Now.AddHours(1));
        payment.StripePaymentIntentId = "pi_current";
        var gateway = new FakeStripeCheckoutGateway
        {
            Notification = new StripeWebhookNotification(
                "evt_test_failed",
                "payment_intent.payment_failed",
                StripeWebhookKind.PaymentFailed,
                payment.Id,
                generation,
                null,
                "pi_current",
                null,
                null,
                null,
                false)
        };
        var service = CreateService(scenario, gateway);

        await service.ProcessWebhookAsync("payload", "signature", None);

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(StripeCheckoutState.Failed, payment.StripeCheckoutState);
        Assert.Equal("pi_current", payment.StripePaymentIntentId);
    }

    [Fact]
    public async Task Expired_checkout_remains_pending_and_a_new_session_uses_the_next_generation()
    {
        var scenario = new PaymentScenario();
        var payment = scenario.Seed(
            scenario.DoctorA,
            scenario.PatientA,
            scenario.AppointmentA,
            amount: 123.45m,
            method: PaymentMethod.Stripe);
        var generation = payment.BeginStripeCheckout("en");
        payment.SetStripeCheckoutSession(
            generation,
            "cs_test_expired",
            PaymentScenario.Now.AddHours(1));
        var gateway = new FakeStripeCheckoutGateway
        {
            ExistingSession = new StripeCheckoutSessionInfo(
                "cs_test_expired",
                null,
                StripeCheckoutSessionStatus.Expired,
                "unpaid",
                "pi_test_expired",
                12345,
                "egp",
                PaymentScenario.Now,
                false),
            CreatedSession = new StripeCheckoutSessionInfo(
                "cs_test_next",
                "https://checkout.stripe.test/next",
                StripeCheckoutSessionStatus.Open,
                "unpaid",
                "pi_test_next",
                12345,
                "egp",
                PaymentScenario.Now.AddHours(1),
                false),
            Notification = new StripeWebhookNotification(
                "evt_test_expired",
                "checkout.session.expired",
                StripeWebhookKind.CheckoutExpired,
                payment.Id,
                generation,
                "cs_test_expired",
                "pi_test_expired",
                12345,
                "egp",
                "unpaid",
                false)
        };
        var service = CreateService(scenario, gateway);

        await service.ProcessWebhookAsync("payload", "signature", None);

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(StripeCheckoutState.Expired, payment.StripeCheckoutState);

        var response = await service.CreateCheckoutAsync(payment.Id, "ar", None);

        Assert.Equal("https://checkout.stripe.test/next", response.CheckoutUrl);
        Assert.Equal(generation + 1, payment.StripeCheckoutGeneration);
        Assert.Equal(StripeCheckoutState.Open, payment.StripeCheckoutState);
        Assert.Equal("cs_test_next", payment.StripeCheckoutSessionId);
        Assert.Equal("ar", Assert.Single(gateway.CreateRequests).Locale);
    }

    private static StripePaymentService CreateService(
        PaymentScenario scenario,
        FakeStripeCheckoutGateway gateway) =>
        new(
            scenario.Service,
            scenario.Store,
            gateway,
            scenario.Clock,
            NullLogger<StripePaymentService>.Instance);

    private sealed class FakeStripeCheckoutGateway : IStripeCheckoutGateway
    {
        public StripeCheckoutSessionInfo CreatedSession { get; init; } = new(
            "cs_test_default",
            "https://checkout.stripe.test/default",
            StripeCheckoutSessionStatus.Open,
            "unpaid",
            "pi_test_default",
            50000,
            "egp",
            PaymentScenario.Now.AddHours(1),
            false);

        public StripeCheckoutSessionInfo? ExistingSession { get; init; }

        public StripeWebhookNotification Notification { get; init; } = new(
            "evt_test_default",
            "unhandled",
            StripeWebhookKind.Unhandled,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            false);

        public List<StripeCheckoutRequest> CreateRequests { get; } = [];

        public Queue<Exception> CreateFailures { get; } = new();

        public Task<StripeCheckoutSessionInfo> CreateCheckoutSessionAsync(
            StripeCheckoutRequest request,
            CancellationToken cancellationToken)
        {
            CreateRequests.Add(request);

            if (CreateFailures.TryDequeue(out var exception))
            {
                throw exception;
            }

            return Task.FromResult(CreatedSession);
        }

        public Task<StripeCheckoutSessionInfo> GetCheckoutSessionAsync(
            string sessionId,
            CancellationToken cancellationToken) =>
            Task.FromResult(ExistingSession ?? CreatedSession);

        public StripeWebhookNotification VerifyWebhook(string payload, string signature) => Notification;
    }
}
