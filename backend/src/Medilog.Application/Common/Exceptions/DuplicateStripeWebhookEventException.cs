namespace Medilog.Application.Common.Exceptions;

public sealed class DuplicateStripeWebhookEventException : Exception
{
    public DuplicateStripeWebhookEventException()
        : base("The Stripe webhook event has already been processed.")
    {
    }
}
