# Pharmacy Inventory & Sales API — Portfolio-Grade Project Roadmap

**Reference Specification:** `PharmacyDocumentation.md` (V1.0)  
**Target Repository:** `pharmacy-inventory-sales-api` (Standalone project at `D:\learn-API\pharmacy-inventory-sales`)  
**Portfolio Purpose:** Intermediate-to-Advanced business-logic backend sample for Fiverr **"ASP.NET Core REST API Development"** gig (Batch Inventory, FEFO Allocation, Atomic POS Sales, Concurrency Control, Stock Ledger, Financial Reporting)

---

## 1. Strategic Context & Architecture Alignment

`PharmacyDocumentation.md` defines a business-critical V1.0 specification built on ASP.NET Core 9, Entity Framework Core 9, SQL Server, ASP.NET Core Identity, JWT Bearer Authentication, and Role-Based Access Control (RBAC).

Continuing the engineering standard established in Project-01 (`BlogManagement`) and Project-02 (`TaskManagement`), this roadmap resolves Phase 0 specification contradictions and accounting/concurrency blind spots before writing domain code:

1. **Standalone Isolation:** Built in its own Git repository (`D:\learn-API\pharmacy-inventory-sales`) using `src/`, `tests/`, `docs/`, and `postman/` layout, completely independent from `BlogManagement` and `TaskManagement`.
2. **Error & Security Baseline Reused from Project-02:** RFC 9110 `ProblemDetails` middleware (`400`, `401`, `403`, `404`, `409`, `422`, `429`, `500`), `JwtBearerEvents` with `SecurityStamp` instant revocation, SHA-256 hashed Refresh Tokens with `FamilyId` reuse detection, `HttpOnly`/`SameSite=Strict` cookies + Double-Submit CSRF protection, and anti-enumeration login ordering.
3. **Accounting & Stock Invariants First:** Server-side financial calculations (`decimal`), `FreeQuantity` effective unit costing, FEFO batch allocations with cost/price snapshots, immutable `StockTransactions` ledger, and atomic database transactions.
4. **Dual Verification Strategy:** Fast SQLite `WebApplicationFactory` integration tests for HTTP/Auth/RBAC/CSRF/Validation **plus** dedicated SQL Server LocalDB (`MSSQLLocalDB`) integration & concurrency tests to verify real SQL Server row locking, transactions, rollback, and zero-overselling invariants.

---

## 2. Phase 0 — Specification Gaps, Accounting Rules & Environment Alignment (Locked Decisions)

