using Medilog.Application.Features.Payments.Responses;

namespace Medilog.Application.Features.Payments;

public interface IStripePaymentService
{
    Task<StripeCheckoutResponse> CreateCheckoutAsync(
        Guid paymentId,
        string locale,
        CancellationToken cancellationToken);

    Task ProcessWebhookAsync(string payload, string signature, CancellationToken cancellationToken);
}
