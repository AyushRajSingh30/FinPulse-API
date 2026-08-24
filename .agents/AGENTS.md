# 📘 ASP.NET Core Web API Architecture & Component Guidelines

> **Mandatory Rulebook for AI Agents & Human Developers**  
> Reference standard implementations can be found in `src/taskmanager.Api/Controllers/TaskController.cs`, `src/taskmanager.Application/Services/TaskService.cs`, and `src/taskmanager.Infrastructure/Repositories/TaskRepository.cs`.

---

## 📌 Table of Contents
1. [Architectural Layers & Separation of Concerns](#1-architectural-layers--separation-of-concerns)
2. [Layer Guidelines & Best Practices](#2-layer-guidelines--best-practices)
3. [Step-by-Step Feature Implementation Workflow](#3-step-by-step-feature-implementation-workflow)
4. [Auth & RBAC Protection Rules](#4-auth--rbac-protection-rules)
5. [Centralized AppMessage & Logging Rules](#5-centralized-appmessage--logging-rules)
6. [AutoMapper & DTO Isolation Rules](#6-automapper--dto-isolation-rules)
7. [Repository Filter & MongoDB Rules](#7-repository-filter--mongodb-rules)
8. [API Versioning & Routing Rules](#8-api-versioning--routing-rules)
9. [Method Ordering & Code Structure Rules](#9-method-ordering--code-structure-rules)
10. [Quick Rule Matrix (DOs vs DON'Ts)](#10-quick-rule-matrix-dos-vs-donts)

---

## 1. Architectural Layers & Separation of Concerns

The API codebase enforces a strict **5-Tier Layered Architecture**:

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

## 2. Layer Guidelines & Best Practices

### A. Controllers (`src/taskmanager.Api/Controllers/`) — *Thin HTTP Orchestrators*
- **Role**: Controllers handle HTTP route dispatching, request DTO validation, logging context initialization (`InitializeLoggingProperties()`), delegating to application services, and mapping standardized HTTP responses (`StatusCode(response.StatusCode, ...)`).
- **Strict Rules**:
  - **NO** direct MongoDB calls, complex domain logic, or database filter construction in Controllers.
  - Decorate every Controller with `[ApiVersion("1.0")]`, `[ApiController]`, `[Route("api/v{version:apiVersion}/[controller]")]`, and `[Authorize]`.
  - Always handle exceptions cleanly using `LoggingHelper.HandleAppException` and `LoggingHelper.HandleException`.
  - Fetch success messages from centralized `AppMessage` class.

```csharp
[ApiVersion("1.0")]
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[taskmanager.Api.Authorization.Attributes.Authorize]
public class TaskController : BaseController
{
    private readonly ITaskService _taskService;
    private readonly ILogger _logger;

    public TaskController(ILoggerProvider loggerHelper, ITaskService taskService)
    {
        _taskService = taskService;
        _logger = loggerHelper.GetLogger<TaskController>();
    }

    [HttpPost]
    public async Task<IActionResult> CreateTask([FromBody] CreateTaskDto dto, CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var loggingProperties = InitializeLoggingProperties();
        var response = new ResponseDto();

        try
        {
            LoggingHelper.LogRequestReceived(loggingProperties, new { dto.Title, dto.Status }, _logger, nameof(CreateTask), watch);

            var task = await _taskService.CreateTaskAsync(loggingProperties, dto, cancellationToken);

            response.StatusCode = (int)HttpStatusCode.Created;
            response.Message = AppMessage.TaskCreateSuccess;
            response.Data = task;
        }
        catch (AppException ex)
        {
            LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(CreateTask), _logger);
        }
        catch (Exception ex)
        {
            LoggingHelper.HandleException(ex, response, loggingProperties, nameof(CreateTask), _logger);
        }
        finally
        {
            LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(CreateTask), watch);
        }

        return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
    }
}
```

---

### B. Application Services (`src/taskmanager.Application/Services/`) — *Business Operations*
- **Role**: Contains domain workflow logic, activity timeline recording, authorization context verification, and entity-to-DTO mapping using AutoMapper.
- **Strict Rules**:
  - Implement corresponding interface in `src/taskmanager.Application/Interfaces/Services/`.
  - Mandatory `try-catch-finally` pattern with `Stopwatch` execution timing and structured Serilog logging.
  - Return Response DTOs (`TaskResponseDto`, `UserResponseDto`), **NEVER** raw database domain entities.

---

### C. Repositories (`src/taskmanager.Infrastructure/Repositories/`) — *Data Access*
- **Role**: Execute raw MongoDB collection operations (`Find`, `InsertOneAsync`, `ReplaceOneAsync`, `UpdateOneAsync`, `$facet` aggregation pipelines).
- **Strict Rules**:
  - Implement repository interface in `src/taskmanager.Application/Interfaces/Repositories/`.
  - **NO** inline BSON filter building; delegate filter construction to helper classes in `src/taskmanager.Infrastructure/Filter/`.
  - Implement soft deletes (`IsArchived = true`) when `DeleteAsync` is invoked unless hard delete is explicitly requested.

---

### D. Filter Helpers (`src/taskmanager.Infrastructure/Filter/`) — *Query Encapsulation*
- **Role**: Encapsulate complex MongoDB `FilterDefinition<T>` construction for query methods.
- **Strict Rules**:
  - Static helper classes (`Task.cs`, `User.cs`, `Company.cs`).
  - Require mandatory non-optional context parameters (`userId`, `companyId`).

---

## 3. Step-by-Step Feature Implementation Workflow

When building any new API domain module, follow this exact 6-step sequence:

```
Step 1: Domain Entity & Request/Response DTOs ➔ Domain/Entities/<Domain>.cs & Application/DTOs/
Step 2: AutoMapper Mapping Profile ➔ Application/Mapper/MappingProfile.cs
Step 3: Repository & Static Filter Helper ➔ Infrastructure/Filter/<Domain>.cs & Repositories/
Step 4: Application Service Interface & Service ➔ Application/Interfaces/Services/ & Application/Services/
Step 5: API Controller ➔ Api/Controllers/<Domain>Controller.cs
Step 6: DI Container Registration ➔ Api/Startup/ServiceInjectionSetup.cs
```

---

## 4. Auth & RBAC Protection Rules

1. **Controller Protection**:
   Decorate all business API controllers with `[taskmanager.Api.Authorization.Attributes.Authorize]` at class level.

2. **Role Restrictions**:
   Use role overload for administrative actions:
   `[Authorize(UserRole.SuperAdmin, UserRole.Admin)]`

3. **User Context Extraction**:
   Controllers inherit from `BaseController` and initialize `LoggingProperties` via `InitializeLoggingProperties()`, providing `UserID` and `CompanyId` extracted from JWT claims.

---

## 5. Centralized AppMessage & Logging Rules

- **NEVER** hardcode success response messages, error descriptions, or exception format strings inline inside Controllers, Services, Repositories, or Healthchecks.
- **ALL** user-facing API response messages, error messages, and exception string formats **MUST** be defined in the centralized `AppMessage` class (`src/taskmanager.Domain/Common/AppMessage.cs`) or `LogMessages` class (`src/taskmanager.Application/Logging/LogMessages.cs`).

```csharp
// AppMessage.cs
public const string TaskCreateSuccess = "Task created successfully.";
public const string TaskNotFoundFormat = "Task with ID '{0}' was not found.";

// Usage in Service:
throw AppException.NotFound(string.Format(AppMessage.TaskNotFoundFormat, id));

// Usage in Controller:
response.Message = AppMessage.TaskCreateSuccess;
```

---

## 6. AutoMapper & DTO Isolation Rules

- **Entity Isolation**: Domain Entities (`Users`, `Company`, `TaskItem`) **MUST NEVER** be returned directly to API clients.
- Always map Domain Entities to dedicated Response DTOs (`UserListDto`, `TaskResponseDto`) using AutoMapper before returning.
- Keep mapping definitions organized into dedicated sections in `src/taskmanager.Application/Mapper/MappingProfile.cs`.

---

## 7. Repository Filter & MongoDB Rules

- **Filter Encapsulation**: MongoDB filter logic must be placed inside static filter helper classes in `src/taskmanager.Infrastructure/Filter/`.
- **Text Search Indexing**: MongoDB permits strictly **ONE text index per collection**. When performing text search alongside standard filters, standard B-Tree fields must prefix the text fields in a single compound text index (`Combine(Ascending(t => t.CreatedBy), Text(t => t.Title), Text(t => t.Content))`).
- **BSON Numeric Safety**: Handle MongoDB `$facet` aggregation pipelines with `BsonValue.ToInt32()` to avoid numeric casting errors.

---

## 8. API Versioning & Routing Rules

- Every controller must be decorated with `[ApiVersion("1.0")]`.
- Route attributes MUST follow `[Route("api/v{version:apiVersion}/[controller]")]`.
- Support multi-reader strategy (`UrlSegmentApiVersionReader`, `HeaderApiVersionReader("x-api-version")`, `QueryStringApiVersionReader("api-version")`).

---

## 9. Method Ordering & Code Structure Rules

All methods inside files (Controllers, Services, Repositories, Interfaces) must be organized in the following order:

1. **Constructors / Initialization**
2. **Creation / Registration methods** (`CreateAsync`, `Register...`)
3. **Retrieval / Get methods** (`GetByIdAsync`, `GetListAsync`)
4. **Update / Save methods** (`UpdateAsync`, `TogglePinAsync`)
5. **Deletion / Remove methods** (`DeleteAsync`)

---

## 10. Quick Rule Matrix (DOs vs DON'Ts)

| Category | ✅ DO (Allowed Practice) | ❌ DON'T (Forbidden Practice) |
| :--- | :--- | :--- |
| **Controllers** | Keep thin; return `StatusCode(response.StatusCode, ...)`. | Write inline database queries or BSON filter builders. |
| **Services** | Map entities to DTOs using AutoMapper; log method timing. | Return raw MongoDB domain entities directly to controllers. |
| **Repositories** | Use static filter helpers from `Infrastructure/Filter/`. | Write inline `Builders<T>.Filter` logic inside repository files. |
| **Messages** | Store strings in `AppMessage.cs` or `LogMessages.cs`. | Hardcode string messages like `"Task created"` inline. |
| **Auth** | Protect controllers with `[Authorize]`. | Leave routes exposed with `[AllowAnonymous]` without explicit requirement. |
| **Indexing** | Use compound text index (`CreatedBy + Title + Content`). | Create multiple independent text indexes on the same MongoDB collection. |
| **Soft Delete** | Update `IsArchived = true` upon `DeleteAsync`. | Hard-delete documents unless explicitly requested. |
