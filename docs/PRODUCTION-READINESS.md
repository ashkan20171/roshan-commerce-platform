# Roshan Store — Production Readiness Runbook

## Before deployment

- [ ] Select and implement a real payment provider using its current official merchant documentation.
- [ ] Configure and test signed payment callbacks, replay protection, idempotency, settlement reconciliation, and refunds.
- [ ] Select a carrier and implement authenticated rate, label, and tracking APIs.
- [ ] Generate and commit EF Core migrations from the current source; do not generate a second `InitialCreate` over an existing database.
- [ ] Run `dotnet restore`, `dotnet build backend/Roshan.Store.slnx -c Release`, and `dotnet test backend/Roshan.Store.slnx -c Release`.
- [ ] Run `npm install`, `npm test`, and `npm run build`.
- [ ] Replace every secret in `.env`; do not commit `.env`, credentials, certificates, or production connection strings.
- [ ] Put the web service behind HTTPS at a trusted reverse proxy. Restrict SQL Server to the private application network; do not publish port 1433 publicly.
- [ ] Configure trusted forwarded headers at the proxy boundary before relying on client IP rate limiting or HTTPS redirect behavior.
- [ ] Configure persistent storage for product uploads and verify file backup/restore.
- [ ] Configure SMTP credentials through a secret manager and test delivery/bounce handling.
- [ ] Configure centralized logs, alerting, uptime checks, and retention policies. Never log passwords, access tokens, card data, or full payment secrets.
- [ ] Configure database backups and perform a restore drill into a separate database/server.
- [ ] Review privacy notice, cookie policy, terms, returns, tax, consumer-rights and data-retention requirements for the countries where the store operates.

## CI checks

GitHub Actions runs frontend architecture checks and production build, plus backend restore/build/unit tests on pushes and pull requests to `main` or `master`.

## Docker backup

Run from the repository root in PowerShell after `docker compose up`:

```powershell
Copy-Item .env.example .env # only for first-time setup; then edit .env securely
.\scripts\backup-sqlserver-docker.ps1 -DatabaseName RoshanStoreDb
```

The script creates a compressed SQL Server backup in `./backups`. Copy it to encrypted off-site storage and regularly test a restore. The script assumes the SQL Server 2022 container includes `sqlcmd` at `/opt/mssql-tools18/bin/sqlcmd`.

## Current limitations

The payment gateway remains intentionally unconfigured and fails closed. Carrier API integration, automated refunds, production observability provider, and end-to-end SQL Server tests are not included. Do not expose the store publicly until the relevant checklist items are completed.
