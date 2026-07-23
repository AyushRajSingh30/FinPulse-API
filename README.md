<p align="center">
  <img src="https://img.shields.io/badge/EnterpriseCore-API-0d1117?style=for-the-badge&logo=dotnet&logoColor=white" alt="EnterpriseCore API" />
</p>

<h1 align="center">EnterpriseCore API</h1>

<p align="center">
  <strong>A production-ready, enterprise-grade .NET 10 Web API for secure authentication, user management, and cloud-native backend services.</strong>
</p>

<p align="center">
  <a href="https://github.com/AyushRajSingh30/EnterpriseCore/actions"><img src="https://img.shields.io/github/actions/workflow/status/AyushRajSingh30/EnterpriseCore/main.yml?branch=main&style=flat-square&logo=githubactions&logoColor=white&label=CI%2FCD" alt="CI/CD Status" /></a>
  <a href="#"><img src="https://img.shields.io/badge/coverage-%E2%89%A560%25-green?style=flat-square&logo=codecov&logoColor=white" alt="Code Coverage" /></a>
  <a href="https://dotnet.microsoft.com/download/dotnet/10.0"><img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10" /></a>
  <a href="https://www.mongodb.com/"><img src="https://img.shields.io/badge/MongoDB-3.10-47A248?style=flat-square&logo=mongodb&logoColor=white" alt="MongoDB" /></a>
  <a href="https://azure.microsoft.com/"><img src="https://img.shields.io/badge/Azure-App%20Service-0078D4?style=flat-square&logo=microsoftazure&logoColor=white" alt="Azure" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-blue?style=flat-square" alt="License: MIT" /></a>
</p>

---

## Table of Contents

