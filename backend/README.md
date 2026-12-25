# Roshan Store API — Phase 6

Database-backed API for Roshan Store using ASP.NET Core Web API, Entity Framework Core 10 and SQL Server.

## Requirements

- .NET 10 SDK
- SQL Server 2019+ / SQL Server Express / LocalDB
- Visual Studio 2026 or compatible IDE
- Node.js 20.19+ and npm for the Angular application

## 1. Configure secrets

Open PowerShell in `backend/src/Roshan.Store.Api`:

```powershell
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "replace-with-a-random-secret-at-least-32-bytes-long"
dotnet user-secrets set "ConnectionStrings:RoshanDb" "Server=(localdb)\MSSQLLocalDB;Database=RoshanStoreDb;Trusted_Connection=True;TrustServerCertificate=True"
```

Use a unique, random JWT key in each environment. Never commit secrets or production connection strings.

Optional: create the first administrator before the initial API run. Set both variables in the same PowerShell session that will start the API:

```powershell
$env:ROSHAN_ADMIN_EMAIL="admin@example.com"
$env:ROSHAN_ADMIN_PASSWORD="Use-A-Unique-Strong-Password"
```

The seed process creates this administrator only when both values are present and the email is not already registered. It does not create a public default admin account.

## 2. Create and apply the database migration

From the `backend` directory:

```powershell
dotnet tool restore
```

Then move to `backend/src/Roshan.Store.Api`:

```powershell
dotnet restore
dotnet ef migrations add InitialCreate
dotnet ef database update
```

A design-time DbContext factory lets EF generate migrations without starting the web host. The application runs `MigrateAsync()` at startup to apply migrations that have already been created. To override the design-time migration connection, set `ROSHAN_DB_CONNECTION` before running `dotnet ef`. The first migration must be generated once using the commands above.

## 3. Run the API

From `backend/src/Roshan.Store.Api`:

```powershell
dotnet dev-certs https --trust
dotnet run
```

Swagger: `https://localhost:7041/swagger`

Health endpoint: `https://localhost:7041/health`

## 4. Run Angular

Open a second terminal at the repository root:

```powershell
npm install
npm start
```

Angular runs at `http://localhost:4200`. The development proxy forwards `/api` requests to `https://localhost:7041`; the local development certificate is accepted by the proxy configuration.

## API endpoints

| Method | Endpoint | Access | Purpose |
|---|---|---|---|
| GET | `/health` | Public | Health check |
| GET | `/api/categories` | Public | Categories |
| GET | `/api/products` | Public | Catalog, search, filters, sorting and paging |
| GET | `/api/products/{id}` | Public | Product details |
| GET | `/api/products/slug/{slug}` | Public | Product by SEO slug |
| POST | `/api/auth/register` | Public | Customer registration |
| POST | `/api/auth/login` | Public | Customer login |
| POST | `/api/orders` | JWT | Create order with database price/stock validation |
| GET | `/api/orders` | JWT | Current customer's order history |
| GET | `/api/orders/{id}` | JWT | Current customer's order details |
| POST | `/api/products` | Admin JWT | Create product |
| PUT | `/api/products/{id}` | Admin JWT | Update product |
| GET | `/api/admin/dashboard` | Admin JWT | Admin dashboard summary |
| GET | `/api/admin/products` | Admin JWT | All products, including inactive products |
| POST/PUT | `/api/admin/products[/{id}]` | Admin JWT | Create/update products |
| GET | `/api/admin/categories` | Admin JWT | Category management list |
| POST/PUT/DELETE | `/api/admin/categories[/{id}]` | Admin JWT | Create/update/delete categories |
| GET | `/api/admin/orders` | Admin JWT | Recent orders and line items |
| PATCH | `/api/admin/orders/{id}/status` | Admin JWT | Update order status |
| GET | `/api/admin/customers` | Admin JWT | Customer list and order counts |

## Frontend integration delivered in Phase 4

- Homepage featured products now load from the API.
- Product listing and product details load from SQL Server through the API.
- Product comparison rehydrates selected products from the API.
- Registration and email/password login use the API.
- JWT is kept in `sessionStorage` for the current browser session and attached to API requests by an HTTP interceptor.
- Account page shows the signed-in customer and their order history.
- Checkout submits product IDs and quantities; the API recalculates prices and validates stock.
- Cart persists product snapshots so new catalog products survive a page reload. Client-side prices are display-only; the server remains authoritative.

## Security and production notes

- Passwords are hashed using ASP.NET Core `PasswordHasher<T>`.
- JWT key is mandatory and must be at least 32 bytes.
- Admin endpoints require the Admin role.
- Orders use serializable database transactions while validating and decrementing stock.
- CORS origins are explicit; Angular development requests use the local proxy.
- JWT stored in browser session storage is exposed to same-origin JavaScript. For production, apply a reviewed XSS/CSP strategy and consider a secure, HttpOnly cookie/BFF architecture.
- Add rate limiting, email verification, password reset, refresh-token/session revocation, audit logging, backup/restore and production secrets management before public launch.
- Real payment gateway integration, live carrier rates, SMS delivery and real refunds are not implemented. New orders remain `PendingPayment` until a verified payment provider is integrated; no payment is captured in this phase.
- Shipping currently uses the configured flat-rate estimate and free-shipping threshold; it is not a live carrier quote.

