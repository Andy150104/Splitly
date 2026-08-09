# Splitly + SePay Bank Hub

This patch implements the backend flow for multi-user bank receiving accounts:

```text
Member connects own bank once
        ↓
SePay Bank Hub Hosted Link
        ↓
Splitly stores MemberPaymentAccount
        ↓
Owner publishes bill
        ↓
VietQR uses owner's default bank + split.PaymentCode
        ↓
Participant transfers directly to owner
        ↓
SePay Balance Change IPN
        ↓
Splitly RecordPayment()
        ↓
AwaitingPayment / PartiallyPaid → Paid
```

Money does **not** pass through a Splitly-owned bank account.

## 1. Configuration

The source defaults to Bank Hub Sandbox:

```json
"SePay": {
  "BankHubBaseUrl": "https://bankhub-api-sandbox.sepay.vn",
  "ClientId": "",
  "ClientSecret": "",
  "CompletionRedirectUri": "http://localhost:3000/settings/payment-accounts",
  "IpnApiKey": ""
}
```

Do not commit credentials. For local development:

```powershell
dotnet user-secrets set "SePay:ClientId" "YOUR_SANDBOX_CLIENT_ID" --project .\src\BillSplitService.Api
dotnet user-secrets set "SePay:ClientSecret" "YOUR_SANDBOX_CLIENT_SECRET" --project .\src\BillSplitService.Api
dotnet user-secrets set "SePay:IpnApiKey" "YOUR_SEPAY_IPN_API_KEY" --project .\src\BillSplitService.Api
```

Do not keep the SMTP App Password in `appsettings.json`. Move it to user-secrets (and rotate any credential that has already been committed or shared).

## 2. Start bank connection

Authenticated Splitly request:

```http
POST /api/payment-accounts/sepay/connect
Authorization: Bearer <SPLITLY_ACCESS_TOKEN>
```

Backend actions:

1. Create a SePay Bank Hub company once for the current Splitly member.
2. Configure that company as Active, `transaction_amount = Unlimited`, and payment-code recognition using prefix `SL` plus exactly 8 numeric characters.
3. Create a `LINK_BANK_ACCOUNT` link token.
4. Return `hostedLinkUrl`.

Example response:

```json
{
  "success": true,
  "data": {
    "hostedLinkUrl": "https://...",
    "expiresAtUtc": "2026-08-09T05:00:00Z"
  }
}
```

Open `hostedLinkUrl` with SePay Hosted Link / SDK.

## 3. Sync the linked bank

When Hosted Link reports `FINISHED_BANK_ACCOUNT_LINK`, call:

```http
POST /api/payment-accounts/sepay/sync
Authorization: Bearer <SPLITLY_ACCESS_TOKEN>
```

The backend calls Bank Hub `GET /v1/bank-account?company_xid=...`, maps `brand_name` to the VietQR bank directory, and upserts `MemberPaymentAccount`.

List accounts:

```http
GET /api/payment-accounts
Authorization: Bearer <SPLITLY_ACCESS_TOKEN>
```

Choose another default account:

```http
PUT /api/payment-accounts/{paymentAccountId}/default
Authorization: Bearer <SPLITLY_ACCESS_TOKEN>
```

## 4. Publish bill

Existing endpoint:

```http
POST /api/bills/{billId}/publish
Authorization: Bearer <SPLITLY_ACCESS_TOKEN>
```

Priority:

1. Use the owner's default connected `MemberPaymentAccount` if available.
2. Otherwise allow the existing manual VietQR destination as a fallback.
3. If neither exists, return `PaymentAccountRequired`.

For every BillSplit, publish assigns a unique code:

```text
SL########
```

Example:

```text
SL08319472
```

The email worker and `GET /api/bills/{id}` use this code as VietQR `addInfo`.

## 5. Configure Balance Change IPN

Configure SePay Bank Hub to call a public HTTPS endpoint:

```text
POST https://YOUR_PUBLIC_API/api/integrations/sepay/ipn
```

For local testing expose the API with ngrok/cloudflared. `localhost` cannot be reached by SePay.

The patch verifies:

```http
Authorization: Apikey YOUR_SEPAY_IPN_API_KEY
```

Expected SePay payload fields:

```json
{
  "gateway": "MBBank",
  "transaction_date": "2026-08-09 10:30:00",
  "account_number": "0123456789",
  "bank_account_xid": "...",
  "va": null,
  "payment_code": "SL08319472",
  "content": "SL08319472",
  "transfer_type": "credit",
  "amount": 100000,
  "reference_code": "FT123456",
  "accumulated": 0,
  "transaction_id": "..."
}
```

The API acknowledges a valid processed/ignored/review event with:

```json
{
  "success": true
}
```

## 6. Reconciliation rules

The backend uses:

```text
payment_code
+ bank_account_xid
+ account_number
+ amount
```

It does **not** match only by amount.

Rules:

- `debit` → ignored.
- duplicate SePay `transaction_id` → ignored idempotently.
- missing/unknown payment code → `RequiresReview`.
- wrong receiving account → `RequiresReview`.
- amount < remaining → records partial payment.
- amount == remaining → records full payment and marks split Paid.
- amount > remaining → `RequiresReview`; it does not corrupt the bill totals.

Every incoming event is written to `PaymentReconciliations` for audit/debugging.

## 7. Database changes

New tables:

```text
MemberPaymentConnections
MemberPaymentAccounts
PaymentReconciliations
```

New important fields:

```text
Bill:
  ReceivingPaymentAccountId
  ReceivingProvider
  ReceivingProviderBankAccountXid

BillSplit:
  PaymentCode

Payment:
  Provider
  ExternalReference
```

`Payment.ExternalReference` and SePay transaction IDs are unique to prevent duplicate payments.

## 8. Frontend flow

```text
No account
  ↓
POST /api/payment-accounts/sepay/connect
  ↓
open hostedLinkUrl
  ↓
FINISHED_BANK_ACCOUNT_LINK
  ↓
POST /api/payment-accounts/sepay/sync
  ↓
GET /api/payment-accounts
  ↓
show "Connected / automatic confirmation"
```

For bill detail, poll every 5-10 seconds for MVP or later use SignalR. The IPN changes the DB server-side, so an already-open browser needs a refetch to show `Paid`.

## 9. Important production check

Before production, confirm with SePay that your merchant contract supports the intended mapping:

```text
1 Splitly Member → 1 SePay Bank Hub Company
```

Also confirm company/transaction quotas and IPN credentials for your merchant account.

## Official references

- Bank Hub API auth: https://developer.sepay.vn/en/bankhub/api/tong-quan-api
- Access token: https://developer.sepay.vn/en/bankhub/api/tao-token
- Create Company: https://developer.sepay.vn/vi/bankhub/api/cong-ty/tao-cong-ty
- Edit Company: https://developer.sepay.vn/vi/bankhub/api/cong-ty/chinh-sua-cong-ty
- Create Link Token: https://developer.sepay.vn/vi/bankhub/api/link-token/tao-link-token
- Bank Account list: https://developer.sepay.vn/en/bankhub/api/tai-khoan-ngan-hang/danh-sach-tai-khoan
- Balance Change IPN: https://developer.sepay.vn/en/bankhub/thong-bao-bien-dong-so-du
