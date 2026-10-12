# BankLookup database configuration

Lookup settings are stored in PostgreSQL table `Configs`. The running service reads them from the database, not .env or appsettings. Keep database connection settings in the existing deployment configuration.

| Key | Value |
| --- | --- |
| BankAccountLookup:Provider | BankLookup |
| BankLookup:ApiKey | API key issued by BankLookup |
| BankLookup:ApiSecret | API secret issued by BankLookup |
| BankLookup:UserAgent | Mozilla/5.0 (compatible; BillSplitService/1.0) |

Migration `AddDatabaseConfigs` creates the table. Current local credentials were imported into it separately; migrations contain no credentials.
Update a row's Value with a database editor. Settings are read for each lookup request, so updates do not require restarting the application. Restart once to run the new backend version.

The provider uses production POST https://api.banklookup.net and GET /bank/list.
Official docs: https://banklookup.net/document/lookup.
No sandbox calls or mock account names are used. A successful lookup requires success=true and a nonempty data.ownerName.
Provider HTTP 402 maps to AccountLookupCreditExhausted; HTTP 401/403 to AccountLookupCredentialsRejected.

Frontend request remains POST /api/vietqr/account-lookup with bankBin and accountNumber. Bank BIN is mapped to the provider's own bank code.
The optional previous provider uses BankAccountLookup:Provider=VietQr and database rows VietQr:ClientId and VietQr:ApiKey.