## Known boundary

The graphical admin panel is available at `/admin` for accounts with the Admin role. Payment provider integration, live carrier rates, customer address book and contact/newsletter delivery remain future work. Product image upload is available through the admin API.

## Phase 8 additions

- `GET /health/live` — process liveness.
- `GET /health/ready` — SQL Server readiness; returns 503 when unavailable.
- `GET /api/admin/audit-logs` — latest admin mutation audit events (Admin JWT).
- `GET /api/admin/payments` — latest payment attempts (Admin JWT).
- `GET /api/payments/orders/{orderId}` — current customer's payment attempts for an owned order.
- `POST /api/payments/orders/{orderId}/session` records a payment attempt and returns 503 until a real provider adapter is selected and configured.

Rate limits are per IP and in-memory: global 180/minute, authentication 8/minute and payment initiation 12/minute. Behind a reverse proxy, configure trusted forwarded headers and use a distributed rate limiter for multi-instance deployments. Admin mutation audit events omit IP addresses and request bodies.

Phase 8 database entities require a migration. If upgrading an existing database, create `Phase8Operations` and apply it. If this checkout has no migrations and the database is new, create `InitialCreate` once instead. See `PHASE8-CHANGELOG.md`.


## Phase 11 business APIs

| Method | Endpoint | Access | Purpose |
|---|---|---|---|
| GET | `/api/admin/business/crm/summary` | Admin JWT | Customer order value, order count, last order and loyalty balance |
| GET | `/api/admin/business/loyalty/transactions` | Admin JWT | Loyalty ledger |
| POST | `/api/admin/business/loyalty/adjustments` | Admin JWT | Documented manual point adjustment |
| POST | `/api/admin/business/loyalty/award-delivered/{orderId}` | Admin JWT | One-time reward for a delivered order |
| GET | `/api/admin/business/finance/entries` | Admin JWT | Manual income/expense ledger |
| GET | `/api/admin/business/finance/summary` | Admin JWT | Manual ledger totals and separate order sales |
| POST | `/api/admin/business/finance/entries` | Admin JWT | Add manual income/expense entry |
| GET | `/api/account/loyalty` | Customer JWT | Current customer's points balance and history |

Create and apply the Phase 11 migration before running the new endpoints. Finance entries are append-only and do not constitute a double-entry accounting system.

## Phase 19 — Vendor finance and inventory

For an existing Phase 18 SQL Server database, back it up and execute `database/phase19-upgrade.sql` once. The script adds vendor order groups, a signed vendor ledger, payout requests, warehouses and inventory, allocates a zero-default line discount column, and backfills delivered vendor order lines into opening ledger credits. Do not run `InitialCreate` against an existing database.

Vendor endpoints (JWT role `Vendor`):
- `GET /api/vendors/finance/summary`
- `GET /api/vendors/finance/ledger`
- `GET|POST /api/vendors/finance/payouts`
- `GET|POST /api/vendors/warehouses`
- `GET /api/vendors/inventory`
- `PUT /api/vendors/inventory/{productId}`

Admin endpoints (`AdminOnly`):
- `GET /api/admin/vendor-finance/summary`
- `GET /api/admin/vendor-finance/order-groups`
- `GET /api/admin/vendor-finance/vendors/{vendorId}/ledger`
- `GET /api/admin/vendor-finance/payouts`
- `POST /api/admin/vendor-finance/payouts/{id}/approve|reject|mark-paid`

A payout request reserves the requested balance with a negative ledger entry. Rejection releases the reservation with an idempotent positive entry. Approval does not transfer money. `mark-paid` records a manually verified bank reference and is intentionally not connected to a bank API.

## Phase 20 operations APIs

- Vendor fulfillment and KYC: `/api/vendors/operations/*` (Vendor role)
- Customer return requests: `/api/account/vendor-returns` (authenticated customer)
- Admin shipment confirmation, return review, KYC review and shipping allocation: `/api/admin/vendor-operations/*` (`AdminOnly` policy)

For an existing Phase 19 database, execute `database/phase20-upgrade.sql` after a backup. Seller delivery reports remain pending until admin confirmation; no carrier, refund or identity-verification provider is connected.

## Phase 21 financial operations

Customer refund routes are available under `/api/account/refunds`. Admin refund review and statement reconciliation are under `/api/admin/finance-operations`. For a Phase 20 database, back up SQL Server and execute `database/phase21-upgrade.sql`. Refund approval is not a money transfer; only record a provider refund reference after confirming the real provider transaction. Statement reconciliation is manual entry and does not connect to a bank API.


## Phase 22 accounting API

All routes under `/api/admin/accounting` require the AdminOnly policy. Run `database/phase22-upgrade.sql` against a backed-up Phase 21 database. The reports use posted journal entries only. Operational auto-posting and Stimulsoft runtime integration are not included in this phase.

## Phase 24 supply chain

Apply `database/phase24-upgrade.sql` from the repository root to an existing Phase 23 database. The admin supply-chain API is rooted at `/api/admin/supply-chain` and requires `AdminOnly`. Purchase receipts update warehouse balances and inventory cost lots transactionally; accounting entries require an open fiscal period. See the repository root `PHASE24-CHANGELOG.md` for endpoints and operational limits.
