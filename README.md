<p align="center">
  <img src="https://img.shields.io/badge/taskmanager-API-0d1117?style=for-the-badge&logo=dotnet&logoColor=white" alt="taskmanager API" />
</p>

<h1 align="center">taskmanager API</h1>

<p align="center">
  <strong>A production-ready, enterprise-grade .NET 10 Web API for secure authentication, user management, and cloud-native backend services.</strong>
</p>

<p align="center">
  <a href="https://github.com/AyushRajSingh30/taskmanager/actions"><img src="https://img.shields.io/github/actions/workflow/status/AyushRajSingh30/taskmanager/main.yml?branch=main&style=flat-square&logo=githubactions&logoColor=white&label=CI%2FCD" alt="CI/CD Status" /></a>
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

**taskmanager** is a robust, scalable, and secure .NET 10 Web API backend engineered for enterprise-scale applications. It provides a comprehensive suite of backend services out of the box â€” including advanced multi-factor authentication flows (Email/Password, Google OAuth, Microsoft OAuth), secure user invitation workflows, Azure Blob Storage integration, structured diagnostic logging, and health monitoring.

The codebase adheres to **Clean Architecture** principles, employing the **Repository Pattern**, rigorous **Dependency Injection**, and a well-defined separation of concerns between Controllers, Services, Repositories, and Domain Entities.

### Why taskmanager?

| Capability                | Description                                                                 |
| :------------------------ | :-------------------------------------------------------------------------- |
| **Production-Ready Auth** | Complete JWT + Refresh Token + 2FA OTP + Social Login pipeline              |
| **Multi-Tenant Ready**    | Repository pattern with MongoDB enables multi-tenant data isolation         |
| **Cloud-Native**          | Azure Blob Storage and Azure App Service deployment out of the box          |
| **Observable**            | Serilog dual-sink logging (File + MongoDB), structured with correlation IDs |
| **Versioned API**         | Full `Asp.Versioning` with combined URI/Header/Query readers                |
| **Quality Enforced**      | â‰¥60% code coverage gate in CI, `dotnet format` check on every push          |

---

## ðŸš€ Key Features

### Authentication & Authorization

- **JWT Access Tokens** â€” Stateless, short-lived tokens with configurable expiration (default: 15 min)
- **Refresh Token Rotation** â€” Secure HttpOnly cookie-based refresh tokens with automatic rotation
- **Two-Factor Authentication (2FA)** â€” Time-limited 6-digit OTP delivered via email, with attempt lockout (3 attempts max)
- **Social Authentication** â€” Integrated Google and Microsoft OAuth2 ID token validation
- **User Invitation System** â€” Token-based invitation links with configurable expiration, sent via email
- **Account Lockout** â€” Automatic account lockout after 5 consecutive failed login attempts
- **Password Reset** â€” OTP-verified password reset flow with encrypted credential storage

### User Management

- Full CRUD operations with role-based access (Admin, User)
- Email verification flow for new registrations
- User status lifecycle management (Pending â†’ Active â†’ Inactive)

### Cloud & Storage

- **Azure Blob Storage** â€” Upload and delete operations with dedicated service abstraction
- **Azure App Service** â€” Production deployment via GitHub Actions with OIDC authentication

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

## ðŸ— Architecture

```
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚                        Client Applications                         â”‚
â”‚                   (SPA / Mobile / Third-Party)                     â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
                          â”‚  HTTPS
                          â–¼
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚                     ASP.NET Core Pipeline                           â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”‚
â”‚  â”‚ JWT Middlewareâ”‚â”€â–¶â”‚ CORS Policy  â”‚â”€â–¶â”‚ Exception Handler        â”‚  â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
                          â”‚
                          â–¼
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚                      Controller Layer (API v1)                      â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”‚
â”‚  â”‚ AuthControllerâ”‚ â”‚UserControllerâ”‚ â”‚ Azure    â”‚ â”‚ RefToken     â”‚  â”‚
â”‚  â”‚              â”‚ â”‚              â”‚ â”‚Controllerâ”‚ â”‚ Controller   â”‚  â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”€â”€â”˜ â””â”€â”€â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”€â”€â”˜ â””â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”˜ â””â”€â”€â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”€â”€â”˜  â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
          â”‚                â”‚              â”‚              â”‚
          â–¼                â–¼              â–¼              â–¼
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚                       Service Layer                                 â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”‚
â”‚  â”‚AuthSvc   â”‚ â”‚UserSvc   â”‚ â”‚AzureSvc  â”‚ â”‚EmailSvc  â”‚ â”‚RefTokSvc â”‚ â”‚
â”‚  â””â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”˜ â””â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”˜ â””â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”˜ â””â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”˜ â””â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”˜ â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”˜
        â”‚            â”‚            â”‚            â”‚            â”‚
        â–¼            â–¼            â–¼            â–¼            â–¼
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚                     Repository Layer                                â”‚
â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â” â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”              â”‚
â”‚  â”‚UserRepositoryâ”‚ â”‚RefreshTokenRepoâ”‚ â”‚UserOtpRepo   â”‚  ...         â”‚
â”‚  â””â”€â”€â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”€â”€â”˜ â””â”€â”€â”€â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”€â”€â”€â”˜ â””â”€â”€â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”€â”€â”˜              â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
          â”‚                 â”‚                 â”‚
          â–¼                 â–¼                 â–¼
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚     MongoDB          â”‚  â”‚  Azure Blob Storage    â”‚
â”‚  (Data + Logs)       â”‚  â”‚  (File Storage)        â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
```