| Area | Gap / Contradiction in `PharmacyDocumentation.md` | Locked Resolution & Rationale |
| :--- | :--- | :--- |
| **Standalone Layout & Naming** | Section 16 places `PharmacyManagement.API` at repo root (`PharmacyManagement/`), whereas Section 23 names the GitHub repo `pharmacy-inventory-sales-api` and Project-01/02 use `src/` + `tests/`. | Keep `D:\learn-API\pharmacy-inventory-sales` as Git root (`PharmacyManagement.sln`), with `src/PharmacyManagement.API`, `tests/PharmacyManagement.Tests`, `docs/`, and `postman/`. |
| **Multi-Batch FEFO Selling Price (`5.8`, `5.9`, `11.4`)** | `Batches` stores per-batch `SellingPrice`, while `SaleItem` has only a single `UnitPrice` and `SaleItemBatchAllocation` lacks `UnitPrice`. Multi-batch allocation across different selling prices would cause rounding/total distortion. | Add `UnitPrice` (`decimal(18,2)`) to `SaleItemBatchAllocation` alongside `UnitCost` (`decimal(18,4)`). `SaleItem.LineTotal` is calculated from exact `SUM(alloc.Quantity * alloc.UnitPrice) - LineDiscount`; `SaleItem.UnitPrice` and `UnitCost` store exact values (or weighted averages when split across differently priced batches). |
| **`FreeQuantity` Bonus Stock Costing (`11.2`, `11.3`)** | Receiving `Quantity = 100`, `FreeQuantity = 10`, `UnitCost = 10.00` creates a batch with `InitialQuantity = 110`. Keeping `Batch.PurchasePrice = 10.00` inflates Inventory Valuation (`1100`) and COGS above actual cost (`1000`). | Compute effective unit cost on batch creation: `(Quantity * UnitCost) / (Quantity + FreeQuantity)` rounded to 4 decimals (`decimal(18,4)`). `Batch.InitialQuantity` and `AvailableQuantity` both receive `Quantity + FreeQuantity`, keeping inventory valuation reconciled with actual purchase cost. |
| **`SaleStatus` vs `PaymentStatus` (`5.7`, `11.4`, `13`)** | Section 13 advises separating Sale Status and Payment Status and Section 16 lists both enums, yet Section 5.7 `Sales` has only `Status` and Section 11.4 returns `"status": "PartiallyPaid"`. | Add `PaymentStatus` (`Unpaid`, `PartiallyPaid`, `Paid`, `Refunded`) as a dedicated column on `Sales` alongside `SaleStatus` (`Completed`, `Cancelled`, `PartiallyReturned`, `Returned`). `SaleResponse` returns both `status` and `paymentStatus`. |
| **Missing Section 5 Entity Schemas** | Section 5.1 lists 19 tables, but omits property schemas for `Categories`, `GenericNames`, `Manufacturers`, `Units`, `Customers`, `Payments`, `AuditLogs`, and omits `RefreshTokens`, `SaleReturns`, `SaleReturnItems`. | Define complete Fluent EF configurations upfront for all Master Data tables, `Customer`, `Payment` (with `SaleId`/`PurchaseId` + `PaymentDirection`), `SaleReturn`, `SaleReturnItem`, `AuditLog`, and `RefreshToken` (with `FamilyId`). |
| **GRN, `SAL-11` Idempotency & Returns Tracking** | GRN is required in `3.2`/`22`, `SAL-11` forbids duplicate sale requests, and `10.7` includes `POST /sales/{id}/returns`, but `Purchases`, `Sales`, and `SaleItems` lack supporting columns. | Add `GrnNumber` (unique filtered index), `ReceivedAt`, `ReceivedBy`, `CancelledAt`, `CancelledBy`, `CancellationReason` to `Purchase`; add `IdempotencyKey` (nullable unique filtered index scoped to `CreatedBy`) + `TaxRatePercent` to `Sale`; add `ReturnedQuantity` to `SaleItem` and `SaleItemBatchAllocation`; add `Reason` to `StockTransaction`. |
| **Tax, Discount & Overpayment Rules (`8.4`, `SAL-06`, `SAL-07`)** | `CreateSaleRequest` omits `TaxAmount` (server-calculated) and `PharmacyDocumentation.md` leaves tax rate & max discount limits unspecified. | Introduce `PharmacyOptions` (`TaxRatePercent`, `MaxDiscountPercent`, `NearExpiryThresholdDays`, `AllowSaleOnExpiryDate = false`) validated on startup. Reject duplicate `MedicineId` lines in `CreateSaleRequest`, reject discounts exceeding policy (`422`), and reject payments exceeding `GrandTotal` (`422`). |
| **Master Data Controllers (`3.1`, `10.3`)** | Section 10.3 omits `/units` and Section 16 omits `GenericNamesController`, `ManufacturersController`, `UnitsController`. | Expose dedicated REST controllers for `Categories`, `GenericNames`, `Manufacturers`, and `Units` (`GET`/`POST`/`PUT`/`DELETE` deactivate) so all `Medicine` FKs are API-manageable. |
| **Expiry Date Boundary (`7.2`)** | Section 7.2 uses `ExpiryDate > @BusinessDate` against `DateOnly` expiry dates. | Standardize on configured business timezone (`Pharmacy:BusinessTimeZoneId`, default `UTC`) converting current timestamp to `DateOnly businessDate`; batches with `ExpiryDate <= businessDate` are expired (`AllowSaleOnExpiryDate = false`) and excluded from FEFO allocation (`422` / `409` when only expired stock exists). |
| **FEFO Concurrency & SQL Server Tests (`9.3`, `20.5`)** | Atomic `UPDATE` + row locking (`UPDLOCK, ROWLOCK`) + `rowversion` cannot be meaningfully verified with EF InMemory or SQLite alone. | Add `byte[] RowVersion` (`IsRowVersion()`) to `Batch`. Inside `SaleService.CreateSaleAsync`, open `ReadCommitted` transaction, issue `WITH (UPDLOCK, ROWLOCK)` ordered by `MedicineId ASC, ExpiryDate ASC, Id ASC` when on SQL Server, and execute atomic conditional `UPDATE ... WHERE Id = @Id AND AvailableQuantity >= @Qty AND ExpiryDate > @BusinessDate` verifying 1 affected row. Verify both via SQLite `WebApplicationFactory` tests AND SQL Server LocalDB concurrency/rollback tests (`[Trait("Category", "SqlServer")]`). |
| **RBAC, Registration & Data Access (`14.2`, `14.3`)** | Roles are `Admin`, `Manager`, `Cashier`. Section 10.1 exposes `/auth/register`, and Section 14.2 restricts Cashiers to own/allowed sales and limited inventory/reports. | Public `/api/auth/register` strictly assigns the lowest-privilege `Cashier` role (never `Admin` or `Manager`); `Admin` promotes/changes roles via `/api/admin/users/{id}/role`. Enforce Cashier isolation on `GET /api/sales`, `GET /api/sales/{id}`, `invoice`, `allocations`, and `POST /api/sales/{id}/payments` (`CreatedBy == currentUserId`). |
| **HTTP Error Semantics (`19`)** | Section 19 requires distinct semantic codes (`400`, `409`, `422`) rather than one generic error code. | Map validation errors to `400`, missing entities to `404`, duplicate SKU/invoice/batch, invalid state transitions, or insufficient stock to `409 Conflict`, and business-rule/policy violations (expired stock, discount cap, overpayment, return > sold) to `422 Unprocessable Entity` via `ProblemDetails`. |
| **Local SQL Server & `dotnet-ef` Alignment** | Machine runs `.NET 9.0.321`, SQL Server LocalDB (`MSSQLLocalDB`), and global `dotnet-ef` `10.0.3`. | Configure `(localdb)\MSSQLLocalDB;Database=PharmacyManagementDb;...` in `appsettings.Development.json` (empty placeholder in `appsettings.json`). Use `Swashbuckle.AspNetCore` `10.3.1` exclusively and verify `dotnet-ef` compatibility in Commit 2. |

