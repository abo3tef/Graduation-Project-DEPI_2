namespace Medilog.Application.Common.Exceptions;

public sealed class StripeWebhookVerificationException : Exception
{
    public StripeWebhookVerificationException()
        : base("The Stripe webhook signature could not be verified.")
    {
    }
}