---

## ðŸ› ï¸ Technology Stack

| Category              | Technology                                                                         | Version                                |
| :-------------------- | :--------------------------------------------------------------------------------- | :------------------------------------- |
| **Runtime**           | [.NET](https://dotnet.microsoft.com/)                                              | 10.0                                   |
| **Framework**         | ASP.NET Core Web API                                                               | 10.0                                   |
| **Database**          | [MongoDB](https://www.mongodb.com/)                                                | Driver 3.10.0                          |
| **Authentication**    | JWT / OAuth2 (Google, Microsoft)                                                   | System.IdentityModel.Tokens.Jwt 8.19.2 |
| **API Versioning**    | [Asp.Versioning.Mvc](https://github.com/dotnet/aspnet-api-versioning)              | 8.1.0                                  |
| **Logging**           | [Serilog](https://serilog.net/) (File + MongoDB sinks)                             | 4.3.1                                  |
| **Cloud Storage**     | [Azure Blob Storage](https://azure.microsoft.com/en-us/products/storage/blobs/)    | SDK 12.29.1                            |
| **Object Mapping**    | [AutoMapper](https://automapper.org/)                                              | 16.2.0                                 |
| **API Documentation** | [Swashbuckle (Swagger)](https://github.com/domaindrivendev/Swashbuckle.AspNetCore) | 6.6.2                                  |
| **Testing**           | [xUnit](https://xunit.net/) + [Moq](https://github.com/devlooped/moq)              | xUnit 2.9.2 / Moq 4.20.72              |
| **Coverage**          | [Coverlet](https://github.com/coverlet-coverage/coverlet)                          | 6.0.2                                  |
| **Serialization**     | [Newtonsoft.Json](https://www.newtonsoft.com/json)                                 | 13.0.4                                 |
| **Social Auth**       | Google.Apis.Auth / MS OIDC                                                         | 1.75.0 / 8.19.2                        |
| **CI/CD**             | GitHub Actions â†’ Azure App Service                                                 | â€”                                      |

---

## ðŸ“ Project Structure

```text
taskmanager/
â”œâ”€â”€ ðŸ“„ taskmanager.Api.sln              # Solution file
â”œâ”€â”€ ðŸ“„ README.md                           # This file
â”œâ”€â”€ ðŸ“„ AGENTS.md                           # AI agent rules
â”œâ”€â”€ ðŸ“„ .gitignore                          # Git exclusions
â”œâ”€â”€ ðŸ“ .github/
â”‚   â””â”€â”€ workflows/
â”‚       â””â”€â”€ main.yml                       # CI/CD pipeline (GitHub Actions)
â”‚
â”œâ”€â”€ ðŸ“ docs/
â”‚   â””â”€â”€ API_VERSIONING_GUIDELINES.md       # API versioning decision matrix
â”‚
â”œâ”€â”€ ðŸ“ src/
â”‚   â””â”€â”€ taskmanager.Api/                # Main API project
â”‚       â”œâ”€â”€ Program.cs                     # Application bootstrap & DI pipeline
â”‚       â”œâ”€â”€ appsettings.json               # Base configuration
â”‚       â”œâ”€â”€ appsettings.Development.json   # Development overrides
â”‚       â”œâ”€â”€ taskmanager.Api.csproj       # Project dependencies
â”‚       â”‚
â”‚       â”œâ”€â”€ ðŸ“ Authorization/              # Auth infrastructure
â”‚       â”‚   â”œâ”€â”€ Attributes/                # Custom [Authorize], [AllowAnonymous]
â”‚       â”‚   â”œâ”€â”€ Jwt/                       # JwtUtils, IJwtUtils
â”‚       â”‚   â””â”€â”€ SocialAuth/               # Google & Microsoft token validators
â”‚       â”‚
â”‚       â”œâ”€â”€ ðŸ“ Common/                     # AppMessage constants, shared utilities
â”‚       â”œâ”€â”€ ðŸ“ Constants/                  # Application-wide constant keys
â”‚       â”‚
â”‚       â”œâ”€â”€ ðŸ“ Controllers/               # API endpoints
â”‚       â”‚   â”œâ”€â”€ BaseController.cs          # Shared logging context initializer
â”‚       â”‚   â”œâ”€â”€ AuthController.cs          # Authentication flows
â”‚       â”‚   â”œâ”€â”€ UserController.cs          # User CRUD & invitations
â”‚       â”‚   â”œâ”€â”€ AzureController.cs         # Blob storage operations
â”‚       â”‚   â””â”€â”€ ReferenceTokenController.cs # Token refresh rotation
â”‚       â”‚
â”‚       â”œâ”€â”€ ðŸ“ Encryption/                # AES/SHA hashing (IEncryption)
â”‚       â”œâ”€â”€ ðŸ“ Exceptions/                # AppException with HTTP status codes
â”‚       â”œâ”€â”€ ðŸ“ Healthchecks/              # MongoDbHealth, AzureBlobHealth
â”‚       â”œâ”€â”€ ðŸ“ Logging/                   # Serilog provider, helpers, log messages
â”‚       â”œâ”€â”€ ðŸ“ Mapper/                    # AutoMapper MappingProfile
â”‚       â”œâ”€â”€ ðŸ“ Middlewares/               # JWT middleware, pipeline middlewares
â”‚       â”‚
â”‚       â”œâ”€â”€ ðŸ“ Model/
â”‚       â”‚   â”œâ”€â”€ Common/                   # LoggingProperties, shared models
â”‚       â”‚   â”œâ”€â”€ Entity/                   # MongoDB entities (Users, RefreshToken, UserOtp, UserInvited)
â”‚       â”‚   â”œâ”€â”€ Enum/                     # UserRole, UserStatus, AuthProvider
â”‚       â”‚   â”œâ”€â”€ RequestDto/               # Inbound DTOs (Login, Register, Invite, etc.)
â”‚       â”‚   â”œâ”€â”€ ResponseDto/              # Outbound DTOs (LoginResponse, ResponseDto)
â”‚       â”‚   â””â”€â”€ ServerUsedDto/            # Internal server-side DTOs
â”‚       â”‚
â”‚       â”œâ”€â”€ ðŸ“ Repository/               # MongoDB data access
â”‚       â”‚   â”œâ”€â”€ Interfaces/              # IUserRepository, IRefreshTokenRepository, etc.
â”‚       â”‚   â”œâ”€â”€ BaseRepository.cs         # Generic CRUD base
â”‚       â”‚   â”œâ”€â”€ UserRepository.cs
â”‚       â”‚   â”œâ”€â”€ RefreshTokenRepository.cs
â”‚       â”‚   â”œâ”€â”€ UserOtpRepository.cs
â”‚       â”‚   â””â”€â”€ UserInvitedRepository.cs
â”‚       â”‚
â”‚       â”œâ”€â”€ ðŸ“ Services/                 # Business logic
â”‚       â”‚   â”œâ”€â”€ Interfaces/              # Service contracts
â”‚       â”‚   â”œâ”€â”€ AuthService.cs            # Authentication & 2FA logic
â”‚       â”‚   â”œâ”€â”€ UserService.cs            # User management & invitations
â”‚       â”‚   â”œâ”€â”€ AzureService.cs           # Blob storage operations
â”‚       â”‚   â”œâ”€â”€ EmailService.cs           # SMTP email dispatch
â”‚       â”‚   â””â”€â”€ ReferenceTokenService.cs  # Refresh token rotation
â”‚       â”‚
â”‚       â””â”€â”€ ðŸ“ Startup/                  # Modular DI configuration
â”‚           â”œâ”€â”€ MvcSetup.cs               # Controllers, API versioning, CORS, AutoMapper
â”‚           â”œâ”€â”€ MongoDbSetup.cs           # MongoDB client registration
â”‚           â”œâ”€â”€ AzureBlobSetup.cs         # Azure Blob client registration
â”‚           â”œâ”€â”€ HealthCheckSetup.cs       # Health check registrations
â”‚           â”œâ”€â”€ LoggerSetup.cs            # Serilog configuration
â”‚           â”œâ”€â”€ ServiceInjectionSetup.cs  # Service DI bindings
â”‚           â”œâ”€â”€ RepositoryInjectionSetup.cs # Repository DI bindings
â”‚           â”œâ”€â”€ ConfigureSwaggerOptions.cs  # Versioned Swagger doc config
â”‚           â”œâ”€â”€ SwaggerExtension.cs        # Swagger middleware pipeline
â”‚           â””â”€â”€ SwaggerDefaultValues.cs    # Swagger operation filter
â”‚
â””â”€â”€ ðŸ“ test/
    â”œâ”€â”€ coverage_check.ps1                 # PowerShell coverage gate script (â‰¥60%)
    â””â”€â”€ taskmanager.tests/              # Test project
        â”œâ”€â”€ taskmanager.tests.csproj
        â”œâ”€â”€ Controller/                    # Controller unit tests
        â”‚   â”œâ”€â”€ AuthControllerTests.cs
        â”‚   â”œâ”€â”€ UserControllerTests.cs
        â”‚   â”œâ”€â”€ AzureControllerTests.cs
        â”‚   â””â”€â”€ ReferenceTokenControllerTests.cs
        â”œâ”€â”€ Services/                      # Service unit tests
        â”‚   â”œâ”€â”€ AuthServiceTests.cs
        â”‚   â”œâ”€â”€ UserServiceTests.cs
        â”‚   â”œâ”€â”€ AzureServiceTests.cs
        â”‚   â”œâ”€â”€ EmailServiceTests.cs
        â”‚   â”œâ”€â”€ JwtUtilsTests.cs
        â”‚   â””â”€â”€ ReferenceTokenServiceTests.cs
        â”œâ”€â”€ Exceptions/                    # Exception handling tests
        â”œâ”€â”€ Healthchecks/                  # Health check tests
        â”œâ”€â”€ Logging/                       # Logging infrastructure tests
        â””â”€â”€ Repository/                    # Repository tests
```

---

## ðŸš€ Getting Started

### Prerequisites

| Requirement                                                                           | Minimum Version | Notes                                                                                   |
| :------------------------------------------------------------------------------------ | :-------------- | :-------------------------------------------------------------------------------------- |
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0)                         | 10.0            | Required to build and run                                                               |
| [MongoDB](https://www.mongodb.com/try/download/community)                             | 5.0+            | Local instance or [MongoDB Atlas](https://www.mongodb.com/atlas) cluster                |
| [Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite) | Latest          | Local Azure Blob Storage emulator (or active Azure Storage Account)                     |
| SMTP Server                                                                           | â€”               | [Mailtrap](https://mailtrap.io/) / [SendGrid](https://sendgrid.com/) for email delivery |
| [Git](https://git-scm.com/)                                                           | 2.x+            | Version control                                                                         |

### Installation

```bash
# 1. Clone the repository
git clone https://github.com/AyushRajSingh30/taskmanager.git
cd taskmanager

# 2. Restore NuGet dependencies
dotnet restore

# 3. Build the solution
dotnet build --configuration Release
```

### Configuration

The application uses a layered configuration system. Update `appsettings.Development.json` for local development:

```jsonc
{
  "ApplicationName": "taskmanager",
  "Environment": "Development",
  "Version": "1.0.0",

  // JWT Token Configuration
  "JWT": {
    "ValidAudience": "http://localhost:3000",
    "ValidIssuer": "https://localhost:44330",
    "AccessTokenTTL": 15, // Access token lifetime in minutes
    "RefreshTokenTTL": 30, // Refresh token lifetime in days
    "InviteTokenTTL": 1440, // Invite token lifetime in minutes (24h)
    "Secret": "<YOUR_JWT_SECRET_MIN_64_CHARS>",
    "InviteSecret": "<YOUR_INVITE_SECRET_MIN_64_CHARS>",
  },

  // AES Encryption Key for Password Hashing
  "Hashing": {
    "Key": "<YOUR_32_CHAR_ENCRYPTION_KEY>",
  },

  // MongoDB Connection
  "MongoDb": {
    "DbConnectionUri": "mongodb://localhost:27017",
    "DatabaseName": "taskmanagerDB",
  },

  // Serilog Logging Configuration
  "Serilog": {
    "Using": ["Serilog.Sinks.MongoDB"],
    "MinimumLevel": {
      "Default": "Debug",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.AspNetCore": "Warning",
        "System": "Warning",
      },
    },
    "Enrich": [
      "FromLogContext",
      "WithMachineName",
      "WithThreadId",
      "WithProcessId",
    ],
    "WriteTo": [
      {
        "Name": "MongoDbBson",
        "Args": {
          "databaseUrl": "mongodb://localhost:27017/taskmanagerDB",
          "collectionName": "application-logs",
        },
      },
    ],
  },

  // Azure Blob Storage
  "AzureStorage": {
    "ConnectionString": "UseDevelopmentStorage=true",
    "ContainerName": "enterprise-core-container",
    "BlobServiceUrl": "https://<your-account>.blob.core.windows.net/",
  },

  // Social Authentication (OAuth2)
  "Google": {
    "ClientId": "<YOUR_GOOGLE_OAUTH_CLIENT_ID>",
  },
  "Microsoft": {
    "ClientId": "<YOUR_MICROSOFT_OAUTH_CLIENT_ID>",
  },

  // Frontend Integration
  "Frontend": {
    "AcceptInviteUrl": "https://yourfrontend.com/accept-invite?token={0}",
  },
}
```

> [!IMPORTANT]
> **Never commit secrets to source control.** Use [.NET Secret Manager](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets) for local development or Azure Key Vault / GitHub Secrets for production environments.

### Running the Application

```bash
# Run with default profile
dotnet run --project src/taskmanager.Api/taskmanager.Api.csproj

# Run with hot reload (development)
dotnet watch run --project src/taskmanager.Api/taskmanager.Api.csproj
```

Once the application is running:

| Resource               | URL                              |
| :--------------------- | :------------------------------- |
| **Swagger UI (HTTP)**  | `http://localhost:5220/swagger`  |
| **Swagger UI (HTTPS)** | `https://localhost:7202/swagger` |
| **Health Check**       | `https://localhost:7202/health`  |

---

## ðŸ“¡ API Reference

All versioned endpoints follow the pattern: `api/v{version}/{controller}/{action}`

**Default API Version:** `1.0`

### Authentication Endpoints (`AuthController`)

| Method | Endpoint                       | Auth      | Description                                                       |
| :----- | :----------------------------- | :-------- | :---------------------------------------------------------------- |
| `POST` | `/api/v1/auth/login`           | ðŸ”“ Public | Authenticate with email/password. Returns JWT or triggers 2FA OTP |
| `POST` | `/api/v1/auth/register`        | ðŸ”“ Public | Register a new user account with OTP email verification           |
| `POST` | `/api/v1/auth/verify-email`    | ðŸ”“ Public | Verify email address with 6-digit OTP code                        |
| `POST` | `/api/v1/auth/verify-otp`      | ðŸ”“ Public | Complete 2FA login by verifying OTP code                          |
| `POST` | `/api/v1/auth/resend-otp`      | ðŸ”“ Public | Resend a 2FA or email verification OTP                            |
| `POST` | `/api/v1/auth/reset-password`  | ðŸ”“ Public | Reset password using OTP verification                             |
| `POST` | `/api/v1/auth/google/login`    | ðŸ”“ Public | Authenticate via Google OAuth2 ID token                           |
| `POST` | `/api/v1/auth/microsoft/login` | ðŸ”“ Public | Authenticate via Microsoft OAuth2 ID token                        |
| `POST` | `/api/v1/auth/logout`          | ðŸ”’ JWT    | Revoke refresh token and clear session cookie                     |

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

| Method   | Endpoint                     | Auth      | Description                              |
| :------- | :--------------------------- | :-------- | :--------------------------------------- |
| `GET`    | `/api/v1/user/{id}`          | ðŸ”’ JWT    | Retrieve user profile by ID              |
| `PUT`    | `/api/v1/user/{id}`          | ðŸ”’ JWT    | Update an existing user's profile        |
| `DELETE` | `/api/v1/user/{id}`          | ðŸ”’ JWT    | Delete a user account                    |
| `POST`   | `/api/v1/user/invite`        | ðŸ”’ JWT    | Send an invitation email to a new user   |
| `POST`   | `/api/v1/user/accept-invite` | ðŸ”“ Public | Accept an invitation using a valid token |

---

### Token Management Endpoints (`ReferenceTokenController`)

| Method | Endpoint                         | Auth      | Description                                   |
| :----- | :------------------------------- | :-------- | :-------------------------------------------- |
| `POST` | `/api/v1/referencetoken/refresh` | ðŸª Cookie | Rotate refresh token and issue new access JWT |

> The refresh token is read from the `refreshToken` HttpOnly cookie. A new rotated token is set in the response.

---

### Azure Blob Storage Endpoints (`AzureController`)

| Method   | Endpoint                          | Auth   | Description                                               |
| :------- | :-------------------------------- | :----- | :-------------------------------------------------------- |
| `POST`   | `/api/v1/azure/upload/blob`       | ðŸ”’ JWT | Upload a file to Azure Blob Storage (multipart/form-data) |
| `DELETE` | `/api/v1/azure/delete/{blobName}` | ðŸ”’ JWT | Delete a blob by name                                     |

---

### Health Check Endpoint

| Method | Endpoint  | Auth      | Description                                    |
| :----- | :-------- | :-------- | :--------------------------------------------- |
| `GET`  | `/health` | ðŸ”“ Public | Returns JSON health status of all dependencies |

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

## ðŸ”€ API Versioning

taskmanager implements a **Combined Multi-Reader Strategy** supporting three versioning methods simultaneously:

| Strategy             | Usage                 | Example                             |
| :------------------- | :-------------------- | :---------------------------------- |
| **URI Path Segment** | Primary (recommended) | `GET /api/v1/user/123`              |
| **Custom Header**    | SPA & Mobile Clients  | `x-api-version: 1.0`                |
| **Query Parameter**  | Ad-hoc Testing        | `GET /api/user/123?api-version=1.0` |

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

| Change Type                       | Impact       | Action Required                 |
| :-------------------------------- | :----------- | :------------------------------ |
| Removing an endpoint or DTO field | **Breaking** | New major version (`v1` â†’ `v2`) |
| Renaming an existing field        | **Breaking** | New major version               |
| Adding a required parameter       | **Breaking** | New major version               |
| Changing a property data type     | **Breaking** | New major version               |
| Adding an optional response field | Non-Breaking | Can add to current version      |
| Adding a new endpoint             | Non-Breaking | Can add to current version      |

> ðŸ“– For the complete versioning guidelines and decision matrix, see [API_VERSIONING_GUIDELINES.md](docs/API_VERSIONING_GUIDELINES.md).
> ðŸ›¡ï¸ For complete rate limiting guidelines and k6 load testing instructions, see [RATE_LIMITING_GUIDELINES.md](docs/RATE_LIMITING_GUIDELINES.md).

---

## ðŸ” Authentication & Authorization

### Authentication Flow

```
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”     Login        â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”     Validate      â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚  Client  â”‚â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â–¶ â”‚ AuthControllerâ”‚â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â–¶â”‚AuthServiceâ”‚
â”‚          â”‚                  â”‚              â”‚                    â”‚          â”‚
â”‚          â”‚â—€â”€â”€â”€ JWT Token â”€â”€â”€â”‚              â”‚â—€â”€â”€ Generate JWT â”€â”€â”‚          â”‚
â”‚          â”‚    + Cookie       â”‚              â”‚   + Refresh Token â”‚          â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜                  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜                   â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜

     â”‚                              â”‚
     â”‚  2FA Enabled?                â”‚
     â”‚  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
     â”‚  â”‚
     â–¼  â–¼
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”   Verify OTP    â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚  Client  â”‚â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â–¶â”‚ AuthControllerâ”‚â”€â”€â–¶ Issue Tokens
â”‚ (OTP)    â”‚â—€â”€â”€ JWT Token â”€â”€â”€â”‚ /verify-otp  â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜                 â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
```

### Token Architecture

| Token                  | Storage                                | Lifetime                  | Purpose                               |
| :--------------------- | :------------------------------------- | :------------------------ | :------------------------------------ |
| **Access Token (JWT)** | Client memory / `Authorization` header | 15 minutes (configurable) | API request authentication            |
| **Refresh Token**      | `refreshToken` HttpOnly Secure cookie  | 30 days (configurable)    | Silent access token renewal           |
| **Invite Token**       | Email link                             | 24 hours (configurable)   | User invitation acceptance            |
| **OTP Code**           | MongoDB (`UserOtp` collection)         | 5 minutes                 | 2FA verification & email verification |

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

- **`[Authorize]`** â€” Validates JWT token via `JwtMiddleware`, extracts user from `HttpContext.Items`
- **`[AllowAnonymous]`** â€” Bypasses JWT middleware validation for public endpoints

---

## ðŸ“Š Logging & Diagnostics

### Serilog Configuration

Every API request is traced end-to-end using structured logging:

```
[Request Received] â†’ [Method Execution Start] â†’ [Business Logic] â†’ [Method Execution End] â†’ [Response Sent]
```

### Log Enrichment Properties

| Property                 | Source                       | Purpose                          |
| :----------------------- | :--------------------------- | :------------------------------- |
| `CorrelationId`          | `Guid.NewGuid()` per request | Cross-system request tracing     |
| `HttpMethod`             | `HttpContext.Request.Method` | Request method (GET, POST, etc.) |
| `EndPoint`               | `HttpContext.Request.Path`   | Target API endpoint              |
| `MachineName`            | Serilog enricher             | Infrastructure identification    |
| `ThreadId` / `ProcessId` | Serilog enricher             | Debugging concurrency issues     |

### Log Sinks

| Sink        | Configuration                 | Purpose                                 |
| :---------- | :---------------------------- | :-------------------------------------- |
| **File**    | `logs/log-.txt` (rotating)    | Local development debugging             |
| **MongoDB** | `application-logs` collection | Production log aggregation and querying |

---

## ðŸ§ª Testing & Quality Assurance

### Test Framework

| Component   | Technology                     |
| :---------- | :----------------------------- |
| Test Runner | xUnit 2.9.2                    |
| Mocking     | Moq 4.20.72                    |
| Coverage    | Coverlet 6.0.2                 |
| SDK         | Microsoft.NET.Test.Sdk 17.12.0 |

### Test Coverage Matrix

| Layer              | Test Files                                                                                                                      | Components Tested                                          |
| :----------------- | :------------------------------------------------------------------------------------------------------------------------------ | :--------------------------------------------------------- |
| **Controllers**    | `AuthControllerTests`, `UserControllerTests`, `AzureControllerTests`, `ReferenceTokenControllerTests`                           | HTTP status codes, request validation, response formatting |
| **Services**       | `AuthServiceTests`, `UserServiceTests`, `AzureServiceTests`, `EmailServiceTests`, `JwtUtilsTests`, `ReferenceTokenServiceTests` | Business logic, error handling, edge cases                 |
| **Infrastructure** | `Exceptions/`, `Healthchecks/`, `Logging/`, `Repository/`                                                                       | Exception mapping, health probes, log formatting           |

### Running Tests

```bash
# Run the complete test suite
dotnet test

# Run with verbose output
dotnet test --verbosity normal

# Run with code coverage (Cobertura XML)
dotnet test --collect:"XPlat Code Coverage"

# Run the coverage gate script (requires â‰¥60%)
pwsh -ExecutionPolicy Bypass -File test/coverage_check.ps1
```

### Coverage Enforcement

The project enforces a **minimum 60% line coverage** threshold via the `coverage_check.ps1` script. The script:

1. Parses the Cobertura XML coverage report
2. Calculates overall line rate for the `taskmanager.Api` package
3. Reports per-class coverage breakdown
4. **Fails the CI pipeline** if coverage drops below 60%

---

## âš™ï¸ CI/CD Pipeline

The project uses **GitHub Actions** with a multi-stage pipeline defined in `.github/workflows/main.yml`:

```
  Push (Any Branch)        PR to main/develop         Push to main
        â”‚                        â”‚                         â”‚
        â–¼                        â–¼                         â–¼
â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”        â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”          â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
â”‚ Format Check â”‚â”€â”€â”€â”€â”€â”€â”€â–¶â”‚ Test +       â”‚          â”‚ Build        â”‚
â”‚ (dotnet      â”‚        â”‚ Coverage     â”‚          â”‚ (Release)    â”‚
â”‚  format)     â”‚        â”‚ (â‰¥60% gate)  â”‚          â”‚              â”‚
â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜        â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜          â””â”€â”€â”€â”€â”€â”€â”¬â”€â”€â”€â”€â”€â”€â”€â”˜
                                                         â”‚
                                                         â–¼
                                                  â”Œâ”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
                                                  â”‚ Deploy to    â”‚
                                                  â”‚ Azure App    â”‚
                                                  â”‚ Service      â”‚
                                                  â”‚ (Production) â”‚
                                                  â””â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
```

### Pipeline Stages

| Stage               | Trigger                  | Description                                                    |
| :------------------ | :----------------------- | :------------------------------------------------------------- |
| **Format Check**    | Every push               | Runs `dotnet format --verify-no-changes` to enforce code style |
| **Test + Coverage** | PRs to `main`/`develop`  | Runs full test suite with Coverlet, enforces â‰¥60% coverage     |
| **Build**           | Push to `main`/`develop` | Builds Release configuration, publishes deployment artifact    |
| **Deploy**          | Push to `main` only      | Deploys to Azure App Service (`b2bagent`) via OIDC federation  |

### Azure Deployment Authentication

The pipeline uses **OIDC (OpenID Connect)** federated credentials â€” no long-lived secrets stored:

```yaml
- name: Login to Azure
  uses: azure/login@v2
  with:
    client-id: ${{ secrets.AZURE_CLIENT_ID }}
    tenant-id: ${{ secrets.AZURE_TENANT_ID }}
    subscription-id: ${{ secrets.AZURE_SUBSCRIPTION_ID }}
```

---

## ðŸš€ Deployment

### Azure App Service (Production)

The application is automatically deployed to **Azure App Service** on every push to `main`:

| Setting      | Value                              |
| :----------- | :--------------------------------- |
| **App Name** | `b2bagent`                         |
| **Slot**     | `Production`                       |
| **Platform** | Windows                            |
| **Auth**     | Azure OIDC (Federated Credentials) |

### Manual Deployment

```bash
# Build release artifacts
dotnet publish src/taskmanager.Api/taskmanager.Api.csproj -c Release -o ./publish

# Deploy to Azure (requires Azure CLI login)
az webapp deployment source config-zip \
  --resource-group <resource-group> \
  --name b2bagent \
  --src ./publish.zip
```

---

## ðŸ”’ Security Best Practices

| Practice                      | Implementation                                                                    |
| :---------------------------- | :-------------------------------------------------------------------------------- |
| **Password Encryption**       | AES-based encryption via `IEncryption` â€” passwords never stored in plaintext      |
| **Stateless Authentication**  | JWT access tokens prevent session hijacking and CSRF                              |
| **Refresh Token Rotation**    | Each token refresh invalidates the previous token, preventing replay attacks      |
| **HttpOnly Secure Cookies**   | Refresh tokens stored in `HttpOnly`, `Secure`, `SameSite=Strict` cookies          |
| **Account Lockout**           | Automatic lockout after 5 failed login attempts                                   |
| **OTP Attempt Limiting**      | OTP verification fails and is revoked after 3 incorrect attempts                  |
| **IP Origin Validation**      | 2FA OTP verification checks client IP matches the original login origin           |
| **Global Exception Handling** | `AppException` middleware prevents stack traces and internal details from leaking |
| **CORS Configuration**        | Configurable allowed origins (restrict in production via `MvcSetup.cs`)           |
| **Secret Management**         | Secrets externalized via `appsettings`, environment variables, or Secret Manager  |
| **Dependency Injection**      | Scoped and Transient services ensure safe parallel execution and testability      |

---

## ðŸŒ Environment Variables

The following secrets must be configured in production (via Azure App Settings, GitHub Secrets, or environment variables):

| Variable                         | Description                                  |
| :------------------------------- | :------------------------------------------- |
| `JWT__Secret`                    | JWT signing key (min 64 characters)          |
| `JWT__InviteSecret`              | Invite token signing key (min 64 characters) |
| `Hashing__Key`                   | 32-character AES encryption key              |
| `MongoDb__DbConnectionUri`       | MongoDB connection string                    |
| `MongoDb__DatabaseName`          | MongoDB database name                        |
| `AzureStorage__ConnectionString` | Azure Blob Storage connection string         |
| `AzureStorage__ContainerName`    | Blob container name                          |
| `Google__ClientId`               | Google OAuth2 Client ID                      |
| `Microsoft__ClientId`            | Microsoft OAuth2 Client ID                   |
| `Frontend__AcceptInviteUrl`      | Frontend URL for invitation acceptance       |
| `AZURE_CLIENT_ID`                | Azure OIDC Client ID (CI/CD)                 |
| `AZURE_TENANT_ID`                | Azure OIDC Tenant ID (CI/CD)                 |
| `AZURE_SUBSCRIPTION_ID`          | Azure Subscription ID (CI/CD)                |

---

## ðŸ¤ Contributing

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

- Follow existing architectural patterns (Controller â†’ Service â†’ Repository)
- All new controllers **must** have `[ApiVersion("X.Y")]` and versioned route attributes
- All new endpoints **must** have corresponding unit tests
- Code coverage must remain **â‰¥60%** on the `taskmanager.Api` package
- Run `dotnet format` before committing â€” the CI pipeline will reject unformatted code
- Use Serilog structured logging with `LoggingProperties` correlation context

### API Versioning Compliance

- **Breaking changes** require a new major API version (`v1` â†’ `v2`)
- **Non-breaking changes** (optional fields, new endpoints) may be added in-place
- Refer to [API_VERSIONING_GUIDELINES.md](docs/API_VERSIONING_GUIDELINES.md) for the complete decision matrix

---

## ðŸ“„ License

This project is licensed under the **MIT License**. See the [LICENSE](LICENSE) file for details.

---

## ðŸ“¬ Contact

**Ayush Raj Singh** â€” [@AyushRajSingh30](https://github.com/AyushRajSingh30)

**Project Repository:** [https://github.com/AyushRajSingh30/taskmanager](https://github.com/AyushRajSingh30/taskmanager)

---

<p align="center">
  <strong>Built with â¤ï¸ by the taskmanager Team</strong>
</p>

<p align="center">
  <sub>If you find this project useful, consider giving it a â­ on GitHub!</sub>
</p>
