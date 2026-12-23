# Library Management System (Backend API)

ASP.NET Core Web API (`.NET 8`) built with **Clean Architecture** and a **Modular Monolith** design, backed by **PostgreSQL** and **Entity Framework Core**. Structured to mirror [Riter-Rob/Car_Rental_Managment](https://github.com/Riter-Rob/Car_Rental_Managment).

## Architecture Overview
```text
LibraryManagement.sln
├── src/
│   ├── LibraryManagement.BuildingBlocks/   # Shared primitives: Result<T>/Error, IClock, IAuditLogger, ICurrentUserService, IJwtTokenGenerator, PagedResponse
│   ├── LibraryManagement.Domain/           # Entities, enums, fine/balance/utilization rules (zero framework deps)
│   ├── LibraryManagement.Application/      # Service interfaces, DTOs, options, field-level validators
│   ├── LibraryManagement.Infrastructure/   # EF Core + Npgsql DbContext, migrations, Identity, JWT, AuditLogger, services, DemoDataSeeder
│   └── LibraryManagement.Api/              # Composition root, /api/v1 controllers, middleware, rate limiting, Swagger, health check, hold-expiry worker
├── tests/
│   ├── LibraryManagement.UnitTests/        # Domain & Application unit tests + JWT & connection string tests
│   ├── LibraryManagement.ArchitectureTests/# Clean Architecture layer & controller dependency rules
│   └── LibraryManagement.IntegrationTests/ # Startup fail-fast & end-to-end PostgreSQL integration tests
├── Dockerfile                              # Multi-stage .NET 8 container build for Render / Railway / Docker
├── render.yaml                             # Render Blueprint (PostgreSQL + Docker API with Swagger UI)
└── scripts/
    └── seed-demo.ps1                       # Development-only demo dataset helper script
```

## Prerequisites
- [.NET SDK 8.0.427](global.json)
- PostgreSQL 17 (running locally on `localhost:5432`)
- EF Core CLI:
  ```powershell
  dotnet tool install --global dotnet-ef --version 8.*
  ```

---

## Complete Local Setup Guide

### 1. Create the PostgreSQL Databases
Create `library_management_dev` (and `library_management_test` for integration tests):
```powershell
psql -U postgres -c "CREATE DATABASE library_management_dev;"
psql -U postgres -c "CREATE DATABASE library_management_test;"
```

### 2. Configure Secrets via `.NET User Secrets`
Never commit database passwords, JWT signing keys, or admin passwords to `appsettings*.json`.

In Windows PowerShell 5.1:
```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=library_management_dev;Username=postgres;Password=YOUR_POSTGRES_PASSWORD" --project src/LibraryManagement.Api

$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Jwt:SigningKey" $jwtKey --project src/LibraryManagement.Api

dotnet user-secrets set "BootstrapAdmin:Email" "admin@library.local" --project src/LibraryManagement.Api
dotnet user-secrets set "BootstrapAdmin:Password" "Admin1234!" --project src/LibraryManagement.Api
dotnet user-secrets set "BootstrapAdmin:FullName" "Library Administrator" --project src/LibraryManagement.Api
```

### 3. Apply EF Core Migrations
```powershell
dotnet ef database update --project src/LibraryManagement.Infrastructure --startup-project src/LibraryManagement.Api
```
The initial migration (`InitialLibrarySchema`) creates:
- ASP.NET Identity tables (`Guid` keys) and `AuditLogs`.
- `Categories`, `Books`, `BookCopies`, `Members`.
- `BookReservations` with partial unique indexes preventing duplicate active holds per member/book (`UX_BookReservations_Active_Member_Book`) and double-assignment of physical copies (`UX_BookReservations_Ready_Copy`).
- `Loans` with partial unique index preventing double-borrowing the same copy (`UX_Loans_Open_BookCopy`) and check constraints for dates and non-negative amounts.
- `ConditionChecks`, `Payments`, append-only `Refunds`, `Receipts` (unique per loan), and `CopyRepairRecords`.

### 4. Run the API & Demo Data Seeding
In `Development` (`appsettings.Development.json`), `Database:SeedDemoData` is `true` by default, so starting the API automatically seeds 4 categories, 5 books, 7 physical copies, 3 members, and 1 closed/settled demo loan (`LN-DEMO-0001` with receipt `RCP-DEMO-0001`).

```powershell
dotnet run --project src/LibraryManagement.Api
```
- **Swagger UI:** `http://localhost:5012/swagger` (or `https://localhost:7260/swagger`)
- **Health Check:** `GET /health`
- **Optional one-shot demo seed script:** `./scripts/seed-demo.ps1`

---

## Implemented API Endpoints (`/api/v1`)
- **Auth & Staff Users:** `POST /auth/login` (IP-based fixed-window rate limiting enabled by default), `GET /auth/me`, `GET/POST/PUT /users`, `PATCH /users/{id}/status` (`Admin`)
- **Catalog:** `GET/POST/PUT /categories`, `GET/POST/PUT /books`, `GET/POST/PUT /copies`, `PATCH /copies/{id}/status`
- **Members:** `GET/POST/PUT /members`, `PATCH /members/{id}/status`
- **Reservations (Holds):** `GET/POST /reservations`, `POST /reservations/{id}/ready|cancel`, `POST /reservations/expire-stale` (`Admin`, `Librarian`)
- **Loans & Condition Checks:** `GET /loans`, `GET /loans/{id}`, `POST /loans/checkout`, `POST /loans/from-reservation/{reservationId}`, `POST /loans/{id}/renew|return|close`, `POST /loans/{id}/lost|dispute` (`Admin`, `Librarian`)
- **Fines & Receipts:** `GET/POST /loans/{id}/payments`, `POST /loans/{id}/payments/{paymentId}/refunds` (`Admin`, `Librarian`), `POST /loans/{id}/receipt`, `GET /receipts`, `GET /receipts/{id}`
- **Copy Repairs:** `GET/POST /copies/{copyId}/repairs`, `PATCH /repairs/{id}/status`
- **Reports (`Admin`, `Librarian`):** `GET /reports/summary`, `GET /reports/fine-revenue`, `GET /reports/utilization`

---

## Role-Based Access Control (RBAC)
| Role | Capabilities |
| :--- | :--- |
| `Admin` | Full access including staff user management (`/users`). |
| `Librarian` | Reports, expire stale holds, fine waivers/discounts, refunds, mark loan lost/disputed, plus all Assistant operations. |
| `Assistant` | Catalog, members, reservations, checkout/renew/return/close, fine payments, receipts, and copy repairs. |

---

## Running Tests
- **Unit tests, architecture tests, and startup validation tests:**
  ```powershell
  dotnet test
  ```
- **Full suite including PostgreSQL integration tests:**
  ```powershell
  $env:LIBRARY_TEST_CONNECTION = "Host=localhost;Port=5432;Database=library_management_test;Username=postgres;Password=YOUR_POSTGRES_PASSWORD"
  dotnet test
  ```

---

## Cloud Deployment
- **Render Blueprint (`render.yaml`):** Connect the GitHub repository as a Render Blueprint, enter `BootstrapAdmin__Password` when prompted, and Render provisions PostgreSQL, runs migrations (`Database__AutoMigrate=true`), seeds demo data (`Database__SeedDemoData=true`), and opens Swagger UI at `/`.
- **Docker / Railway (`Dockerfile`):** Build and run with `ConnectionStrings__DefaultConnection` (or `DATABASE_URL`), `Jwt__SigningKey`, `BootstrapAdmin__Email`, `BootstrapAdmin__Password`, `Database__AutoMigrate=true`, `Swagger__Enabled=true`, `Swagger__RedirectRootToSwagger=true`, and `HttpsRedirection__Enabled=false`.
