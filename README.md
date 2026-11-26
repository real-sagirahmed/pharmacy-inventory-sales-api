# Pharmacy Inventory & Sales REST API

A production-oriented **Pharmacy Inventory & Sales REST API** built with **ASP.NET Core 9**, **Entity Framework Core 9**, **ASP.NET Core Identity**, **JWT Bearer Authentication**, **Role-Based Access Control (RBAC)**, and **Microsoft SQL Server**.

> **Portfolio Note:** This is Project-03 in a progressive backend engineering portfolio (`Project-01: BlogManagement`, `Project-02: TaskManagement`, `Project-03: PharmacyManagement`). It demonstrates real-world business workflows: batch-level stock tracking, **FEFO (First Expired, First Out)** allocation, `FreeQuantity` effective unit costing, atomic POS sales, SQL Server row-level concurrency protection (`UPDLOCK, ROWLOCK`), immutable stock ledgers, sale returns, and financial reporting.

---

## 1. Key Capabilities

* **Master Catalog & Medicine Management:** Categories, Generic Names, Manufacturers, Units, Medicines (unique SKU + optional Barcode, reorder levels, soft deactivation `MED-06`), Suppliers, and Customers.
* **Purchase Draft & GRN Receiving Workflow:** Draft purchases do not mutate stock (`PUR-07`); receiving a purchase atomically generates a `GRN` number, creates batch records with `FreeQuantity` cost dilution `(Quantity * UnitCost) / (Quantity + FreeQuantity)`, and appends `PurchaseIn` entries to `StockTransactions`.
* **Batch & Expiry Inventory Control:** Tracks per-batch `ManufacturingDate`, `ExpiryDate`, `PurchasePrice`, `SellingPrice`, `AvailableQuantity`, `RowVersion`, low-stock alerts, near-expiry alerts, expired stock detection, and reasoned `AdjustmentIn` / `AdjustmentOut` / `ExpiryWriteOff` ledger entries.
* **FEFO Sales Processing & Concurrency Control:**
  * Excludes expired batches (`ExpiryDate <= BusinessDate`) and allocates across earliest-expiring eligible batches first.
  * Acquires deterministic `WITH (UPDLOCK, ROWLOCK)` locks in ascending `MedicineId -> ExpiryDate -> BatchId` order inside `ReadCommitted` transactions and performs atomic conditional `UPDATE` stock deductions (`AvailableQuantity >= Qty`) to prevent overselling under parallel cashiers.
  * Server-side pricing, configurable `DefaultTaxRatePercent`, `MaxDiscountPercent` enforcement, split payments, due tracking, `Idempotency-Key` replay protection (`SAL-11`), and atomic `SaleReturn` stock restoration & refunds.
* **Financial & Operational Reports:** Dashboard summary, daily/monthly sales, purchase report, Profit/Loss (`NetSalesRevenue - ExactAllocationCOGS`), expiry loss report, inventory valuation, and top-selling medicines.
* **Security & Audit Architecture:** `Admin` / `Manager` / `Cashier` RBAC, least-privilege public registration (`Cashier` only), `HttpOnly` Refresh Token rotation with `FamilyId` reuse detection + Double-Submit CSRF, `SecurityStamp` instant revocation, auth rate limiting (`429`), RFC 9110 `ProblemDetails`, and `AuditLogs`.

---

## 2. Technology Stack

| Layer / Tool | Technology |
| :--- | :--- |
| Framework | ASP.NET Core 9 Web API (`net9.0`) |
| Language | C# 13 |
| Database | Microsoft SQL Server (LocalDB / SQL Server) |
| ORM | Entity Framework Core 9 (`Microsoft.EntityFrameworkCore.SqlServer`) |
| Identity & Auth | ASP.NET Core Identity + JWT Bearer (`9.*`) |
| API Documentation | Swashbuckle.AspNetCore (`10.3.1`, OpenAPI 3.0 + Bearer Auth) |
| Testing | xUnit, `Microsoft.AspNetCore.Mvc.Testing`, EF Core SQLite & SQL Server LocalDB |
| API Client Suite | Postman Collection v2.1 (`postman/`) |

---

## 3. System Architecture

```mermaid
flowchart LR
    Client["Client / Postman / Swagger UI"] --> Errors["ExceptionHandlingMiddleware (RFC 9110 ProblemDetails)"]
    Errors --> RateLimit["RateLimiter (Auth Brute-Force Protection)"]
    RateLimit --> Auth["JWT Bearer + SecurityStamp Validation"]
    Auth --> RBAC["RBAC (Admin · Manager · Cashier) + Cashier Scope"]
    RBAC --> Controllers["13 REST Controllers"]
    Controllers --> Services["Business Services + Explicit Transactions + FEFO Allocator"]
    Services --> DbContext["ApplicationDbContext (EF Core 9)"]
    DbContext --> SqlServer[("SQL Server (PharmacyManagementDb)")]
```

