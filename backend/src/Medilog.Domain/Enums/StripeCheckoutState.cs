namespace Medilog.Domain.Enums;

public enum StripeCheckoutState
{
    NotCreated,
    Creating,
    Open,
    Failed,
    Expired,
    Completed
}
