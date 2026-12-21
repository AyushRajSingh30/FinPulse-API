<p align="center">
  <img src="https://img.shields.io/badge/FinPulse-API-0d1117?style=for-the-badge&logo=dotnet&logoColor=white" alt="FinPulse API" />
</p>

<h1 align="center">FinPulse API.</h1>

<p align="center">
  <strong>Production-grade .NET 9 Web API for Personal Finance, Expense Tracking, Loan Management, and Wealth Management.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 9" />
  <img src="https://img.shields.io/badge/MongoDB-3.10-47A248?style=flat-square&logo=mongodb&logoColor=white" alt="MongoDB" />
  <img src="https://img.shields.io/badge/Swagger-OpenAPI%20v1-85EA2D?style=flat-square&logo=swagger&logoColor=black" alt="Swagger OpenAPI" />
  <img src="https://img.shields.io/badge/License-MIT-blue?style=flat-square" alt="License: MIT" />
</p>

---

## Overview

**FinPulse API** (`FinPulse.Api.sln`) is a layered **.NET 9 ASP.NET Core Web API** backed by **MongoDB**. It powers the FinPulse web platform with precision-safe `decimal` financial calculations, strict per-user data isolation, JWT + HttpOnly refresh-cookie authentication, RBAC permissions, and OpenAPI/Swagger documentation.

The backend enforces a **5-Tier Clean Architecture** defined in [.agents/AGENTS.md](.agents/AGENTS.md):
- **Controllers** (`src/FinPulse.Api/Controllers/`) — Thin HTTP dispatchers inheriting `BaseController.ExecuteAsync`
- **Application Services & Calculations** (`src/FinPulse.Application/Services/`) — Business logic, AutoMapper DTO projection, and centralized `decimal` calculation engines
- **Domain Entities & Common** (`src/FinPulse.Domain/`) — MongoDB entities (`Decimal128` & `ObjectId` serialization), enums, exceptions, and centralized `AppMessage`
- **Infrastructure Repositories & Static Filters** (`src/FinPulse.Infrastructure/`) — MongoDB data access delegating query builders to `Infrastructure/Filter/`

---

## Core Modules & Endpoints

> Detailed request/response rules, formulas, and Postman import instructions are in [docs/API_DOCUMENTATION.md](docs/API_DOCUMENTATION.md).

| Module | Controllers | Key Capabilities |
| :--- | :--- | :--- |
| **Overview** | `OverviewController` | Executive Net Worth (`Total Assets − Total Liabilities`), verified vs. estimated split, monthly cashflow, emergency runway, and auto-captured monthly `NetWorthSnapshot` history |
| **Expense Tracker** | `FinanceTransactionsController`, `FinanceAnalyticsController`, `FinanceCreditCardsController`, `FinanceCategoriesController`, `FinanceBudgetsController`, `FinanceRecurringController` | Paginated/filtered transaction CRUD, CSV export, batch budget spend tracking, credit card outstanding & utilization, custom categories/subcategories, recurring rules, and monthly/yearly analytics |
| **Loans & Liabilities** | `LoansController` | Loan registry (Family, Bank, Personal, Vehicle EMI, Credit Card, Other), borrowing/repayment ledger, overpayment guard, Close/Reopen lifecycle, and Avalanche/Snowball payoff simulator |
| **Wealth & Goals** | `WealthController` | FD (quarterly compounding), RD, Mutual Funds/Stocks/ETFs (Buy/SIP/Dividend/Redemption ledger & XIRR), PPF/EPF/Gold/Bank balances, financial goal progress, and dynamic backend goal categories |
| **Auth, RBAC & MCP** | `AuthController`, `ReferenceTokenController`, `UserController`, `CompanyController`, `RolePermissionController`, `EmailConfigurationController`, `McpTokenController`, `AzureController` | JWT + rotating HttpOnly refresh cookies, 2FA OTP, OTP password reset (`resend-otp` → `reset-password`), Google/Microsoft OAuth, RBAC permissions, SMTP email config, and scoped MCP tokens |

---

## Technology Stack

| Category | Technology |
| :--- | :--- |
| **Runtime & Framework** | .NET 9 (`net09.0`), ASP.NET Core Web API |
| **Database** | MongoDB (`MongoDB.Driver` 3.10.0) with `Decimal128` monetary fields and string-serialized enums |
| **API Versioning & Docs** | `Asp.Versioning.Mvc` (`v1`), Swashbuckle / OpenAPI with XML documentation |
| **Mapping & Logging** | AutoMapper, Serilog (File & MongoDB sinks) with `Stopwatch` method timing |
| **Background Jobs & Storage** | Hangfire + Hangfire.Mongo, Azure Storage Blobs |

---

## Project Structure

```text
taskmanager-api/
├── FinPulse.Api.sln
├── README.md
├── .agents/AGENTS.md                  # Architecture & coding rulebook
├── docs/API_DOCUMENTATION.md          # Auth, formulas, enums & Postman guide
├── src/
│   ├── FinPulse.Domain/               # Entities, Enums, Exceptions, AppMessage
│   ├── FinPulse.Application/          # DTOs, Interfaces, Services, Calculations, Mapper
│   ├── FinPulse.Infrastructure/       # Repositories, Filter/ (Finance, Wealth, etc.), JwtUtils
│   └── FinPulse.Api/                  # Controllers, Authorization, Middlewares, Startup
└── test/                              # Unit & integration test projects
```

---

## Getting Started

### Prerequisites
- **.NET 9 SDK** (`9.0.x`)
- **MongoDB** instance (local or MongoDB Atlas)

### Build & Run

```bash
# Restore and build the API
dotnet build src/FinPulse.Api/FinPulse.Api.csproj -c Release

# Run the API (default http://localhost:5220)
dotnet run --project src/FinPulse.Api/FinPulse.Api.csproj
```

### Swagger / OpenAPI
- **Development**: Available automatically at `/swagger` and `/swagger/v1/swagger.json`.
- **Production**: Disabled by default for security; set `"Swagger": { "Enabled": true }` in configuration only if explicitly needed.

### Configuration (`appsettings.json` / Environment Variables)
Configure the following sections before deployment:
- `MongoDbSettings` (`ConnectionString`, `DatabaseName`)
- `JwtSettings` (`Secret`, `Issuer`, `Audience`, `AccessTokenExpirationMinutes`, `RefreshTokenExpirationDays`)
- `EmailSettings` / per-company SMTP configuration
- `AzureBlobSettings` (if using blob uploads)
