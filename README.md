# Bill Split Service

Clean Architecture backend for splitting bills between members and tracking payment completion.

Project conventions are documented in [docs/CODING_CONVENTIONS.md](docs/CODING_CONVENTIONS.md).

## Architecture

```text
src/
  BillSplitService.Domain/          Entities and business rules
  BillSplitService.Application/     Use-case abstractions and split calculation
  BillSplitService.Infrastructure/  EF Core, PostgreSQL and repositories
  BillSplitService.Api/             HTTP host, response model and base controllers
tests/
  BillSplitService.UnitTests/       Domain and application unit tests
```

Dependencies point inward: `Api -> Infrastructure -> Application -> Domain`.

## Database

The connection uses PostgreSQL and is supplied through the root `.env` file,
user secrets or environment variables. Credentials are not stored in `appsettings.json`.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" `
  "Host=localhost;Port=5432;Database=bill_split_service;Username=postgres;Password=<password>" `
  --project src/BillSplitService.Api
```

The API applies pending EF Core migrations automatically on startup by default:

```json
"Database": {
  "ApplyMigrationsOnStartup": true,
  "SeedSampleData": true
}
```

Set `Database:ApplyMigrationsOnStartup` to `false` if an environment requires manual database
rollouts. Manual migration is still available:

```powershell
dotnet ef database update `
  --project src/BillSplitService.Infrastructure `
  --startup-project src/BillSplitService.Api
```

Keep the EF CLI on the same major version as the EF Core packages:

```powershell
dotnet tool update --global dotnet-ef --version 10.0.9
```

The PostgreSQL Code First migration creates login sessions, groups, bill member snapshots, email
jobs, manual payments and append-only audit records.

In Development, sample data is seeded after migrations when `Database:SeedSampleData` is `true`.
The seed creates one administrator, five members, one group and a YouTube Premium sample bill with
paid, partial and unpaid splits. The seeder is idempotent and skips when `admin@example.com` exists.

## Email

Configure `Email:Smtp` and `Email:From` with environment variables or user secrets. Do not commit
SMTP credentials. Bill invitations, payment requests, reminders and confirmations are processed by
the retrying email background worker.

## Google authentication

Create a Google OAuth 2.0 Web Client and configure its client ID through user secrets or an environment
variable. The frontend sends the Google Identity Services ID token to `POST /api/auth/google`; the backend
validates its signature, issuer, expiry, verified email and audience before issuing an internal session.
The returned access token is a JWE encrypted token whose inner JWT contains a role and effective-permission
snapshot. Browser clients must not receive the encryption key or decode it; send the token back as a Bearer token
and use `GET /api/auth/me/permissions` for current UI authorization state. The API reloads current permissions
from the database for every authenticated request.

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "<google-web-client-id>" `
  --project src/BillSplitService.Api
```

Set a 32-byte base64 encryption key outside source control for non-development environments:

```powershell
$key = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet user-secrets set "Authentication:AccessToken:EncryptionKey" $key `
  --project src/BillSplitService.Api
```

Development uses a fixed local fallback key when `Authentication:AccessToken:EncryptionKey` is empty.

## Authorization

Authenticated users receive the `User` role by default. Bootstrap the first administrator using a
comma-separated email allowlist stored outside source control. The email must be verified by Google.

```powershell
dotnet user-secrets set "Authorization:BootstrapAdministratorEmails" "admin@example.com" `
  --project src/BillSplitService.Api
```

Administrator access is limited to `/api/admin/*`. Bill owner, bill member and group owner permissions
remain resource-scoped and are checked inside their use cases. Role and account status are reloaded for
every authenticated request, so blocking or changing a user takes effect on their existing session.

## VietQR account lookup

Bank-account name lookup uses server-side VietQR credentials. Add these values to the root `.env`
file or the deployment environment; never expose them through `NEXT_PUBLIC_*` variables:

```dotenv
VietQr__ClientId=<vietqr-client-id>
VietQr__ApiKey=<vietqr-api-key>
```

`POST /api/vietqr/account-lookup` returns the provider-verified account name. Creating a payout
account performs the same lookup again and stores the provider response instead of trusting a name
supplied by the frontend.

## MVP endpoints

```text
POST   /api/auth/google
POST   /api/auth/refresh
POST   /api/auth/logout

GET    /api/admin/users
PUT    /api/admin/users/{memberId}/access

POST   /api/groups
GET    /api/groups
GET    /api/groups/{groupId}
POST   /api/groups/{groupId}/members
DELETE /api/groups/{groupId}/members/{memberId}
POST   /api/groups/{groupId}/close

POST   /api/bills
GET    /api/bills?owed=false
GET    /api/bills/{billId}
PUT    /api/bills/{billId}
POST   /api/bills/{billId}/members
DELETE /api/bills/{billId}/members/{memberId}
POST   /api/bills/{billId}/calculate
POST   /api/bills/{billId}/publish
POST   /api/bills/{billId}/cancel
POST   /api/bills/{billId}/reminders
POST   /api/bills/{billId}/members/{memberId}/manual-payments

POST   /api/bill-splits/{billSplitId}/payment-order
GET    /api/payment-orders/{id}
POST   /api/integrations/payos/webhook
```

Protected endpoints use the encrypted JWE access token returned by login verification:

```http
Authorization: Bearer <access-token>
```

## Run

Docker and Google Cloud Run deployment: [setup and required configuration](docs/CLOUD_RUN.md).

For a fresh local checkout, copy `.env.example` to `.env` at the repository root
and fill in your credentials. Existing local `.env` values should be retained.
`DotEnvLoader` loads this file before application configuration; environment
variables already set by the host take precedence. `.env` is ignored by Git and
excluded from Docker/Cloud Build uploads. `appsettings*.json` contains non-secret
defaults only. Keep the access-token encryption key stable to preserve sessions.

```powershell
dotnet build BillSplitService.slnx
dotnet test BillSplitService.slnx
dotnet run --project src/BillSplitService.Api
```

## PayOS collection and admin-approved payout

The current payment flow uses PayOS `PaymentOrder` collection and a verified PayOS webhook to update
`PaymentOrder`, `BillSplit`, `Payment`, and `Bill` state. The beneficiary requests a payout, then an administrator manually funds/syncs the PayOS payout account and approves the request. Only after approval does the outbox worker submit and poll the transfer. See
`docs/Splitly_Collection_Auto_Payout_Implementation_Guide.md` and `docs/AUTO_PAYMENT_STATUS_FIX.md`.

Keep PayOS credentials outside source control. Configure `PayOS:ClientId`, `PayOS:ApiKey`,
`PayOS:ChecksumKey`, and the payout-channel `PayOS:PayoutChecksumKey` with environment variables or
user secrets. Register a publicly reachable HTTPS webhook URL ending in
`/api/integrations/payos/webhook`.

Refunds, OCR and automatic overdue scheduling remain outside this MVP.


Current payout workflow and endpoint contracts: [Admin-approved payouts](docs/PAYOUT_REQUEST_APPROVAL.md).
Lookup never returns mock account names; missing credentials or provider errors fail verification.


Bank account lookup now defaults to BankLookup. See [BankLookup setup](docs/BANKLOOKUP_SETUP.md) for production credentials and credit requirements.

Lookup credentials, provider and User-Agent are now stored in the database Configs table; .env lookup settings have been removed. See [database lookup configuration](docs/BANKLOOKUP_SETUP.md).
