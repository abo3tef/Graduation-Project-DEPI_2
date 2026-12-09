using System.Text;
using Medilog.Application.Common.Exceptions;
using Medilog.Application.Features.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medilog.WebAPI.Controllers;

[ApiController]
[Route("api/payments/stripe")]
[AllowAnonymous]
public sealed class StripeWebhookController : ControllerBase
{
    private const int MaximumWebhookPayloadBytes = 1_048_576;

    private readonly IStripePaymentService _stripePayments;

    public StripeWebhookController(IStripePaymentService stripePayments)
    {
        _stripePayments = stripePayments;
    }

    [HttpPost("webhook")]
    [Consumes("application/json")]
    [RequestSizeLimit(MaximumWebhookPayloadBytes)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        var signature = Request.Headers["Stripe-Signature"].ToString();

        if (string.IsNullOrWhiteSpace(signature))
        {
            throw new StripeWebhookVerificationException();
        }

        if (Request.ContentLength > MaximumWebhookPayloadBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        using var payloadBuffer = new MemoryStream();
        var buffer = new byte[16 * 1024];

        while (true)
        {
            var bytesRead = await Request.Body.ReadAsync(buffer.AsMemory(), cancellationToken);

            if (bytesRead == 0)
            {
                break;
            }

            if (payloadBuffer.Length + bytesRead > MaximumWebhookPayloadBytes)
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            await payloadBuffer.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        var payload = Encoding.UTF8.GetString(
            payloadBuffer.GetBuffer(),
            0,
            checked((int)payloadBuffer.Length));

        await _stripePayments.ProcessWebhookAsync(payload, signature, cancellationToken);
        return Ok();
    }
}
