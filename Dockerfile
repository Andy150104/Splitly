# Build from the repository root: docker build -t bill-split-service .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY src/BillSplitService.Domain/BillSplitService.Domain.csproj src/BillSplitService.Domain/
COPY src/BillSplitService.Application/BillSplitService.Application.csproj src/BillSplitService.Application/
COPY src/BillSplitService.Infrastructure/BillSplitService.Infrastructure.csproj src/BillSplitService.Infrastructure/
COPY src/BillSplitService.Api/BillSplitService.Api.csproj src/BillSplitService.Api/
RUN dotnet restore src/BillSplitService.Api/BillSplitService.Api.csproj

COPY src/ src/
# Local appsettings and .env files are excluded from the build context.
COPY docker/appsettings.json src/BillSplitService.Api/appsettings.json
RUN dotnet publish src/BillSplitService.Api/BillSplitService.Api.csproj \
    --configuration Release --no-restore --output /app/publish \
    -p:UseAppHost=false -p:PublishTrimmed=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
# Npgsql 10 negotiates GSSAPI by default; the .NET base image omits this library.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
COPY --from=build /app/publish/ ./
USER $APP_UID
EXPOSE 8080

# Cloud Run terminates TLS and supplies PORT. exec forwards shutdown signals to .NET.
ENTRYPOINT ["sh", "-c", "exec dotnet BillSplitService.Api.dll --urls \"http://0.0.0.0:${PORT:-8080}\" \"$@\"", "--"]
