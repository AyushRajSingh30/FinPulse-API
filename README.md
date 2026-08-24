<p align="center">
  <img src="https://img.shields.io/badge/taskmanager--api-API-0d1117?style=for-the-badge&logo=dotnet&logoColor=white" alt="taskmanager API" />
</p>

<h1 align="center">taskmanager API</h1>

<p align="center">
  <strong>A production-ready, enterprise-grade .NET 10 Web API for secure task management, real-time analytics, and cloud-native identity services.</strong>
</p>

<p align="center">
  <a href="https://github.com/AyushRajSingh30/taskmanager/actions"><img src="https://img.shields.io/github/actions/workflow/status/AyushRajSingh30/taskmanager/main.yml?branch=main&style=flat-square&logo=githubactions&logoColor=white&label=CI%2FCD" alt="CI/CD Status" /></a>
  <a href="#"><img src="https://img.shields.io/badge/coverage-%E2%89%A580%25-brightgreen?style=flat-square&logo=codecov&logoColor=white" alt="Code Coverage" /></a>
  <a href="https://dotnet.microsoft.com/download/dotnet/10.0"><img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10" /></a>
  <a href="https://www.mongodb.com/"><img src="https://img.shields.io/badge/MongoDB-3.10-47A248?style=flat-square&logo=mongodb&logoColor=white" alt="MongoDB" /></a>
  <a href="https://azure.microsoft.com/"><img src="https://img.shields.io/badge/Azure-App%20Service-0078D4?style=flat-square&logo=microsoftazure&logoColor=white" alt="Azure" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-blue?style=flat-square" alt="License: MIT" /></a>
</p>

---

