# Payments API

All payment routes require a bearer token for a Doctor or Secretary unless marked anonymous.
Doctors are restricted to their own payments; Secretaries are restricted to their assigned
doctors. Out-of-scope records are returned as `404`.

## Record a payment

`POST /api/payments`

The employee records the final amount. Supported methods are `Cash`, `Card`, and `Stripe`.
Creation always starts in `Pending`; a Stripe payment does not become paid from a browser
redirect or an employee status update.

```json
{
  "appointmentId": "00000000-0000-0000-0000-000000000000",
  "amount": 250.50,
  "method": "Stripe",
  "notes": null
}
```

Returns `201 Created` with the payment representation. Existing `Cash` and `Card` workflows
remain manual.

## Create or reuse a Stripe Checkout Session

`POST /api/payments/{paymentId}/stripe-checkout?locale=ar|en`

No request body or amount is accepted. The API requires a pending Stripe payment in the
caller's scope, reads its amount from storage, and creates or reuses the active hosted Checkout
Session. The optional `locale` query parameter selects the localized return page and defaults
to `en`. The amount is converted from the payment's EGP value to the smallest currency unit.

```json
{
  "checkoutUrl": "https://checkout.stripe.com/...",
  "expiresAt": "2030-01-02T11:00:00+00:00"
}
```

The employee can copy and share the URL with the patient. A canceled browser redirect leaves the
payment `Pending`; an expired session is marked expired and a later request can create another
session. The amount and method cannot change while a session is active or its creation outcome is
unresolved.

If creating a session fails before its ID is stored, the payment remains pending and can be
retried. Retries reuse the same generation, idempotency key, and original locale so an uncertain
provider response cannot create a second active session or change the amount.

Possible errors include `404 payment.not_found`, `409 payment.stripe_checkout_unavailable`,
`409 payment.stripe_checkout_active`, `409 payment.stripe_confirmation_pending`,
`502 payment.stripe_unavailable`, and `503 payment.stripe_not_configured` /
`payment.stripe_test_mode_only`.

## Stripe webhook

`POST /api/payments/stripe/webhook` is anonymous at the bearer-auth layer and requires the
`Stripe-Signature` header. The API verifies the signature with the configured Test Mode webhook
secret, rejects payloads larger than 1 MiB with `413`, and persists Stripe event IDs with a unique
constraint so duplicate deliveries are idempotent.

Handled events:

- `checkout.session.completed`: marks a payment `Paid` only after matching the stored payment,
  Checkout Session ID, generation, amount, EGP currency, and Stripe's `paid` state.
- `checkout.session.expired`: records the session as expired; the payment remains `Pending`.
- `payment_intent.payment_failed`: records a failed checkout attempt; the payment remains
  `Pending`.

Live Mode events are ignored, and Live Mode secret keys are rejected. Only the verified webhook
can mark a Stripe payment as paid; the success page is informational and does not query or
change payment status.

Configure `Stripe:SecretKey`, `Stripe:WebhookSecret`, and `Stripe:FrontendBaseUrl` as described
in [`../../../docs/CONFIGURATION.md`](../../../docs/CONFIGURATION.md). For local development,
forward the three listed event types to `/api/payments/stripe/webhook` using Stripe CLI.