---

## 3. Target Standalone Repository Structure

```text
pharmacy-inventory-sales/                    (Git root: pharmacy-inventory-sales-api)
├── .gitignore
├── LICENSE
├── README.md
├── PharmacyManagement.sln
├── docs/
│   ├── PharmacyDocumentation.md
│   └── PharmacyRoadmap.md
├── postman/
│   ├── PharmacyManagement.postman_collection.json
│   └── PharmacyManagement.local.postman_environment.json
├── src/
│   └── PharmacyManagement.API/
│       ├── Configuration/
│       │   ├── JwtOptions.cs
│       │   ├── PharmacyOptions.cs
│       │   ├── RateLimitingOptions.cs
│       │   └── SeedAdminOptions.cs
│       ├── Configurations/                  (IEntityTypeConfiguration<T> classes)
│       ├── Controllers/
│       │   ├── AdminController.cs
│       │   ├── AuthController.cs
│       │   ├── CategoriesController.cs
│       │   ├── CustomersController.cs
│       │   ├── GenericNamesController.cs
│       │   ├── InventoryController.cs
│       │   ├── ManufacturersController.cs
│       │   ├── MedicinesController.cs
│       │   ├── PurchasesController.cs
│       │   ├── ReportsController.cs
│       │   ├── SalesController.cs
│       │   ├── SuppliersController.cs
│       │   └── UnitsController.cs
│       ├── Data/
│       │   ├── ApplicationDbContext.cs
│       │   └── DbSeeder.cs
│       ├── DTOs/
│       │   ├── Admin/
│       │   ├── Auth/
│       │   ├── Common/
│       │   ├── Customers/
│       │   ├── Inventory/
│       │   ├── MasterData/
│       │   ├── Medicines/
│       │   ├── Purchases/
│       │   ├── Reports/
│       │   ├── Sales/
│       │   └── Suppliers/
│       ├── Enums/
│       │   ├── PaymentDirection.cs
│       │   ├── PaymentMethod.cs
│       │   ├── PaymentStatus.cs
│       │   ├── PurchaseStatus.cs
│       │   ├── SaleStatus.cs
│       │   └── StockTransactionType.cs
│       ├── Exceptions/
│       ├── Extensions/
│       ├── Helpers/
│       ├── Middleware/
│       ├── Migrations/
│       ├── Models/
│       ├── Services/
│       │   ├── Interfaces/
│       │   └── Implementations/
│       ├── Properties/launchSettings.json
│       ├── appsettings.Development.json
│       ├── appsettings.json
│       ├── Program.cs
│       └── PharmacyManagement.API.csproj
└── tests/
    └── PharmacyManagement.Tests/
        ├── Integration/
        ├── Middleware/
        ├── Services/
        ├── SqlServer/
        ├── TestHelpers/
        └── PharmacyManagement.Tests.csproj
```

