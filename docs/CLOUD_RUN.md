# Docker and Google Cloud Run

Run commands from the repository root. The image builds the .NET 10 API in Release,
keeps EF Core migrations and Swagger XML documentation, and runs as a non-root user.
It includes the native GSSAPI library used by Npgsql 10 for PostgreSQL negotiation.
It listens on `0.0.0.0:${PORT}`, defaulting to port `8080` for local Docker.
No C# business logic is changed.

## Configuration

The Docker image uses `docker/appsettings.json` for non-secret defaults. Existing
`src/**/appsettings*.json`, `.env`, local secrets, and build outputs are excluded
from Docker builds and Cloud Build uploads. Local `dotnet run` configuration is
unaffected. Supply deployment settings through environment variables or Secret
Manager; nested .NET configuration keys use double underscores.

| Environment variable | Value to supply |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string reachable from Cloud Run. Required at startup. |
| `Authentication__AccessToken__EncryptionKey` | Base64 encoding of exactly 32 random bytes. Keep the same key across revisions so existing sessions continue to work. |
| `Authentication__Google__ClientId` | Google OAuth Web Client ID used by the frontend. |
| `Authorization__BootstrapAdministratorEmails` | Existing administrator bootstrap allowlist, if used. |
| `RabbitMQ__Host`, `RabbitMQ__Username`, `RabbitMQ__Password` | Reachable RabbitMQ host and credentials. RabbitMQ remains enabled by default. |
| `RabbitMQ__Port`, `RabbitMQ__VirtualHost` | Broker port and virtual host, if different from `5672` and `/`. |
| `Email__From`, `Email__Smtp__Username`, `Email__Smtp__Password` | SMTP sender and credentials. |
| `Email__Smtp__Host`, `Email__Smtp__Port`, `Email__Smtp__EnableSsl` | Override if not using Gmail SMTP on port `587` with TLS. |
| `App__BaseUrl` | Public HTTPS frontend URL used by email links. |
| `PayOS__ClientId`, `PayOS__ApiKey`, `PayOS__ChecksumKey` | Existing collection-channel credentials. |
| `PayOS__PayoutClientId`, `PayOS__PayoutApiKey`, `PayOS__PayoutChecksumKey` | Existing payout-channel credentials, if payouts are used. |
| `PayOS__ReturnUrl`, `PayOS__CancelUrl` | Public HTTPS frontend callback URLs. |

Bank lookup credentials remain in the database `Configs` table. See
[BankLookup setup](BANKLOOKUP_SETUP.md). Use the existing database to preserve
users, bills, payout state, and lookup configuration. The image does not contain
PostgreSQL or RabbitMQ. `localhost` inside Cloud Run refers to the container, so
use external endpoints, VPC networking, or a configured Cloud SQL connection.

## Build and run locally

```powershell
docker build --platform linux/amd64 -t bill-split-service:local .
docker run --rm -p 8080:8080 --env-file .env bill-split-service:local
```

Before running, set the variables above in the local `.env`. For PostgreSQL and
RabbitMQ running on the Windows host, use `host.docker.internal` as the host.
Docker does not load `.env` automatically; `--env-file` injects it without copying
the file into the image. Use plain `KEY=value` entries without enclosing quotes
for Docker's env-file format. Swagger remains Development-only, matching the API.

## Deploy to Cloud Run

Replace the example identifiers below. Enable Cloud Run, Cloud Build, Artifact
Registry and Secret Manager APIs, and create the Artifact Registry Docker
repository first. Create Secret Manager secrets with the existing production
values, using the names shown in `--set-secrets` or adapting the mapping. Grant
the runtime service account access to those secrets and the database. The Cloud
Build service account needs permission to push to the repository.