## 📌 Table of Contents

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
  - [Dashboard & Analytics Endpoints](#dashboard--analytics-endpoints-dashboardcontroller)
  - [Task & Notes Management Endpoints](#task--notes-management-endpoints-taskcontroller)
  - [Authentication Endpoints](#authentication-endpoints-authcontroller)
  - [User Management Endpoints](#user-management-endpoints-usercontroller)
  - [Token Management Endpoints](#token-management-endpoints-referencetokencontroller)
  - [Health Check Endpoint](#health-check-endpoint)
- [API Versioning](#-api-versioning)
- [Authentication & Authorization](#-authentication--authorization)
- [Logging & Diagnostics](#-logging--diagnostics)
- [Testing & Quality Assurance](#-testing--quality-assurance)
- [Security Best Practices](#-security-best-practices)
- [Environment Variables](#-environment-variables)
- [Contributing](#-contributing)
- [License](#-license)

---

## Overview

**taskmanager API** is a high-performance, enterprise .NET 10 Web API backend engineered for team task orchestration, user management, and live productivity analytics. It features native MongoDB `$facet` aggregate metrics, compound Full-Text search, activity timeline auditing, multi-factor authentication (JWT + HttpOnly Cookie Refresh + 2FA OTP), and cloud-native integrations.

The codebase strictly enforces **Clean 5-Tier Architecture**, using the **Repository Pattern**, static MongoDB filter encapsulation, AutoMapper DTO isolation, and centralized response dictionaries.

### Capabilities Matrix

| Capability | Technical Description |
| :--- | :--- |
| **High-Performance Analytics** | MongoDB `$facet` aggregation pipeline for on-demand velocity metrics and monthly task trends |
| **Native Full-Text Search** | Single compound MongoDB Text Index (`CreatedBy` + `Title` + `Content`) for lightning-fast queries |
| **Soft Delete Architecture** | Atomic `IsArchived = true` soft deletions with automatic exclusion in standard query filters |
| **Production Identity** | JWT Access Tokens, HttpOnly Cookie Refresh Tokens, 2FA OTP, Google & Microsoft OAuth2 |
| **Centralized AppMessages** | Zero inline hardcoded strings; all API responses managed via centralized `AppMessage` dictionary |
| **Dual-Sink Diagnostics** | Structured Serilog logging with execution timing (`Stopwatch`) mapped to File and MongoDB sinks |

---

## 🚀 Key Features

### 1. Dashboard & Velocity Analytics
- **Aggregation Pipeline**: Native MongoDB `$facet` pipeline executed in a single round-trip query.
- **Null Safety**: Built-in `$ifNull` date projections to prevent aggregation errors on missing dates.
- **Timeframe Filtering**: Filter by `7days`, `30days`, `this_month`, `this_year`, `all`, or custom `startDate`/`endDate`.
- **Flexible Grouping**: Dynamic data grouping by `day`, `week`, `month`, or `year`.

### 2. Task & Notes Management Engine
- **Full Lifecycle**: Complete Task CRUD with priority tags (`Low`, `Medium`, `High`, `Urgent`), status transitions, and checklist items.
- **Soft Deletion**: Atomic soft-delete updating `IsArchived = true` and `ModifiedOn`.
- **Search & Filters**: Static filter helper encapsulation with native MongoDB text search.
- **Activity Auditing**: Automatic activity timeline recording (`TimelineAction.Created`, `Updated`, `Deleted`, `Pinned`).

### 3. Authentication & RBAC Safety
- **State-of-the-Art JWT**: Short-lived JWT access tokens paired with HttpOnly refresh tokens.
- **Route Protection**: Class-level `[Authorize]` attributes enforcing JWT authorization across all business controllers.
- **Role Overloads**: `[Authorize(UserRole.SuperAdmin, UserRole.Admin)]` protection for sensitive endpoints.

---

## 🏗 Architecture

```
┌───────────────────────────────────────────────────────────┐
│                      Controllers                          │
│         (src/taskmanager.Api/Controllers/...)             │
└─────────────────────────────┬─────────────────────────────┘
                              │
               ┌──────────────┴──────────────┐
               ▼                             ▼
┌────────────────────────────┐  ┌───────────────────────────┐
│     Application Services   │  │   AutoMapper & DTO Layer  │
│  (Application/Services/..) │  │ (Application/Mapper/...)  │
└──────────────┬─────────────┘  └───────────────────────────┘
               │
               ├──────────────────────────────┐
               ▼                              ▼
┌────────────────────────────┐  ┌───────────────────────────┐
│   Infrastructure Repos     │  │   Static Filter Helpers   │
│(Infrastructure/Repositories)  (Infrastructure/Filter/...) │
└──────────────┬─────────────┘  └───────────────────────────┘
               │
               ▼
┌────────────────────────────┐
│      MongoDB Database      │
└────────────────────────────┘
```

---

## 🛠 Technology Stack

| Category | Technology | Version |
| :--- | :--- | :--- |
| **Runtime** | [.NET](https://dotnet.microsoft.com/) | 10.0 |
| **Framework** | ASP.NET Core Web API | 10.0 |
| **Database** | [MongoDB](https://www.mongodb.com/) | Driver 3.10.0 |
| **Authentication** | JWT / OAuth2 (Google, Microsoft) | System.IdentityModel.Tokens.Jwt 8.19.2 |
| **API Versioning** | [Asp.Versioning.Mvc](https://github.com/dotnet/aspnet-api-versioning) | 8.1.0 |
| **Logging** | [Serilog](https://serilog.net/) (File + MongoDB sinks) | 4.3.1 |
| **Cloud Storage** | [Azure Blob Storage](https://azure.microsoft.com/) | SDK 12.29.1 |
| **Object Mapping** | [AutoMapper](https://automapper.org/) | 16.2.0 |
| **Testing** | [xUnit](https://xunit.net/) + [Moq](https://github.com/devlooped/moq) | xUnit 2.9.2 / Moq 4.20.72 |

---

## 📁 Project Structure

```text
taskmanager/
├── taskmanager.Api.sln               # Solution file
├── README.md                         # Project documentation
├── .agents/AGENTS.md                 # Mandatory AI Agent Rulebook
│
├── src/
│   ├── taskmanager.Api/              # API Controllers & Startup
│   │   ├── Controllers/              # TaskController, DashboardController, UserController
│   │   ├── Authorization/            # Custom [Authorize] attributes & JWT context
│   │   └── Startup/                  # Modular DI startup scripts
│   │
│   ├── taskmanager.Application/      # Services, DTOs, AutoMapper Profile
│   │   ├── Services/                 # TaskService, DashboardService, UserService
│   │   ├── DTOs/                     # Request & Response DTOs
│   │   └── Mapper/                   # AutoMapper MappingProfile
│   │
│   ├── taskmanager.Infrastructure/   # Repositories & MongoDB Filters
│   │   ├── Repositories/             # TaskRepository, UserRepository
│   │   └── Filter/                   # Static MongoDB filter helpers (Task.cs, User.cs)
│   │
│   └── taskmanager.Domain/           # Domain Entities & Constants
│       ├── Entities/                 # TaskItem, Users, AuditableEntity
│       └── Common/                   # Centralized AppMessage constants
│
└── test/                             # Comprehensive Unit Test Suites
    ├── taskmanager.Api.Tests/
    ├── taskmanager.Application.Tests/
    ├── taskmanager.Infrastructure.Tests/
    └── taskmanager.Domain.Tests/
```

---

## 🚀 Getting Started

### Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [MongoDB Server](https://www.mongodb.com/try/download/community) (v5.0+ or MongoDB Atlas)
- SMTP Credentials (Mailtrap, SendGrid, or local SMTP)

### Installation

```bash
# 1. Clone repository
git clone https://github.com/AyushRajSingh30/taskmanager.git
cd taskmanager

# 2. Restore dependencies
dotnet restore

# 3. Build project
dotnet build
```

### Configuration (`appsettings.Development.json`)

```json
{
  "JWT": {
    "ValidAudience": "http://localhost:3000",
    "ValidIssuer": "https://localhost:7202",
    "Secret": "<YOUR_JWT_SECRET_MIN_64_CHARS>",
    "AccessTokenTTL": 15,
    "RefreshTokenTTL": 30
  },
  "MongoDb": {
    "DbConnectionUri": "mongodb://localhost:27017",
    "DatabaseName": "taskmanagerDB"
  }
}
```

### Running the Application

```bash
dotnet run --project src/taskmanager.Api/taskmanager.Api.csproj
```

Swagger UI will be accessible at: `https://localhost:7202/swagger`

---

## 📡 API Reference

### Dashboard & Analytics Endpoints (`DashboardController`)

| Method | Endpoint | Auth | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/v1/dashboard/analytics` | 🔒 JWT | Returns complete velocity analytics, monthly breakdown, and overview metrics |

### Task & Notes Management Endpoints (`TaskController`)

| Method | Endpoint | Auth | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/v1/task` | 🔒 JWT | Creates a new task note or checklist item |
| `GET` | `/api/v1/task/{id}` | 🔒 JWT | Retrieves a task by unique ID |
| `GET` | `/api/v1/task` | 🔒 JWT | Search & filter tasks with pagination and full-text search |
| `PUT` | `/api/v1/task/{id}` | 🔒 JWT | Updates an existing task item |
| `PATCH` | `/api/v1/task/{id}/status` | 🔒 JWT | Updates completion status of a task |
| `PATCH` | `/api/v1/task/{id}/pin` | 🔒 JWT | Toggles task pin state |
| `DELETE` | `/api/v1/task/{id}` | 🔒 JWT | Soft-deletes task (`IsArchived = true`) |

---

## 🔒 Authentication & Authorization

All business endpoints require JWT authorization in the `Authorization` HTTP header:

```http
Authorization: Bearer <your_jwt_access_token>
```

---

## 🧪 Testing & Quality Assurance

To execute all 204+ unit test suites across API, Application, Infrastructure, and Domain layers:

```bash
dotnet test
```

---

## 📜 License

This project is licensed under the **MIT License**.

---

<p align="center">
  <strong>Built with ❤️ for production excellence by Ayush Raj Singh</strong>
</p>
