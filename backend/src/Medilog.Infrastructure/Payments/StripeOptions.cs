using Medilog.Application.Common.Exceptions;
using Microsoft.Extensions.Configuration;

namespace Medilog.Infrastructure.Payments;

internal sealed record StripeOptions(
    string? SecretKey,
    string? WebhookSecret,
    string? FrontendBaseUrl)
{
    public const string SectionName = "Stripe";

    public static StripeOptions FromConfiguration(IConfiguration configuration) =>
        new(
            configuration[$"{SectionName}:SecretKey"],
            configuration[$"{SectionName}:WebhookSecret"],
            configuration[$"{SectionName}:FrontendBaseUrl"] ?? configuration["Auth:AppBaseUrl"]);

    public string RequireTestSecretKey()
    {
        if (string.IsNullOrWhiteSpace(SecretKey))
        {
            throw new NotConfiguredException(
                "Stripe Test Mode is not configured. Set Stripe:SecretKey and Stripe:WebhookSecret.",
                ErrorCodes.PaymentStripeNotConfigured);
        }

        if (!SecretKey.StartsWith("sk_test_", StringComparison.Ordinal))
        {
            throw new NotConfiguredException(
                "Medilog accepts Stripe Test Mode keys only.",
                ErrorCodes.PaymentStripeTestModeOnly);
        }

        return SecretKey;
    }

    public string RequireWebhookSecret()
    {
        _ = RequireTestSecretKey();

        if (string.IsNullOrWhiteSpace(WebhookSecret) ||
            !WebhookSecret.StartsWith("whsec_", StringComparison.Ordinal))
        {
            throw new NotConfiguredException(
                "The Stripe Test Mode webhook signing secret is not configured.",
                ErrorCodes.PaymentStripeNotConfigured);
        }

        return WebhookSecret;
    }

    public string RequireFrontendBaseUrl()
    {
        if (!Uri.TryCreate(FrontendBaseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new NotConfiguredException(
                "Set Stripe:FrontendBaseUrl to the absolute Medilog frontend URL.",
                ErrorCodes.PaymentStripeNotConfigured);
        }

        return uri.ToString().TrimEnd('/');
    }
}
