# PayOS payout request and approval

This workflow supersedes the immediate automatic payout described in the older collection guides.

1. A verified collection webhook updates the payment and bill only. No transfer is scheduled.
2. The beneficiary calls `POST /api/payment-orders/{id}/payout-request` without a body.
   The order must be Collected and belong to the signed-in beneficiary. The amount and bank
   destination come from the collected order, never from client input. Repeating the request
   returns the existing payout. Each collected order can be withdrawn once.
3. Admin lists requests with `GET /api/admin/payouts/review-required`.
   This now includes AwaitingApproval alongside failed payouts.
4. Admin manually funds/syncs the PayOS payout account outside this API.
5. Admin calls `POST /api/admin/payouts/{id}/approve` without a body.
   This records an audit entry and queues the transfer atomically. Repeated approval does not
   queue a second transfer. Approval requires the payouts resolve permission.
6. The worker submits the payout and polls PayOS until it succeeds or requires review.
   Approval means Pending, not Settled; only provider-confirmed success means Settled.
   Terminal failures use the existing admin retry endpoint after review.

States: AwaitingApproval -> Pending -> Processing -> Settled / RequiresReview.

Old InitiatePayout outbox messages and PaymentCollected queue events no longer initiate
transfers. Review outstanding legacy payouts before switching deployments. Already-submitted
provider transfers must be reconciled; discarding an old event does not cancel a bank transfer.
No database schema migration is required: payout statuses are stored as strings.

## Real bank account lookup

Official documentation: https://vietqr.io/lookup/ and https://payos.vn/docs/api/.
VietQR documents POST https://api.vietqr.io/v2/lookup with x-client-id and x-api-key.
A published specification alone does not prove the endpoint is available for a particular account.
Configure VietQr__ClientId and VietQr__ApiKey with credentials authorized for lookup.
No mock fallback is used, even if an old AllowMockInDevelopment setting remains configured.
PayOS payout creation is a money transfer and must not be used to discover an account name.

Missing credentials -> AccountLookupUnavailable (503).
HTTP 401/403 -> AccountLookupCredentialsRejected (503).
Provider code 47 -> AccountLookupPlanUnsupported (503); lookup plan must be enabled by VietQR/Casso.
HTTP 429 -> AccountLookupRateLimited (429).
Timeout, transport error or unrecognized provider response -> AccountLookupUnavailable (503).
Only a successful provider response with a nonempty accountName verifies a bank account.
Bank directory metadata and generated QR images do not verify the holder name.