- [Overview](#overview)
- [Key Features](#-key-features)
- [Architecture](#-architecture)
- [Technology Stack](#-technology-stack)
- [Project Structure](#-project-structure)
- [Getting Started](#-getting-started)
  - [Prerequisites](#prerequisites)
  - [Installation](#installation)
  - [Configuration](#configuration)
  - [Running the Application](#running-the-application)
- [API Reference](#-api-reference)
  - [Authentication Endpoints](#authentication-endpoints-authcontroller)
  - [User Management Endpoints](#user-management-endpoints-usercontroller)
  - [Token Management Endpoints](#token-management-endpoints-referencetokencontroller)
  - [Azure Blob Storage Endpoints](#azure-blob-storage-endpoints-azurecontroller)
  - [Health Check Endpoint](#health-check-endpoint)
- [API Versioning](#-api-versioning)
- [Authentication & Authorization](#-authentication--authorization)
- [Logging & Diagnostics](#-logging--diagnostics)
- [Testing & Quality Assurance](#-testing--quality-assurance)
- [CI/CD Pipeline](#-cicd-pipeline)
- [Deployment](#-deployment)
- [Security Best Practices](#-security-best-practices)
- [Environment Variables](#-environment-variables)
- [Contributing](#-contributing)
- [License](#-license)
- [Contact](#-contact)

---

## Overview

**EnterpriseCore** is a robust, scalable, and secure .NET 10 Web API backend engineered for enterprise-scale applications. It provides a comprehensive suite of backend services out of the box — including advanced multi-factor authentication flows (Email/Password, Google OAuth, Microsoft OAuth), secure user invitation workflows, Azure Blob Storage integration, structured diagnostic logging, and health monitoring.

The codebase adheres to **Clean Architecture** principles, employing the **Repository Pattern**, rigorous **Dependency Injection**, and a well-defined separation of concerns between Controllers, Services, Repositories, and Domain Entities.

### Why EnterpriseCore?

| Capability | Description |
|:---|:---|
| **Production-Ready Auth** | Complete JWT + Refresh Token + 2FA OTP + Social Login pipeline |
| **Multi-Tenant Ready** | Repository pattern with MongoDB enables multi-tenant data isolation |
| **Cloud-Native** | Azure Blob Storage and Azure App Service deployment out of the box |
| **Observable** | Serilog dual-sink logging (File + MongoDB), structured with correlation IDs |
| **Versioned API** | Full `Asp.Versioning` with combined URI/Header/Query readers |
| **Quality Enforced** | ≥60% code coverage gate in CI, `dotnet format` check on every push |

---

## 🚀 Key Features

### Authentication & Authorization
- **JWT Access Tokens** — Stateless, short-lived tokens with configurable expiration (default: 15 min)
- **Refresh Token Rotation** — Secure HttpOnly cookie-based refresh tokens with automatic rotation
- **Two-Factor Authentication (2FA)** — Time-limited 6-digit OTP delivered via email, with attempt lockout (3 attempts max)
- **Social Authentication** — Integrated Google and Microsoft OAuth2 ID token validation
- **User Invitation System** — Token-based invitation links with configurable expiration, sent via email
- **Account Lockout** — Automatic account lockout after 5 consecutive failed login attempts
- **Password Reset** — OTP-verified password reset flow with encrypted credential storage

### User Management
- Full CRUD operations with role-based access (Admin, User)
- Email verification flow for new registrations
- User status lifecycle management (Pending → Active → Inactive)

### Cloud & Storage
- **Azure Blob Storage** — Upload and delete operations with dedicated service abstraction
- **Azure App Service** — Production deployment via GitHub Actions with OIDC authentication

### Observability & Diagnostics
- **Serilog** with dual sinks: rotating file logs and persistent MongoDB log storage
- Structured logging with **Correlation IDs**, HTTP method, endpoint path, and execution timing
- Enriched log context with machine name, thread ID, and process ID

### Health Monitoring
- `/health` endpoint with JSON-formatted dependency status
- Active health probes for **MongoDB** and **Azure Blob Storage**
- Per-dependency response time tracking

### Developer Experience
- **Swagger/OpenAPI** UI with versioned API group support
- **AutoMapper** profiles for clean DTO-to-Entity mapping
- Custom `[Authorize]` and `[AllowAnonymous]` attribute filters
- Global exception handling middleware that prevents stack trace leaks

---

## 🏗 Architecture

```
┌─────────────────────────────────────────────────────────────────────┐
│                        Client Applications                         │
│                   (SPA / Mobile / Third-Party)                     │
└─────────────────────────┬───────────────────────────────────────────┘
                          │  HTTPS
                          ▼
┌─────────────────────────────────────────────────────────────────────┐
│                     ASP.NET Core Pipeline                           │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────────────────┐  │
│  │ JWT Middleware│─▶│ CORS Policy  │─▶│ Exception Handler        │  │
│  └──────────────┘  └──────────────┘  └──────────────────────────┘  │
└─────────────────────────┬───────────────────────────────────────────┘
                          │
                          ▼
┌─────────────────────────────────────────────────────────────────────┐
│                      Controller Layer (API v1)                      │
│  ┌──────────────┐ ┌──────────────┐ ┌──────────┐ ┌──────────────┐  │
│  │ AuthController│ │UserController│ │ Azure    │ │ RefToken     │  │
│  │              │ │              │ │Controller│ │ Controller   │  │
│  └──────┬───────┘ └──────┬───────┘ └────┬─────┘ └──────┬───────┘  │
└─────────┼────────────────┼──────────────┼──────────────┼───────────┘
          │                │              │              │
          ▼                ▼              ▼              ▼
┌─────────────────────────────────────────────────────────────────────┐
│                       Service Layer                                 │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐ │
│  │AuthSvc   │ │UserSvc   │ │AzureSvc  │ │EmailSvc  │ │RefTokSvc │ │
│  └────┬─────┘ └────┬─────┘ └────┬─────┘ └────┬─────┘ └────┬─────┘ │
└───────┼────────────┼────────────┼────────────┼────────────┼────────┘
        │            │            │            │            │
        ▼            ▼            ▼            ▼            ▼
┌─────────────────────────────────────────────────────────────────────┐
│                     Repository Layer                                │
│  ┌──────────────┐ ┌────────────────┐ ┌──────────────┐              │
│  │UserRepository│ │RefreshTokenRepo│ │UserOtpRepo   │  ...         │
│  └──────┬───────┘ └───────┬────────┘ └──────┬───────┘              │
└─────────┼─────────────────┼─────────────────┼──────────────────────┘
          │                 │                 │
          ▼                 ▼                 ▼
┌─────────────────────┐  ┌────────────────────────┐
│     MongoDB          │  │  Azure Blob Storage    │
│  (Data + Logs)       │  │  (File Storage)        │
└─────────────────────┘  └────────────────────────┘
```

---

## 🛠️ Technology Stack

| Category | Technology | Version |
|:---|:---|:---|
| **Runtime** | [.NET](https://dotnet.microsoft.com/) | 10.0 |
| **Framework** | ASP.NET Core Web API | 10.0 |
| **Database** | [MongoDB](https://www.mongodb.com/) | Driver 3.10.0 |
| **Authentication** | JWT / OAuth2 (Google, Microsoft) | System.IdentityModel.Tokens.Jwt 8.19.2 |
| **API Versioning** | [Asp.Versioning.Mvc](https://github.com/dotnet/aspnet-api-versioning) | 8.1.0 |
| **Logging** | [Serilog](https://serilog.net/) (File + MongoDB sinks) | 4.3.1 |
| **Cloud Storage** | [Azure Blob Storage](https://azure.microsoft.com/en-us/products/storage/blobs/) | SDK 12.29.1 |
| **Object Mapping** | [AutoMapper](https://automapper.org/) | 16.2.0 |
| **API Documentation** | [Swashbuckle (Swagger)](https://github.com/domaindrivendev/Swashbuckle.AspNetCore) | 6.6.2 |
| **Testing** | [xUnit](https://xunit.net/) + [Moq](https://github.com/devlooped/moq) | xUnit 2.9.2 / Moq 4.20.72 |
| **Coverage** | [Coverlet](https://github.com/coverlet-coverage/coverlet) | 6.0.2 |
| **Serialization** | [Newtonsoft.Json](https://www.newtonsoft.com/json) | 13.0.4 |
| **Social Auth** | Google.Apis.Auth / MS OIDC | 1.75.0 / 8.19.2 |
| **CI/CD** | GitHub Actions → Azure App Service | — |

---

## 📁 Project Structure

```text
EnterpriseCore/
├── 📄 enterpriseCore.Api.sln              # Solution file
├── 📄 README.md                           # This file
├── 📄 AGENTS.md                           # AI agent rules
├── 📄 .gitignore                          # Git exclusions
├── 📁 .github/
│   └── workflows/
│       └── main.yml                       # CI/CD pipeline (GitHub Actions)
│
├── 📁 docs/
│   └── API_VERSIONING_GUIDELINES.md       # API versioning decision matrix
│
├── 📁 src/
│   └── enterpriseCore.Api/                # Main API project
│       ├── Program.cs                     # Application bootstrap & DI pipeline
│       ├── appsettings.json               # Base configuration
│       ├── appsettings.Development.json   # Development overrides
│       ├── enterpriseCore.Api.csproj       # Project dependencies
│       │
│       ├── 📁 Authorization/              # Auth infrastructure
│       │   ├── Attributes/                # Custom [Authorize], [AllowAnonymous]
│       │   ├── Jwt/                       # JwtUtils, IJwtUtils
│       │   └── SocialAuth/               # Google & Microsoft token validators
│       │
│       ├── 📁 Common/                     # AppMessage constants, shared utilities
│       ├── 📁 Constants/                  # Application-wide constant keys
│       │
│       ├── 📁 Controllers/               # API endpoints
│       │   ├── BaseController.cs          # Shared logging context initializer
│       │   ├── AuthController.cs          # Authentication flows
│       │   ├── UserController.cs          # User CRUD & invitations
│       │   ├── AzureController.cs         # Blob storage operations
│       │   └── ReferenceTokenController.cs # Token refresh rotation
│       │
│       ├── 📁 Encryption/                # AES/SHA hashing (IEncryption)
│       ├── 📁 Exceptions/                # AppException with HTTP status codes
│       ├── 📁 Healthchecks/              # MongoDbHealth, AzureBlobHealth
│       ├── 📁 Logging/                   # Serilog provider, helpers, log messages
│       ├── 📁 Mapper/                    # AutoMapper MappingProfile
│       ├── 📁 Middlewares/               # JWT middleware, pipeline middlewares
│       │
│       ├── 📁 Model/
│       │   ├── Common/                   # LoggingProperties, shared models
│       │   ├── Entity/                   # MongoDB entities (Users, RefreshToken, UserOtp, UserInvited)
│       │   ├── Enum/                     # UserRole, UserStatus, AuthProvider
│       │   ├── RequestDto/               # Inbound DTOs (Login, Register, Invite, etc.)
│       │   ├── ResponseDto/              # Outbound DTOs (LoginResponse, ResponseDto)
│       │   └── ServerUsedDto/            # Internal server-side DTOs
│       │
│       ├── 📁 Repository/               # MongoDB data access
│       │   ├── Interfaces/              # IUserRepository, IRefreshTokenRepository, etc.
│       │   ├── BaseRepository.cs         # Generic CRUD base
│       │   ├── UserRepository.cs
│       │   ├── RefreshTokenRepository.cs
│       │   ├── UserOtpRepository.cs
│       │   └── UserInvitedRepository.cs
│       │
│       ├── 📁 Services/                 # Business logic
│       │   ├── Interfaces/              # Service contracts
│       │   ├── AuthService.cs            # Authentication & 2FA logic
│       │   ├── UserService.cs            # User management & invitations
│       │   ├── AzureService.cs           # Blob storage operations
│       │   ├── EmailService.cs           # SMTP email dispatch
│       │   └── ReferenceTokenService.cs  # Refresh token rotation
│       │
│       └── 📁 Startup/                  # Modular DI configuration
│           ├── MvcSetup.cs               # Controllers, API versioning, CORS, AutoMapper
│           ├── MongoDbSetup.cs           # MongoDB client registration
│           ├── AzureBlobSetup.cs         # Azure Blob client registration
│           ├── HealthCheckSetup.cs       # Health check registrations
│           ├── LoggerSetup.cs            # Serilog configuration
│           ├── ServiceInjectionSetup.cs  # Service DI bindings
│           ├── RepositoryInjectionSetup.cs # Repository DI bindings
│           ├── ConfigureSwaggerOptions.cs  # Versioned Swagger doc config
│           ├── SwaggerExtension.cs        # Swagger middleware pipeline
│           └── SwaggerDefaultValues.cs    # Swagger operation filter
│
└── 📁 test/
    ├── coverage_check.ps1                 # PowerShell coverage gate script (≥60%)
    └── enterpriseCore.tests/              # Test project
        ├── enterpriseCore.tests.csproj
        ├── Controller/                    # Controller unit tests
        │   ├── AuthControllerTests.cs
        │   ├── UserControllerTests.cs
        │   ├── AzureControllerTests.cs
        │   └── ReferenceTokenControllerTests.cs
        ├── Services/                      # Service unit tests
        │   ├── AuthServiceTests.cs
        │   ├── UserServiceTests.cs
        │   ├── AzureServiceTests.cs
        │   ├── EmailServiceTests.cs
        │   ├── JwtUtilsTests.cs
        │   └── ReferenceTokenServiceTests.cs
        ├── Exceptions/                    # Exception handling tests
        ├── Healthchecks/                  # Health check tests
        ├── Logging/                       # Logging infrastructure tests
        └── Repository/                    # Repository tests
```

---

## 🚀 Getting Started

### Prerequisites

| Requirement | Minimum Version | Notes |
|:---|:---|:---|
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | 10.0 | Required to build and run |
| [MongoDB](https://www.mongodb.com/try/download/community) | 5.0+ | Local instance or [MongoDB Atlas](https://www.mongodb.com/atlas) cluster |
| [Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite) | Latest | Local Azure Blob Storage emulator (or active Azure Storage Account) |
| SMTP Server | — | [Mailtrap](https://mailtrap.io/) / [SendGrid](https://sendgrid.com/) for email delivery |
| [Git](https://git-scm.com/) | 2.x+ | Version control |

### Installation

```bash
# 1. Clone the repository
git clone https://github.com/AyushRajSingh30/EnterpriseCore.git
cd EnterpriseCore

# 2. Restore NuGet dependencies
dotnet restore

# 3. Build the solution
dotnet build --configuration Release
```

### Configuration

The application uses a layered configuration system. Update `appsettings.Development.json` for local development:

```jsonc
{
  "ApplicationName": "EnterpriseCore",
  "Environment": "Development",
  "Version": "1.0.0",

  // JWT Token Configuration
  "JWT": {
    "ValidAudience": "http://localhost:3000",
    "ValidIssuer": "https://localhost:44330",
    "AccessTokenTTL": 15,              // Access token lifetime in minutes
    "RefreshTokenTTL": 30,             // Refresh token lifetime in days
    "InviteTokenTTL": 1440,            // Invite token lifetime in minutes (24h)
    "Secret": "<YOUR_JWT_SECRET_MIN_64_CHARS>",
    "InviteSecret": "<YOUR_INVITE_SECRET_MIN_64_CHARS>"
  },

  // AES Encryption Key for Password Hashing
  "Hashing": {
    "Key": "<YOUR_32_CHAR_ENCRYPTION_KEY>"
  },

  // MongoDB Connection
  "MongoDb": {
    "DbConnectionUri": "mongodb://localhost:27017",
    "DatabaseName": "EnterpriseCoreDB"
  },

  // Serilog Logging Configuration
  "Serilog": {
    "Using": ["Serilog.Sinks.MongoDB"],
    "MinimumLevel": {
      "Default": "Debug",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.AspNetCore": "Warning",
        "System": "Warning"
      }
    },
    "Enrich": ["FromLogContext", "WithMachineName", "WithThreadId", "WithProcessId"],
    "WriteTo": [
      {
        "Name": "MongoDbBson",
        "Args": {
          "databaseUrl": "mongodb://localhost:27017/EnterpriseCoreDB",
          "collectionName": "application-logs"
        }
      }
    ]
  },

  // Azure Blob Storage
  "AzureStorage": {
    "ConnectionString": "UseDevelopmentStorage=true",
    "ContainerName": "enterprise-core-container",
    "BlobServiceUrl": "https://<your-account>.blob.core.windows.net/"
  },

  // Social Authentication (OAuth2)
  "Google": {
    "ClientId": "<YOUR_GOOGLE_OAUTH_CLIENT_ID>"
  },
  "Microsoft": {
    "ClientId": "<YOUR_MICROSOFT_OAUTH_CLIENT_ID>"
  },

  // Frontend Integration
  "Frontend": {
    "AcceptInviteUrl": "https://yourfrontend.com/accept-invite?token={0}"
  }
}
```

> [!IMPORTANT]
> **Never commit secrets to source control.** Use [.NET Secret Manager](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets) for local development or Azure Key Vault / GitHub Secrets for production environments.

### Running the Application

```bash
# Run with default profile
dotnet run --project src/enterpriseCore.Api/enterpriseCore.Api.csproj

# Run with hot reload (development)
dotnet watch run --project src/enterpriseCore.Api/enterpriseCore.Api.csproj
```

Once the application is running:

| Resource | URL |
|:---|:---|
| **Swagger UI (HTTP)** | `http://localhost:5220/swagger` |
| **Swagger UI (HTTPS)** | `https://localhost:7202/swagger` |
| **Health Check** | `https://localhost:7202/health` |

---

## 📡 API Reference

All versioned endpoints follow the pattern: `api/v{version}/{controller}/{action}`

**Default API Version:** `1.0`

### Authentication Endpoints (`AuthController`)

| Method | Endpoint | Auth | Description |
|:---|:---|:---|:---|
| `POST` | `/api/v1/auth/login` | 🔓 Public | Authenticate with email/password. Returns JWT or triggers 2FA OTP |
| `POST` | `/api/v1/auth/register` | 🔓 Public | Register a new user account with OTP email verification |
| `POST` | `/api/v1/auth/verify-email` | 🔓 Public | Verify email address with 6-digit OTP code |
| `POST` | `/api/v1/auth/verify-otp` | 🔓 Public | Complete 2FA login by verifying OTP code |
| `POST` | `/api/v1/auth/resend-otp` | 🔓 Public | Resend a 2FA or email verification OTP |
| `POST` | `/api/v1/auth/reset-password` | 🔓 Public | Reset password using OTP verification |
| `POST` | `/api/v1/auth/google/login` | 🔓 Public | Authenticate via Google OAuth2 ID token |
| `POST` | `/api/v1/auth/microsoft/login` | 🔓 Public | Authenticate via Microsoft OAuth2 ID token |
| `POST` | `/api/v1/auth/logout` | 🔒 JWT | Revoke refresh token and clear session cookie |

#### Example: Login Request

```bash
curl -X POST https://localhost:7202/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "user@example.com",
    "password": "SecurePassword123!"
  }'
```

#### Example: Login Response (Direct)

```json
{
  "message": "Login successful.",
  "isError": false,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "validTo": "2026-07-20T21:30:00Z",
    "isTwoFactorRequired": false
  }
}
```

#### Example: Login Response (2FA Required)

```json
{
  "message": "OTP sent successfully.",
  "isError": false,
  "data": {
    "token": null,
    "validTo": null,
    "isTwoFactorRequired": true
  }
}
```

---

### User Management Endpoints (`UserController`)

| Method | Endpoint | Auth | Description |
|:---|:---|:---|:---|
| `GET` | `/api/v1/user/{id}` | 🔒 JWT | Retrieve user profile by ID |
| `PUT` | `/api/v1/user/{id}` | 🔒 JWT | Update an existing user's profile |
| `DELETE` | `/api/v1/user/{id}` | 🔒 JWT | Delete a user account |
| `POST` | `/api/v1/user/invite` | 🔒 JWT | Send an invitation email to a new user |
| `POST` | `/api/v1/user/accept-invite` | 🔓 Public | Accept an invitation using a valid token |

---

### Token Management Endpoints (`ReferenceTokenController`)

| Method | Endpoint | Auth | Description |
|:---|:---|:---|:---|
| `POST` | `/api/v1/referencetoken/refresh` | 🍪 Cookie | Rotate refresh token and issue new access JWT |

> The refresh token is read from the `refreshToken` HttpOnly cookie. A new rotated token is set in the response.

---

### Azure Blob Storage Endpoints (`AzureController`)

| Method | Endpoint | Auth | Description |
|:---|:---|:---|:---|
| `POST` | `/api/v1/azure/upload/blob` | 🔒 JWT | Upload a file to Azure Blob Storage (multipart/form-data) |
| `DELETE` | `/api/v1/azure/delete/{blobName}` | 🔒 JWT | Delete a blob by name |

---

### Health Check Endpoint

| Method | Endpoint | Auth | Description |
|:---|:---|:---|:---|
| `GET` | `/health` | 🔓 Public | Returns JSON health status of all dependencies |

#### Example: Health Check Response

```json
{
  "status": "Healthy",
  "checks": [
    {
      "name": "MongoDb",
      "status": "Healthy",
      "duration": "0.042ms"
    },
    {
      "name": "AzureBlobStorage",
      "status": "Healthy",
      "duration": "0.118ms"
    }
  ],
  "totalDuration": 0.162
}
```

---

## 🔀 API Versioning

EnterpriseCore implements a **Combined Multi-Reader Strategy** supporting three versioning methods simultaneously:

| Strategy | Usage | Example |
|:---|:---|:---|
| **URI Path Segment** | Primary (recommended) | `GET /api/v1/user/123` |
| **Custom Header** | SPA & Mobile Clients | `x-api-version: 1.0` |
| **Query Parameter** | Ad-hoc Testing | `GET /api/user/123?api-version=1.0` |

### Configuration (MvcSetup.cs)

```csharp
services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = ApiVersionReader.Combine(
        new UrlSegmentApiVersionReader(),
        new HeaderApiVersionReader("x-api-version"),
        new QueryStringApiVersionReader("api-version")
    );
});
```

### Versioning Rules

| Change Type | Impact | Action Required |
|:---|:---|:---|
| Removing an endpoint or DTO field | **Breaking** | New major version (`v1` → `v2`) |
| Renaming an existing field | **Breaking** | New major version |
| Adding a required parameter | **Breaking** | New major version |
| Changing a property data type | **Breaking** | New major version |
| Adding an optional response field | Non-Breaking | Can add to current version |
| Adding a new endpoint | Non-Breaking | Can add to current version |

> 📖 For the complete versioning guidelines and decision matrix, see [API_VERSIONING_GUIDELINES.md](docs/API_VERSIONING_GUIDELINES.md).

---

## 🔐 Authentication & Authorization

### Authentication Flow

```
┌──────────┐     Login        ┌──────────────┐     Validate      ┌──────────┐
│  Client  │────────────────▶ │ AuthController│──────────────────▶│AuthService│
│          │                  │              │                    │          │
│          │◀─── JWT Token ───│              │◀── Generate JWT ──│          │
│          │    + Cookie       │              │   + Refresh Token │          │
└──────────┘                  └──────────────┘                   └──────────┘

     │                              │
     │  2FA Enabled?                │
     │  ┌───────────────────────────┘
     │  │
     ▼  ▼
┌──────────┐   Verify OTP    ┌──────────────┐
│  Client  │────────────────▶│ AuthController│──▶ Issue Tokens
│ (OTP)    │◀── JWT Token ───│ /verify-otp  │
└──────────┘                 └──────────────┘
```

### Token Architecture

| Token | Storage | Lifetime | Purpose |
|:---|:---|:---|:---|
| **Access Token (JWT)** | Client memory / `Authorization` header | 15 minutes (configurable) | API request authentication |
| **Refresh Token** | `refreshToken` HttpOnly Secure cookie | 30 days (configurable) | Silent access token renewal |
| **Invite Token** | Email link | 24 hours (configurable) | User invitation acceptance |
| **OTP Code** | MongoDB (`UserOtp` collection) | 5 minutes | 2FA verification & email verification |

### Cookie Security

```csharp
var cookieOptions = new CookieOptions
{
    HttpOnly = true,       // Prevents JavaScript access (XSS protection)
    Secure = true,         // HTTPS only
    SameSite = SameSiteMode.Strict,  // CSRF protection
    Expires = DateTime.UtcNow.AddDays(ttlDays)
};
```

### Custom Authorization Attributes

The project uses custom authorization filters instead of the built-in ASP.NET Core auth:

- **`[Authorize]`** — Validates JWT token via `JwtMiddleware`, extracts user from `HttpContext.Items`
- **`[AllowAnonymous]`** — Bypasses JWT middleware validation for public endpoints

---

## 📊 Logging & Diagnostics

### Serilog Configuration

Every API request is traced end-to-end using structured logging:

```
[Request Received] → [Method Execution Start] → [Business Logic] → [Method Execution End] → [Response Sent]
```

### Log Enrichment Properties

| Property | Source | Purpose |
|:---|:---|:---|
| `CorrelationId` | `Guid.NewGuid()` per request | Cross-system request tracing |
| `HttpMethod` | `HttpContext.Request.Method` | Request method (GET, POST, etc.) |
| `EndPoint` | `HttpContext.Request.Path` | Target API endpoint |
| `MachineName` | Serilog enricher | Infrastructure identification |
| `ThreadId` / `ProcessId` | Serilog enricher | Debugging concurrency issues |

### Log Sinks

| Sink | Configuration | Purpose |
|:---|:---|:---|
| **File** | `logs/log-.txt` (rotating) | Local development debugging |
| **MongoDB** | `application-logs` collection | Production log aggregation and querying |

---

## 🧪 Testing & Quality Assurance

### Test Framework

| Component | Technology |
|:---|:---|
| Test Runner | xUnit 2.9.2 |
| Mocking | Moq 4.20.72 |
| Coverage | Coverlet 6.0.2 |
| SDK | Microsoft.NET.Test.Sdk 17.12.0 |

### Test Coverage Matrix

| Layer | Test Files | Components Tested |
|:---|:---|:---|
| **Controllers** | `AuthControllerTests`, `UserControllerTests`, `AzureControllerTests`, `ReferenceTokenControllerTests` | HTTP status codes, request validation, response formatting |
| **Services** | `AuthServiceTests`, `UserServiceTests`, `AzureServiceTests`, `EmailServiceTests`, `JwtUtilsTests`, `ReferenceTokenServiceTests` | Business logic, error handling, edge cases |
| **Infrastructure** | `Exceptions/`, `Healthchecks/`, `Logging/`, `Repository/` | Exception mapping, health probes, log formatting |

### Running Tests

```bash
# Run the complete test suite
dotnet test

# Run with verbose output
dotnet test --verbosity normal

# Run with code coverage (Cobertura XML)
dotnet test --collect:"XPlat Code Coverage"

# Run the coverage gate script (requires ≥60%)
pwsh -ExecutionPolicy Bypass -File test/coverage_check.ps1
```

### Coverage Enforcement

The project enforces a **minimum 60% line coverage** threshold via the `coverage_check.ps1` script. The script:

1. Parses the Cobertura XML coverage report
2. Calculates overall line rate for the `enterpriseCore.Api` package
3. Reports per-class coverage breakdown
4. **Fails the CI pipeline** if coverage drops below 60%

---

## ⚙️ CI/CD Pipeline

The project uses **GitHub Actions** with a multi-stage pipeline defined in `.github/workflows/main.yml`:

```
  Push (Any Branch)        PR to main/develop         Push to main
        │                        │                         │
        ▼                        ▼                         ▼
┌──────────────┐        ┌──────────────┐          ┌──────────────┐
│ Format Check │───────▶│ Test +       │          │ Build        │
│ (dotnet      │        │ Coverage     │          │ (Release)    │
│  format)     │        │ (≥60% gate)  │          │              │
└──────────────┘        └──────────────┘          └──────┬───────┘
                                                         │
                                                         ▼
                                                  ┌──────────────┐
                                                  │ Deploy to    │
                                                  │ Azure App    │
                                                  │ Service      │
                                                  │ (Production) │
                                                  └──────────────┘
```

### Pipeline Stages

| Stage | Trigger | Description |
|:---|:---|:---|
| **Format Check** | Every push | Runs `dotnet format --verify-no-changes` to enforce code style |
| **Test + Coverage** | PRs to `main`/`develop` | Runs full test suite with Coverlet, enforces ≥60% coverage |
| **Build** | Push to `main`/`develop` | Builds Release configuration, publishes deployment artifact |
| **Deploy** | Push to `main` only | Deploys to Azure App Service (`b2bagent`) via OIDC federation |

### Azure Deployment Authentication

The pipeline uses **OIDC (OpenID Connect)** federated credentials — no long-lived secrets stored:

```yaml
- name: Login to Azure
  uses: azure/login@v2
  with:
    client-id: ${{ secrets.AZURE_CLIENT_ID }}
    tenant-id: ${{ secrets.AZURE_TENANT_ID }}
    subscription-id: ${{ secrets.AZURE_SUBSCRIPTION_ID }}
```

---

## 🚀 Deployment

### Azure App Service (Production)

The application is automatically deployed to **Azure App Service** on every push to `main`:

| Setting | Value |
|:---|:---|
| **App Name** | `b2bagent` |
| **Slot** | `Production` |
| **Platform** | Windows |
| **Auth** | Azure OIDC (Federated Credentials) |

### Manual Deployment

```bash
# Build release artifacts
dotnet publish src/enterpriseCore.Api/enterpriseCore.Api.csproj -c Release -o ./publish

# Deploy to Azure (requires Azure CLI login)
az webapp deployment source config-zip \
  --resource-group <resource-group> \
  --name b2bagent \
  --src ./publish.zip
```

---

## 🔒 Security Best Practices

| Practice | Implementation |
|:---|:---|
| **Password Encryption** | AES-based encryption via `IEncryption` — passwords never stored in plaintext |
| **Stateless Authentication** | JWT access tokens prevent session hijacking and CSRF |
| **Refresh Token Rotation** | Each token refresh invalidates the previous token, preventing replay attacks |
| **HttpOnly Secure Cookies** | Refresh tokens stored in `HttpOnly`, `Secure`, `SameSite=Strict` cookies |
| **Account Lockout** | Automatic lockout after 5 failed login attempts |
| **OTP Attempt Limiting** | OTP verification fails and is revoked after 3 incorrect attempts |
| **IP Origin Validation** | 2FA OTP verification checks client IP matches the original login origin |
| **Global Exception Handling** | `AppException` middleware prevents stack traces and internal details from leaking |
| **CORS Configuration** | Configurable allowed origins (restrict in production via `MvcSetup.cs`) |
| **Secret Management** | Secrets externalized via `appsettings`, environment variables, or Secret Manager |
| **Dependency Injection** | Scoped and Transient services ensure safe parallel execution and testability |

---

## 🌐 Environment Variables

The following secrets must be configured in production (via Azure App Settings, GitHub Secrets, or environment variables):

| Variable | Description |
|:---|:---|
| `JWT__Secret` | JWT signing key (min 64 characters) |
| `JWT__InviteSecret` | Invite token signing key (min 64 characters) |
| `Hashing__Key` | 32-character AES encryption key |
| `MongoDb__DbConnectionUri` | MongoDB connection string |
| `MongoDb__DatabaseName` | MongoDB database name |
| `AzureStorage__ConnectionString` | Azure Blob Storage connection string |
| `AzureStorage__ContainerName` | Blob container name |
| `Google__ClientId` | Google OAuth2 Client ID |
| `Microsoft__ClientId` | Microsoft OAuth2 Client ID |
| `Frontend__AcceptInviteUrl` | Frontend URL for invitation acceptance |
| `AZURE_CLIENT_ID` | Azure OIDC Client ID (CI/CD) |
| `AZURE_TENANT_ID` | Azure OIDC Tenant ID (CI/CD) |
| `AZURE_SUBSCRIPTION_ID` | Azure Subscription ID (CI/CD) |

---

## 🤝 Contributing

We welcome contributions! Please follow these guidelines:

### Development Workflow

1. **Fork** the repository
2. **Create** a feature branch from `develop`:
   ```bash
   git checkout -b feature/your-feature-name develop
   ```
3. **Write** your code following existing patterns and conventions
4. **Format** your code:
   ```bash
   dotnet format
   ```
5. **Test** your changes:
   ```bash
   dotnet test --collect:"XPlat Code Coverage"
   pwsh -ExecutionPolicy Bypass -File test/coverage_check.ps1
   ```
6. **Commit** with clear, descriptive messages
7. **Push** to your fork and open a **Pull Request** to `develop`

### Code Standards

- Follow existing architectural patterns (Controller → Service → Repository)
- All new controllers **must** have `[ApiVersion("X.Y")]` and versioned route attributes
- All new endpoints **must** have corresponding unit tests
- Code coverage must remain **≥60%** on the `enterpriseCore.Api` package
- Run `dotnet format` before committing — the CI pipeline will reject unformatted code
- Use Serilog structured logging with `LoggingProperties` correlation context

### API Versioning Compliance

- **Breaking changes** require a new major API version (`v1` → `v2`)
- **Non-breaking changes** (optional fields, new endpoints) may be added in-place
- Refer to [API_VERSIONING_GUIDELINES.md](docs/API_VERSIONING_GUIDELINES.md) for the complete decision matrix

---

## 📄 License

This project is licensed under the **MIT License**. See the [LICENSE](LICENSE) file for details.

---

## 📬 Contact

**Ayush Raj Singh** — [@AyushRajSingh30](https://github.com/AyushRajSingh30)

**Project Repository:** [https://github.com/AyushRajSingh30/EnterpriseCore](https://github.com/AyushRajSingh30/EnterpriseCore)

---

<p align="center">
  <strong>Built with ❤️ by the EnterpriseCore Team</strong>
</p>

<p align="center">
  <sub>If you find this project useful, consider giving it a ⭐ on GitHub!</sub>
</p>
