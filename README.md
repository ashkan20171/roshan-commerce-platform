# Roshan Commerce Platform

**A Full-Stack E-Commerce & Multi-Vendor Marketplace Platform**

[![Angular](https://img.shields.io/badge/Angular-20-DD0031?logo=angular&logoColor=white)](https://angular.dev/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![SQL Server](https://img.shields.io/badge/Database-SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![TypeScript](https://img.shields.io/badge/TypeScript-5.9-3178C6?logo=typescript&logoColor=white)](https://www.typescriptlang.org/)
[![License](https://img.shields.io/badge/License-TBD-lightgrey.svg)]()

Roshan Commerce Platform is a full-stack commerce and multi-vendor marketplace project designed to bring online retail, vendor operations, inventory management, accounting workflows and customer relationship management into one integrated system.

The platform combines a modern Angular frontend with an ASP.NET Core Web API and Microsoft SQL Server, with an emphasis on maintainable architecture, secure API access, business workflow automation and a responsive user experience.

> **Project status:** Active development. The repository contains implemented features from multiple development phases. Some external integrations and production-readiness tasks remain open; see [Current Limitations](#current-limitations).

## Key Features

### E-Commerce & Marketplace
- Product catalogue, categories, search, filtering and sorting
- Shopping cart, wishlist and product comparison
- Customer accounts, authentication and order management
- Multi-vendor marketplace workflows
- Vendor onboarding, product approval and seller portal
- Vendor-specific order grouping and fulfilment workflows

### Vendor Operations & Finance
- Vendor wallet and transaction ledger
- Payout request and administrative review workflows
- Vendor warehouses and inventory management
- Shipment tracking information per vendor order group
- Return and dispute management workflows
- Vendor identity and business information review workflow

### Inventory & Supply Chain
- Multi-warehouse inventory structure
- Purchase orders and goods receipt workflows
- Stock adjustments and warehouse transfers
- FIFO and weighted-average inventory valuation foundations
- Reorder-level monitoring
- Inventory-related accounting workflows

### Accounting & Financial Operations
- Double-entry accounting foundations
- Chart of accounts and journal entries
- Debit/credit balance validation
- Trial balance, income statement and balance sheet endpoints
- Financial periods and period-closing controls
- Operational event synchronisation workflows
- Refund request and reconciliation workflows

### CRM & Customer Intelligence
- Customer profiles and internal notes
- RFM-based customer segmentation
- Customer purchase and engagement overview
- Abandoned-cart detection
- Marketing message outbox and reminder workflows
- Customer loyalty and campaign foundations

### Administration & User Experience
- Role-protected administrative areas
- Vendor and customer management
- Responsive layouts and Persian RTL interface
- Angular standalone components and routing
- SEO metadata foundations
- Typed frontend API services and HTTP authentication interceptor

## Technology Stack

| Area | Technology |
|---|---|
| Frontend | Angular 20 |
| Language | TypeScript 5.9 |
| UI | HTML5, CSS3, Angular components |
| Backend | ASP.NET Core 10 Web API |
| Backend language | C# |
| Database | Microsoft SQL Server |
| Data access | Entity Framework Core |
| Authentication | JWT-based authentication |
| Real-time foundation | ASP.NET Core SignalR / Angular client |
| Testing | Node.js built-in test runner and .NET test project |
| API documentation | Swagger / OpenAPI |

## Architecture Overview

```text
┌──────────────────────────────────────────┐
│             Angular 20 Client            │
│                                          │
│  Storefront · Customer Area · Admin UI   │
│  Vendor Portal · CRM · Supply Chain      │
└────────────────────┬─────────────────────┘
                     │ HTTP / REST API
                     ▼
┌──────────────────────────────────────────┐
│           ASP.NET Core 10 API            │
│                                          │
│ Authentication · Authorisation          │
│ Catalog · Orders · Vendors · Finance     │
│ Accounting · Inventory · CRM             │
└────────────────────┬─────────────────────┘
                     │ Entity Framework Core
                     ▼
┌──────────────────────────────────────────┐
│             Microsoft SQL Server         │
│                                          │
│ Commerce · Finance · Inventory · CRM     │
└──────────────────────────────────────────┘
```

The frontend and backend are maintained as separate application areas within the repository. Backend business rules and authoritative order calculations belong on the API side rather than relying on client-provided totals.

## Repository Structure

```text
roshan-commerce-platform/
├── backend/
│   ├── src/
│   │   └── Roshan.Store.Api/
│   ├── tests/
│   └── README.md
├── database/
│   ├── phaseXX-upgrade.sql
│   └── phaseXX-rollback.sql
├── public/
│   └── assets/
├── src/
│   ├── app/
│   │   ├── core/
│   │   ├── data/
│   │   ├── pages/
│   │   └── shared/
│   ├── styles.css
│   └── main.ts
├── tests/
├── package.json
├── proxy.conf.json
└── README.md
```

## Getting Started

### Prerequisites

- Node.js and npm compatible with Angular 20
- .NET 10 SDK
- Microsoft SQL Server 2022 or a compatible supported SQL Server version
- SQL Server Management Studio (SSMS), recommended for database administration
- Git

### 1. Clone the Repository

```bash
git clone https://github.com/YOUR_USERNAME/roshan-commerce-platform.git
cd roshan-commerce-platform
```

### 2. Run the Frontend

```bash
npm install
npm start
```

Open:

```text
http://localhost:4200
```

The development server uses the repository's API proxy configuration.

### 3. Configure and Run the Backend

Open the backend setup guide:

```text
backend/README.md
```

Configure the SQL Server connection string, authentication settings and other environment-specific values using local configuration or .NET User Secrets.

Do not commit passwords, JWT signing keys, connection strings containing credentials or provider API secrets.

From the repository root, the API can be started with:

```bash
dotnet run --project backend/src/Roshan.Store.Api/Roshan.Store.Api.csproj
```

Apply the appropriate database migration or phase upgrade script before using the corresponding features.

### 4. Build the Frontend

```bash
npm run build
```

### 5. Run Architecture Tests

```bash
npm test
```

The backend test project is located at:

```text
backend/tests/Roshan.Store.Api.Tests/
```

Run its tests with:

```bash
dotnet test backend/tests/Roshan.Store.Api.Tests/Roshan.Store.Api.Tests.csproj
```

## Database Upgrade Strategy

The `database` directory contains phase-specific SQL upgrade and rollback scripts.

For an existing installation:

1. Back up the database.
2. Identify the current database phase.
3. Review the matching upgrade script.
4. Execute the script against the intended database.
5. Verify the schema and application behaviour.
6. Keep the backup until the upgrade has been validated.

**Do not run an initial database migration against an existing database without first reviewing its schema and migration history.** Rollback scripts may remove phase-specific data and should be reviewed before execution.

## Engineering Principles

The project is developed with an emphasis on:

- Separation of concerns and modular application structure
- Server-side validation of business-critical operations
- Role-based access control
- Secure password handling and token-based authentication
- Financial transaction traceability and duplicate-operation protection
- Consistent inventory and order workflows
- Database upgrade and rollback documentation
- Responsive and accessible user interfaces
- Clear separation between implemented functionality and external-service dependencies

## Current Limitations

This repository is an actively developed project, not a claim of a fully certified production deployment.

The following areas require configuration, integration or further validation before production use:

- Payment gateway processing and actual bank transfers
- Live SMS and email provider delivery
- Automated identity verification through an external KYC provider
- Production-grade shipping carrier integrations
- Stimulsoft report engine licensing, runtime integration and report templates
- Advanced tax, refund, foreign-exchange and financial compliance scenarios
- Production deployment, observability, load testing and security assessment
- Full end-to-end testing against a configured SQL Server environment

A queued message, approved payout or recorded refund reference must not be interpreted as proof that an external provider has completed the corresponding operation.

## Roadmap

The project is being extended incrementally, with planned improvements including:

- Business intelligence and management dashboards
- Sales forecasting and demand analysis
- Product and customer profitability analytics
- Advanced reporting and export workflows
- Deeper accounting and inventory automation
- Payment, shipping and communication provider integrations
- Automated testing and production deployment pipelines

## Contributing

Contributions, code reviews and constructive technical feedback are welcome.

For substantial changes:

1. Open an issue describing the problem or proposed improvement.
2. Keep changes focused and maintainable.
3. Include tests for new business rules.
4. Document database changes and configuration requirements.
5. Avoid committing secrets or real customer information.

## Author

**Ashkan**

Software Engineering Project | Full-Stack Development | E-Commerce & Enterprise Applications

---

*Roshan Commerce Platform — Building a modular foundation for modern commerce and business operations.*
