# Configuration and secret templates

Use the tracked templates only as schemas. Do not put credentials, JWTs, patient data, or
production URLs in tracked files.

## Frontend

Copy [`../frontend/.env.example`](../frontend/.env.example) to `frontend/.env.local`.
Only `NEXT_PUBLIC_*` values are exposed to the browser, so they may contain the API URL,
time zone, and Firebase's public web configuration—but never a secret or access token.

## Backend

[`../backend/.env.example`](../backend/.env.example) lists the supported environment-variable
names. It is a reference file: .NET does not load `.env` files by itself. Set those values in the
shell, deployment platform, or user secrets. For local development, user secrets are preferred:

```powershell
cd backend
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<local MySQL connection>" --project src/Medilog.WebAPI
dotnet user-secrets set "Jwt:SigningKey" "<random value of at least 32 bytes>" --project src/Medilog.WebAPI
dotnet user-secrets set "Seed:Password" "<local demo password>" --project src/Medilog.WebAPI
```

The tracked `appsettings.json` and `appsettings.Development.json` intentionally have empty
secret slots. The full authentication, SMTP, Firebase, and seed-account guidance is in
[`../backend/docs/dev/AUTH_SETUP.md`](../backend/docs/dev/AUTH_SETUP.md).

## Stripe Test Mode

Stripe is optional and accepts **Test Mode only**. Configure these values through environment
variables or user-secrets; never add Stripe secrets to tracked files:

```powershell
cd backend
dotnet user-secrets set "Stripe:SecretKey" "<Stripe test secret key>" --project src/Medilog.WebAPI
dotnet user-secrets set "Stripe:WebhookSecret" "<Stripe test webhook signing secret>" --project src/Medilog.WebAPI
dotnet user-secrets set "Stripe:FrontendBaseUrl" "http://localhost:3000" --project src/Medilog.WebAPI
```

Use an `sk_test_` secret key and a webhook signing secret from a Stripe **test** endpoint. For
local webhook forwarding, run Stripe CLI in test mode:

```sh
stripe listen \
  --forward-to http://localhost:5208/api/payments/stripe/webhook \
  --events checkout.session.completed,checkout.session.expired,payment_intent.payment_failed
```

Do not pass Stripe CLI's `--live` option. Copy the `whsec_...` value printed by the CLI into
`Stripe:WebhookSecret`.
For a successful demo checkout, use Stripe's `4242 4242 4242 4242` test card with any future
expiry and CVC; use `4000 0000 0000 0002` to simulate a declined card.
The payment API reads the amount from the saved payment; the browser never supplies a Checkout
amount. A successful return URL is informational only—the signed webhook updates the payment.

## Required safeguards

- Use `Jwt__SigningKey`, never a frontend variable, for the signing key.
- Use `ConnectionStrings__DefaultConnection` or `MEDILOG_CONNECTION_STRING` for the database.
- Use only Stripe Test Mode credentials (`sk_test_` and its `whsec_` signing secret); the
  backend rejects Live Mode secret keys and ignores Live Mode webhook events.
- Enable SMTP only with `Email__Host`, `Email__UserName`, and `Email__Password` configured.
- Set `Cors__AllowedOrigins__0` to the exact deployed frontend origin (scheme and hostname, no
  path) so browser requests from Vercel are allowed. Use `Cors__AllowedOrigins__1` for another
  required origin.
- Keep `Seed__Enabled` restricted to development and set a non-empty `Seed__Password`.
- Rotate any credential that was previously exposed or entered into an untrusted location.
