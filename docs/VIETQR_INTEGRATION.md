> **Legacy/manual direct-transfer flow.** This document describes VietQR that pays the bill owner directly. It does **not** provide automatic bill-status updates by itself. For the current auto-status architecture, use `Splitly_Collection_Auto_Payout_Implementation_Guide.md` and `AUTO_PAYMENT_STATUS_FIX.md`.

# VietQR integration flow

## Goal

When the bill owner publishes a VND bill, every `BillSplit` receives a payment email containing a VietQR that points to the owner's bank account and pre-fills that member's amount.

The payment destination is stored on the **bill** as a snapshot. This is intentional: changing a bank account for a future bill must not silently change old payment instructions.

## API flow

### 1. Get the VietQR bank directory

```http
GET /api/vietqr/banks
Authorization: Bearer <access-token>
```

Use the returned `bin` and bank display name in the UI bank selector.

### 2. Create the bill, add members, and calculate splits

Use the existing bill endpoints.

### 3. Configure the owner's receiving bank account

```http
PUT /api/bills/{billId}/vietqr-payment
Authorization: Bearer <access-token>
Content-Type: application/json

{
  "bankBin": "970415",
  "bankName": "VietinBank",
  "accountNumber": "113366668888",
  "accountName": "TRAN DUY ANH"
}
```

This operation is owner-only and draft-only. The bill must use `VND`.

### 4. Publish the bill

```http
POST /api/bills/{billId}/publish
Authorization: Bearer <access-token>
```

Publishing creates one `PaymentRequest` email job **per `BillSplit`**. The job references the split ID instead of only the bill ID, so the email worker knows the exact amount for that recipient.

The generated transfer content is:

```text
SPLITLY <BillSplitId without dashes>
```

The VietQR image URL is generated with:

- bank BIN = bill owner's selected bank
- account number = bill owner's receiving account
- amount = member's assigned amount (or remaining amount for a reminder)
- `addInfo` = unique Splitly transfer content
- account name = bill owner's beneficiary name

### 5. Payment reminders

The existing reminder endpoint now queues a job against the specific `BillSplit`, so reminder QR codes use `RemainingAmount` instead of the original full amount.

## Configuration

```json
"VietQr": {
  "ImageBaseUrl": "https://img.vietqr.io/image",
  "Template": "compact2"
}
```

For production, replace `Template` with your own VietQR template ID if desired.

## Important: QR generation does not confirm payment

This integration only creates payment instructions / QR codes and sends them by email.

Scanning and transferring money does **not** automatically change the Splitly database. To automatically mark a split as paid, add a bank transaction reconciliation integration (for example a provider/webhook such as payOS/Casso or a bank API). The unique `SPLITLY <BillSplitId>` transfer content has already been added specifically so a future webhook can map an incoming transaction back to the correct `BillSplit`.

A safe future reconciliation flow is:

1. Receive a signed provider webhook.
2. Verify webhook signature and idempotency key.
3. Parse the `SPLITLY ...` transfer content.
4. Resolve the `BillSplit`.
5. Validate received amount and destination account.
6. Create `Payment` only once for the provider transaction ID.
7. Refresh bill/split payment status.
8. Queue confirmation email and audit log.
