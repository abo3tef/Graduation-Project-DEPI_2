using Medilog.Domain.Common;

namespace Medilog.Domain.Entities;

public sealed class StripeWebhookEvent : CreatedEntity
{
    public string EventId { get; set; } = string.Empty;

    public string EventType { get; set; } = string.Empty;
}
