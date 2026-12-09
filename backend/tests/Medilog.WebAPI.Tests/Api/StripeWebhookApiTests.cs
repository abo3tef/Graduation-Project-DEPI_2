using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Medilog.WebAPI.Tests.Support;
using Stripe;

namespace Medilog.WebAPI.Tests.Api;

public sealed class StripeWebhookApiTests
{
    private const string TestWebhookSecret = "whsec_medilog_integration_tests";

    [Fact]
    public async Task Anonymous_webhook_rejects_an_invalid_signature()
    {
        using var factory = new WebApiFactory();
        using var client = factory.CreateClient();
        using var content = new StringContent("{}", Encoding.UTF8, "application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments/stripe/webhook")
        {
            Content = content
        };
        request.Headers.Add("Stripe-Signature", "t=1,v1=invalid");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal("payment.stripe_webhook_invalid", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Anonymous_webhook_requires_the_signature_header()
    {
        using var factory = new WebApiFactory();
        using var client = factory.CreateClient();
        using var content = new StringContent("{}", Encoding.UTF8, "application/json");

        using var response = await client.PostAsync("/api/payments/stripe/webhook", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal("payment.stripe_webhook_invalid", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Anonymous_webhook_accepts_a_valid_stripe_signature()
    {
        var payload = $$"""
            {
              "id": "evt_test_valid_signature",
              "object": "event",
              "api_version": "{{StripeConfiguration.ApiVersion}}",
              "created": 1700000000,
              "data": {
                "object": {
                  "id": "cs_test_valid_signature",
                  "object": "checkout.session",
                  "livemode": false,
                  "metadata": {},
                  "status": "expired",
                  "payment_status": "unpaid",
                  "amount_total": 100,
                  "currency": "egp",
                  "expires_at": 1700003600
                }
              },
              "livemode": false,
              "pending_webhooks": 1,
              "type": "checkout.session.expired"
            }
            """;
        using var factory = new WebApiFactory();
        using var client = factory.CreateClient();
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments/stripe/webhook")
        {
            Content = content
        };
        request.Headers.Add(
            "Stripe-Signature",
            EventUtility.GenerateSignatureHeader(
                payload,
                TestWebhookSecret,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_webhook_rejects_a_payload_larger_than_one_megabyte()
    {
        using var factory = new WebApiFactory();
        using var client = factory.CreateClient();
        using var content = new ByteArrayContent(new byte[1_048_577]);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments/stripe/webhook")
        {
            Content = content
        };
        request.Headers.Add("Stripe-Signature", "t=1,v1=invalid");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }
}