```powershell
$projectId = "YOUR_PROJECT_ID"
$region = "asia-southeast1"
$repository = "YOUR_DOCKER_REPOSITORY"
$runtimeServiceAccount = "YOUR_RUNTIME_SERVICE_ACCOUNT@$projectId.iam.gserviceaccount.com"
$image = "$region-docker.pkg.dev/${projectId}/${repository}/bill-split-service:v1"

gcloud builds submit . --project $projectId --tag $image

gcloud run deploy bill-split-service `
  --project $projectId `
  --region $region `
  --image $image `
  --service-account $runtimeServiceAccount `
  --port 8080 `
  --cpu 1 `
  --memory 512Mi `
  --min 1 `
  --max 1 `
  --no-cpu-throttling `
  --allow-unauthenticated `
  --set-env-vars "Authentication__Google__ClientId=YOUR_GOOGLE_CLIENT_ID,RabbitMQ__Host=YOUR_BROKER_HOST,Email__From=YOUR_SENDER_EMAIL,Email__Smtp__Username=YOUR_SMTP_USERNAME,App__BaseUrl=https://YOUR_FRONTEND,PayOS__ReturnUrl=https://YOUR_FRONTEND/bills,PayOS__CancelUrl=https://YOUR_FRONTEND/bills" `
  --set-secrets "ConnectionStrings__DefaultConnection=postgres-connection:1,Authentication__AccessToken__EncryptionKey=access-token-key:1,RabbitMQ__Username=rabbitmq-username:1,RabbitMQ__Password=rabbitmq-password:1,Email__Smtp__Password=smtp-password:1,PayOS__ClientId=payos-client-id:1,PayOS__ApiKey=payos-api-key:1,PayOS__ChecksumKey=payos-checksum-key:1,PayOS__PayoutClientId=payos-payout-client-id:1,PayOS__PayoutApiKey=payos-payout-api-key:1,PayOS__PayoutChecksumKey=payos-payout-checksum-key:1"
```

The example assumes collection, payouts, SMTP, and RabbitMQ are all in use. Remove
unused secret mappings and add broker/SMTP overrides and the administrator
allowlist when needed. Keep `RabbitMQ__UseRabbitMQ=true` for the existing broker
flow; setting it to `false` selects the existing in-memory transport and is a
deliberate deployment choice. For Cloud SQL, add `--add-cloudsql-instances` and a
matching Npgsql socket connection string; for private PostgreSQL/RabbitMQ, configure
VPC egress separately.

`--allow-unauthenticated` permits the frontend and PayOS webhook to reach Cloud
Run. The API's existing authentication, permission checks, and webhook signature
validation still apply. Register the deployed HTTPS API URL plus
`/api/integrations/payos/webhook` with PayOS.

## Preserve worker and startup behavior

Email jobs and approved payouts run in background workers. Keep instance-based
billing (`--no-cpu-throttling`) and at least one minimum instance so workers have
CPU even without HTTP requests. This also incurs charges while the instance is
idle. Start with one maximum instance: existing workers do not coordinate claims
across instances. Cloud Run may briefly overlap instances during deployments or
maintenance even with this limit; the setting does not guarantee exactly-once
worker execution. Review distributed claiming before scaling workers, and avoid
deploying while a critical payout batch is running.

Database migrations remain enabled on startup. The database must be reachable
and the configured user must have migration permissions. If migrations are
managed separately, apply the current migrations first and set
`Database__ApplyMigrationsOnStartup=false`. Production does not seed sample data.

Cloud Run terminates HTTPS before forwarding HTTP to the container. The image
enables ASP.NET Core forwarded headers so the existing HTTPS middleware sees the
original scheme. This setting trusts forwarded headers; use the image behind
Cloud Run's managed proxy or another trusted proxy.

## Verify after deployment

Check Cloud Run logs for successful migrations, RabbitMQ connection, and both
workers starting. An unauthenticated `GET /api/groups` should return `401`, which
checks routing and the authentication middleware. Then verify Google login, a
bill read/write, email delivery, bank lookup, and PayOS webhook handling with your
test credentials. Check payout approval and processing in the provider's test
environment before using production funds.

References: [Cloud Run container contract](https://docs.cloud.google.com/run/docs/container-contract),
[background CPU and minimum instances](https://docs.cloud.google.com/run/docs/about-instance-autoscaling),
[deployment flags](https://docs.cloud.google.com/sdk/gcloud/reference/run/deploy),
[Npgsql security and GSSAPI](https://www.npgsql.org/doc/security),
[ASP.NET Core forwarded headers](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0).
