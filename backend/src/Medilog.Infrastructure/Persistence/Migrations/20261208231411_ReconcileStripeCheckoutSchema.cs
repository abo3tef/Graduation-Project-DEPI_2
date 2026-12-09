using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medilog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReconcileStripeCheckoutSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "stripe_checkout_locale",
                table: "payments",
                type: "varchar(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_payments_stripe_checkout_state",
                table: "payments",
                sql: "`stripe_checkout_state` IN ('NotCreated', 'Creating', 'Open', 'Failed', 'Expired', 'Completed')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payments_stripe_checkout_locale",
                table: "payments",
                sql: "`stripe_checkout_locale` IS NULL OR `stripe_checkout_locale` IN ('ar', 'en')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new System.InvalidOperationException(
                "This corrective migration is forward-only to prevent losing Stripe checkout locale data. " +
                "Use a reviewed forward migration if the schema must change again.");
        }
    }
}
