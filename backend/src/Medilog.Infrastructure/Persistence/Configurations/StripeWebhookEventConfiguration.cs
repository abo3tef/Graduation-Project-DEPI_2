using Medilog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medilog.Infrastructure.Persistence.Configurations;

internal sealed class StripeWebhookEventConfiguration : CreatedEntityConfiguration<StripeWebhookEvent>
{
    public override void Configure(EntityTypeBuilder<StripeWebhookEvent> builder)
    {
        base.Configure(builder);

        builder.ToTable("stripe_webhook_events");

        builder.Property(entity => entity.EventId)
            .HasColumnName("event_id")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(entity => entity.EventType)
            .HasColumnName("event_type")
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(entity => entity.EventId)
            .IsUnique()
            .HasDatabaseName("ux_stripe_webhook_events_event_id");
    }
}