---

## 4. API Endpoint Overview

Base URL (Local HTTPS): `https://localhost:7080/api` (Health check: `GET /health`)

| Module | Controller | Key Routes & Access |
| :--- | :--- | :--- |
| **Auth** | `AuthController` | `POST /api/auth/register`, `login`, `refresh`, `logout`; `GET /api/auth/me` |
| **Admin** | `AdminController` | `GET /api/admin/users`, `users/{id}`, `PUT /api/admin/users/{id}/role`, `PATCH /api/admin/users/{id}/status`, `GET /api/admin/audit-logs` (`Admin`) |
| **Master Data** | `CategoriesController`, `GenericNamesController`, `ManufacturersController`, `UnitsController` | `GET` (`[Authorize]`), `POST`/`PUT`/`DELETE` (`Admin,Manager`) |
| **Medicines** | `MedicinesController` | `GET /api/medicines`, `search`, `{id}`, `{id}/stock`; `POST`/`PUT`/`DELETE` (`Admin,Manager`) |
| **Suppliers & Customers** | `SuppliersController`, `CustomersController` | Suppliers (`Admin,Manager`); Customers & `/customers/{id}/sales` (`Admin,Manager,Cashier` scoped) |
| **Purchases** | `PurchasesController` | `POST /api/purchases`, `GET`, `GET {id}`, `{id}/items`, `POST {id}/receive`, `cancel`, `payments` (`Admin,Manager`) |
| **Inventory** | `InventoryController` | `GET /api/inventory/stock`, `low-stock`, `near-expiry`, `expired`, `batches`, `batches/{id}`; `POST /api/inventory/adjustments`, `GET /api/inventory/transactions` (`Admin,Manager`) |
| **Sales & Returns** | `SalesController` | `POST /api/sales`, `POST {id}/payments` (`Admin,Cashier`); `GET /api/sales`, `{id}`, `{id}/invoice`, `{id}/allocations` (`Cashier` own-scoped); `POST {id}/returns` (`Admin,Manager`) |
| **Reports** | `ReportsController` | `dashboard`, `sales/daily`, `low-stock`, `top-selling` (`[Authorize]`); `sales/monthly`, `purchases`, `profit-loss`, `expiry`, `inventory-valuation` (`Admin,Manager`) |

---

## 5. Local Setup & Running

### Prerequisites

* [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (`9.0.x`)
* SQL Server or SQL Server LocalDB (`MSSQLLocalDB`)

### 1. Configure Secrets (Never commit secrets to `appsettings.json`)

```powershell
cd src/PharmacyManagement.API
dotnet user-secrets set "Jwt:SecretKey" "ReplaceWith_A_Strong_Random_Secret_At_Least_32_Characters_Long!"
dotnet user-secrets set "SeedAdmin:Email" "admin@pharmacy.local"
dotnet user-secrets set "SeedAdmin:Password" "AdminPassword123!"
```

### 2. Apply EF Core Migrations to LocalDB

```powershell
dotnet ef database update --project src/PharmacyManagement.API --startup-project src/PharmacyManagement.API
```

### 3. Run the API & Open Swagger UI

```powershell
dotnet run --project src/PharmacyManagement.API --launch-profile https
```

Swagger UI is available in `Development` at `https://localhost:7080/swagger`.

---

## 6. Automated Testing

Run the full test suite (Unit Tests, `WebApplicationFactory` Integration/RBAC Tests, and real **SQL Server LocalDB** Transaction Rollback & Concurrency Tests against `PharmacyManagement_TestDb`):

```powershell
dotnet test PharmacyManagement.sln --verbosity normal
```

To run only non-SQL-Server tests (e.g., on machines without LocalDB):

```powershell
dotnet test PharmacyManagement.sln --filter "Category!=SqlServer"
```

### Postman Collection

Import [PharmacyManagement.postman_collection.json](postman/PharmacyManagement.postman_collection.json) and [PharmacyManagement.local.postman_environment.json](postman/PharmacyManagement.local.postman_environment.json) into Postman, ensure `adminEmail` / `adminPassword` match your `SeedAdmin` configuration, and execute the Collection Runner sequentially (`01` through `05`).

---

## 7. Documentation

* [PharmacyDocumentation.md](docs/PharmacyDocumentation.md) — Complete Business & System Specification (V1.0)
* [PharmacyRoadmap.md](docs/PharmacyRoadmap.md) — Phase 0 Locked Decisions, Accounting Invariants & Build Roadmap
