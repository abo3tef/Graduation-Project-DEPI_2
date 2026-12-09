using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medilog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStripeTestModePayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_payments_method",
                table: "payments");

            migrationBuilder.AddColumn<DateTime>(
                name: "stripe_checkout_expires_at_utc",
                table: "payments",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "stripe_checkout_generation",
                table: "payments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "stripe_checkout_session_id",
                table: "payments",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "stripe_checkout_state",
                table: "payments",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "NotCreated");

            migrationBuilder.AddColumn<string>(
                name: "stripe_checkout_locale",
                table: "payments",
                type: "varchar(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "stripe_payment_intent_id",
                table: "payments",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "stripe_webhook_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    event_id = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    event_type = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stripe_webhook_events", x => x.id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ux_payments_stripe_checkout_session_id",
                table: "payments",
                column: "stripe_checkout_session_id",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_payments_method",
                table: "payments",
                sql: "`method` IN ('Cash', 'Card', 'Stripe')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payments_stripe_generation",
                table: "payments",
                sql: "`stripe_checkout_generation` >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payments_stripe_checkout_state",
                table: "payments",
                sql: "`stripe_checkout_state` IN ('NotCreated', 'Creating', 'Open', 'Failed', 'Expired', 'Completed')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payments_stripe_checkout_locale",
                table: "payments",
                sql: "`stripe_checkout_locale` IS NULL OR `stripe_checkout_locale` IN ('ar', 'en')");

            migrationBuilder.CreateIndex(
                name: "ux_stripe_webhook_events_event_id",
                table: "stripe_webhook_events",
                column: "event_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stripe_webhook_events");

            migrationBuilder.DropIndex(
                name: "ux_payments_stripe_checkout_session_id",
                table: "payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payments_method",
                table: "payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payments_stripe_generation",
                table: "payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payments_stripe_checkout_state",
                table: "payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payments_stripe_checkout_locale",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "stripe_checkout_expires_at_utc",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "stripe_checkout_generation",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "stripe_checkout_session_id",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "stripe_checkout_state",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "stripe_checkout_locale",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "stripe_payment_intent_id",
                table: "payments");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payments_method",
                table: "payments",
                sql: "`method` IN ('Cash', 'Card')");
        }
    }
}