---

## 4. Phased Build & Commit Plan (Mapped to 30 Sessions)

1. **Commit 1 (`chore` — Sessions 01):** Initialize standalone Git repository, `.gitignore`, `LICENSE`, `PharmacyManagement.sln`, `docs/` (`PharmacyDocumentation.md` + `PharmacyRoadmap.md`), NuGet packages, `appsettings` hygiene, `/health` endpoint, and Swagger setup.
2. **Commit 2 (`feat(data)` — Sessions 02, 09, 13, 14, 18):** Implement all Enums, Domain Entities (`ApplicationUser`, `RefreshToken`, Master Data, `Supplier`, `Purchase`, `PurchaseItem`, `Batch` with `RowVersion`, `Customer`, `Sale`, `SaleItem`, `SaleItemBatchAllocation`, `SaleReturn`, `SaleReturnItem`, `Payment`, `StockTransaction`, `AuditLog`), Fluent EF configurations & composite indexes, `ApplicationDbContext`, `DbSeeder`, and verified SQL Server LocalDB `InitialCreate` migration.
3. **Commit 3 (`feat(auth)` — Sessions 03, 04, 28):** Implement RFC 9110 `ProblemDetails` global error middleware (`400`/`401`/`403`/`404`/`409`/`422`/`429`/`500`), typed Options (`JwtOptions`, `RateLimitingOptions`, `SeedAdminOptions`, `PharmacyOptions`), `JwtTokenService`, `AuthService`, `AdminService`, `AuditLogService`, `HttpOnly` + Double-Submit CSRF cookies, Auth Rate Limiting, `AuthController`, and `AdminController`.
4. **Commit 4 (`feat(catalog)` — Sessions 05, 06, 07, 08, 24):** Implement Master Data (`Category`, `GenericName`, `Manufacturer`, `Unit`), `Medicine` (unique SKU/Barcode, `MED-06` transaction history delete guard, search, stock summary), `Supplier`, and `Customer` Services & Controllers.
5. **Commit 5 (`feat(purchase-inventory)` — Sessions 10, 11, 12, 15, 16):** Implement `PurchaseService` & `PurchasesController` (Draft creation, server-side calculations, atomic `Receive` with GRN + `FreeQuantity` effective unit cost + `Batch` creation + `PurchaseIn` stock ledger, Cancel Draft) and `InventoryService` & `InventoryController` (current stock, low stock, near-expiry, expired stock, batch details, stock adjustment / expiry write-off with `Reason` + `RowVersion` + immutable `StockTransactions` ledger).
6. **Commit 6 (`feat(sales-returns)` — Sessions 17, 19, 20, 21, 22, 23, 25):** Implement `SaleService` & `SalesController` (FEFO batch selection, SQL Server `UPDLOCK, ROWLOCK` + atomic conditional `UPDATE` stock deduction, `Idempotency-Key` duplicate prevention `SAL-11`, server-side pricing/discount/tax/payment/due calculation, Cashier own-sale isolation, additional payments, invoice/allocation details, and atomic `SaleReturn` restoring batch stock + ledger + refund).
7. **Commit 7 (`feat(reports)` — Sessions 26, 27):** Implement `ReportService` & `ReportsController` (Dashboard summary, Daily & Monthly sales, Purchase report, Profit/Loss with exact allocation COGS net of returns, Low Stock, Expiry, Inventory Valuation, Top-Selling Medicines) using `AsNoTracking()` and DB-level aggregations.
8. **Commit 8 (`test` — Session 29):** Implement comprehensive automated Unit Tests, `WebApplicationFactory` Integration & Security Tests (RBAC, Cashier isolation, CSRF, Token Reuse, Rate Limiting), and SQL Server LocalDB Integration & Concurrency Tests (`Purchase -> Stock -> Sale -> Return -> Profit`, `SAL-T09` rollback, `SAL-T10` parallel cashier overselling protection).
9. **Commit 9 (`docs` — Session 30):** Add Postman Collection + Local Environment covering all modules with test assertions, and portfolio-ready `README.md`.
