using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PharmacyManagement.API.Configuration;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Purchases;
using PharmacyManagement.API.DTOs.Sales;
using PharmacyManagement.API.Enums;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Models;
using PharmacyManagement.API.Services.Implementations;

namespace PharmacyManagement.Tests.SqlServer;

[Collection("SqlServerIntegration")]
[Trait("Category", "SqlServer")]
public sealed class SqlServerTransactionAndConcurrencyTests : IAsyncLifetime
{
    private const string TestConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=PharmacyManagement_TestDb;Trusted_Connection=True;MultipleActiveResultSets=true;Encrypt=True;TrustServerCertificate=True;";

    private readonly IOptions<PharmacyOptions> _pharmacyOptions = Options.Create(new PharmacyOptions
    {
        DefaultTaxRatePercent = 0m,
        MaxDiscountPercent = 20m,
        NearExpiryThresholdDays = 90,
        AllowSaleOnExpiryDate = false,
        BusinessTimeZoneId = "UTC"
    });

    public async Task InitializeAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
        await ResetDatabaseAsync(db);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task PurchaseToStockToSaleToProfit_SqlServer_MaintainsExactStockAndFinancialConsistency()
    {
        await using var setupDb = CreateDbContext();
        await ResetDatabaseAsync(setupDb);
        var (managerId, cashierId, supplierId, medicineId) = await SeedPrerequisitesAsync(setupDb, reorderLevel: 20);

        // 1. Purchase 100 units @ 10.00 (0 free), sellingPrice = 15.00
        var purchaseService = CreatePurchaseService(setupDb);
        var draft = await purchaseService.CreatePurchaseAsync(
            new CreatePurchaseRequest(
                supplierId,
                "SUP-E2E-01",
                DateTime.UtcNow,
                0m,
                0m,
                [new CreatePurchaseItemRequest(medicineId, "BATCH-E2E-1", 100, 0, 10.00m, 15.00m, new DateOnly(2026, 10, 1), new DateOnly(2028, 1, 1))]),
            managerId,
            CancellationToken.None);

        var receiveResult = await purchaseService.ReceivePurchaseAsync(draft.Id, null, managerId, CancellationToken.None);
        Assert.Equal(100, receiveResult.TotalReceivedQuantity);

        // 2. Sell 15 units with discount 10.00 -> SubTotal 225, GrandTotal 215, COGS 150, GrossProfit 65
        await using var saleDb = CreateDbContext();
        var saleService = CreateSaleService(saleDb);
        var saleOutcome = await saleService.CreateSaleAsync(
            new CreateSaleRequest(
                null,
                10.00m,
                [new CreateSaleItemRequest(medicineId, 15)],
                [new CreateSalePaymentRequest(PaymentMethod.Cash, 215.00m)]),
            "E2E-KEY-1",
            cashierId,
            CancellationToken.None);

        Assert.Equal(225.00m, saleOutcome.Sale.SubTotal);
        Assert.Equal(215.00m, saleOutcome.Sale.GrandTotal);

        // 3. Verify Batch Stock = 85 and StockTransactions ledger entries
        await using var verifyDb = CreateDbContext();
        var batch = await verifyDb.Batches.AsNoTracking().SingleAsync(b => b.MedicineId == medicineId);
        Assert.Equal(85, batch.AvailableQuantity);

        var ledger = await verifyDb.StockTransactions
            .AsNoTracking()
            .Where(st => st.BatchId == batch.Id)
            .OrderBy(st => st.Id)
            .ToListAsync();
        Assert.Equal(2, ledger.Count);
        Assert.Equal(StockTransactionType.PurchaseIn, ledger[0].TransactionType);
        Assert.Equal(100, ledger[0].BalanceAfter);
        Assert.Equal(StockTransactionType.SaleOut, ledger[1].TransactionType);
        Assert.Equal(85, ledger[1].BalanceAfter);

        // 4. Verify Profit/Loss report
        var reportService = new ReportService(
            verifyDb,
            new InventoryService(verifyDb, new NoOpAuditLogService(), _pharmacyOptions, TimeProvider.System),
            _pharmacyOptions,
            TimeProvider.System);
        var pl = await reportService.GetProfitLossAsync(null, null, CancellationToken.None);
        Assert.Equal(215.00m, pl.NetSalesRevenue);
        Assert.Equal(150.00m, pl.CostOfGoodsSold);
        Assert.Equal(65.00m, pl.GrossProfit);
    }

    [Fact]
    public async Task CreateSale_WhenDatabaseFailureOccursMidTransaction_RollsBackStockAndSaleCompletely()
    {
        await using var setupDb = CreateDbContext();
        await ResetDatabaseAsync(setupDb);
        var (managerId, cashierId, supplierId, medicineId) = await SeedPrerequisitesAsync(setupDb);

        var purchaseService = CreatePurchaseService(setupDb);
        var draft = await purchaseService.CreatePurchaseAsync(
            new CreatePurchaseRequest(
                supplierId,
                "SUP-RB-01",
                DateTime.UtcNow,
                0m,
                0m,
                [new CreatePurchaseItemRequest(medicineId, "BATCH-RB-1", 50, 0, 10.00m, 15.00m, new DateOnly(2026, 10, 1), new DateOnly(2028, 1, 1))]),
            managerId,
            CancellationToken.None);
        await purchaseService.ReceivePurchaseAsync(draft.Id, null, managerId, CancellationToken.None);

        // Inject a mid-transaction SQL failure right when StockTransactions INSERT runs (after Batches UPDATE & Sales INSERT).
        var interceptor = new FailOnStockTransactionInsertInterceptor();
        await using var failingDb = CreateDbContext(interceptor);
        var failingSaleService = CreateSaleService(failingDb);

        var dbEx = await Assert.ThrowsAsync<DbUpdateException>(() =>
            failingSaleService.CreateSaleAsync(
                new CreateSaleRequest(null, 0m, [new CreateSaleItemRequest(medicineId, 12)]),
                null,
                cashierId,
                CancellationToken.None));
        Assert.IsType<InvalidOperationException>(dbEx.InnerException);

        // Verify complete rollback on SQL Server: stock remains 50, zero Sales/SaleItems/SaleOut rows exist.
        await using var verifyDb = CreateDbContext();
        var batch = await verifyDb.Batches.AsNoTracking().SingleAsync(b => b.MedicineId == medicineId);
        Assert.Equal(50, batch.AvailableQuantity);
        Assert.Equal(0, await verifyDb.Sales.CountAsync());
        Assert.Equal(0, await verifyDb.SaleItems.CountAsync());
        Assert.Equal(0, await verifyDb.StockTransactions.CountAsync(st => st.TransactionType == StockTransactionType.SaleOut));
    }

    [Fact]
    public async Task ConcurrentSales_SameBatchWith10Units_CashierA8AndCashierB7_PreventsOverselling()
    {
        await using var setupDb = CreateDbContext();
        await ResetDatabaseAsync(setupDb);
        var (managerId, cashierAId, supplierId, medicineId) = await SeedPrerequisitesAsync(setupDb);
        var cashierBId = await CreateUserAsync(setupDb, "cashier.b@test.local", "Cashier B");

        var purchaseService = CreatePurchaseService(setupDb);
        var draft = await purchaseService.CreatePurchaseAsync(
            new CreatePurchaseRequest(
                supplierId,
                "SUP-CONC-01",
                DateTime.UtcNow,
                0m,
                0m,
                [new CreatePurchaseItemRequest(medicineId, "BATCH-CONC-1", 10, 0, 10.00m, 15.00m, new DateOnly(2026, 10, 1), new DateOnly(2028, 1, 1))]),
            managerId,
            CancellationToken.None);
        await purchaseService.ReceivePurchaseAsync(draft.Id, null, managerId, CancellationToken.None);

        var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<Exception?> RunCashierSaleAsync(string userId, int qty)
        {
            await using var db = CreateDbContext();
            var saleService = CreateSaleService(db);
            await startGate.Task;
            try
            {
                await saleService.CreateSaleAsync(
                    new CreateSaleRequest(null, 0m, [new CreateSaleItemRequest(medicineId, qty)]),
                    null,
                    userId,
                    CancellationToken.None);
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        var taskA = Task.Run(() => RunCashierSaleAsync(cashierAId, 8));
        var taskB = Task.Run(() => RunCashierSaleAsync(cashierBId, 7));

        startGate.SetResult();
        var results = await Task.WhenAll(taskA, taskB);

        var successes = results.Count(r => r is null);
        var conflicts = results.Count(r => r is ConflictException);

        Assert.Equal(1, successes);
        Assert.Equal(1, conflicts);

        await using var verifyDb = CreateDbContext();
        var batch = await verifyDb.Batches.AsNoTracking().SingleAsync(b => b.MedicineId == medicineId);
        Assert.True(batch.AvailableQuantity is 2 or 3);

        var totalSoldOut = await verifyDb.StockTransactions
            .AsNoTracking()
            .Where(st => st.BatchId == batch.Id && st.TransactionType == StockTransactionType.SaleOut)
            .SumAsync(st => st.QuantityOut);
        Assert.Equal(10 - batch.AvailableQuantity, totalSoldOut);
        Assert.Equal(1, await verifyDb.Sales.CountAsync());
    }

    [Fact]
    public async Task ConcurrentPurchaseReceive_OnlyOneSucceedsAndCreatesOneBatch()
    {
        await using var setupDb = CreateDbContext();
        await ResetDatabaseAsync(setupDb);
        var (managerId, _, supplierId, medicineId) = await SeedPrerequisitesAsync(setupDb);

        var purchaseService = CreatePurchaseService(setupDb);
        var draft = await purchaseService.CreatePurchaseAsync(
            new CreatePurchaseRequest(
                supplierId,
                "SUP-DBL-RECV",
                DateTime.UtcNow,
                0m,
                0m,
                [new CreatePurchaseItemRequest(medicineId, "BATCH-ONCE", 25, 5, 10.00m, 14.00m, new DateOnly(2026, 10, 1), new DateOnly(2028, 1, 1))]),
            managerId,
            CancellationToken.None);

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<Exception?> ReceiveAsync()
        {
            await using var db = CreateDbContext();
            var svc = CreatePurchaseService(db);
            await gate.Task;
            try
            {
                await svc.ReceivePurchaseAsync(draft.Id, null, managerId, CancellationToken.None);
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        var t1 = Task.Run(ReceiveAsync);
        var t2 = Task.Run(ReceiveAsync);
        gate.SetResult();
        var outcomes = await Task.WhenAll(t1, t2);

        Assert.Equal(1, outcomes.Count(x => x is null));
        Assert.Equal(1, outcomes.Count(x => x is ConflictException));

        await using var verifyDb = CreateDbContext();
        var batches = await verifyDb.Batches.AsNoTracking().Where(b => b.MedicineId == medicineId).ToListAsync();
        Assert.Single(batches);
        Assert.Equal(30, batches[0].AvailableQuantity);
        Assert.Equal(8.3333m, batches[0].PurchasePrice); // (25 * 10) / 30 = 8.3333
    }

    private static ApplicationDbContext CreateDbContext(params IInterceptor[] interceptors)
    {
        var builder = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(TestConnectionString);

        if (interceptors.Length > 0)
        {
            builder.AddInterceptors(interceptors);
        }

        return new ApplicationDbContext(builder.Options);
    }

    private PurchaseService CreatePurchaseService(ApplicationDbContext db)
        => new(db, new NoOpAuditLogService(), TimeProvider.System);

    private SaleService CreateSaleService(ApplicationDbContext db)
        => new(db, new NoOpAuditLogService(), _pharmacyOptions, TimeProvider.System);

    private static async Task ResetDatabaseAsync(ApplicationDbContext db)
    {
        await db.AuditLogs.ExecuteDeleteAsync();
        await db.StockTransactions.ExecuteDeleteAsync();
        await db.Payments.ExecuteDeleteAsync();
        await db.SaleReturnItems.ExecuteDeleteAsync();
        await db.SaleReturns.ExecuteDeleteAsync();
        await db.SaleItemBatchAllocations.ExecuteDeleteAsync();
        await db.SaleItems.ExecuteDeleteAsync();
        await db.Sales.ExecuteDeleteAsync();
        await db.Batches.ExecuteDeleteAsync();
        await db.PurchaseItems.ExecuteDeleteAsync();
        await db.Purchases.ExecuteDeleteAsync();
        await db.Medicines.ExecuteDeleteAsync();
        await db.Categories.ExecuteDeleteAsync();
        await db.GenericNames.ExecuteDeleteAsync();
        await db.Manufacturers.ExecuteDeleteAsync();
        await db.Units.ExecuteDeleteAsync();
        await db.Suppliers.ExecuteDeleteAsync();
        await db.Customers.ExecuteDeleteAsync();
        await db.RefreshTokens.ExecuteDeleteAsync();
        await db.Users.ExecuteDeleteAsync();
    }

    private static async Task<(string ManagerId, string CashierId, int SupplierId, int MedicineId)> SeedPrerequisitesAsync(
        ApplicationDbContext db,
        int reorderLevel = 10)
    {
        var managerId = await CreateUserAsync(db, "manager@test.local", "Manager");
        var cashierId = await CreateUserAsync(db, "cashier.a@test.local", "Cashier A");

        var category = new Category { Name = "Antibiotics", CreatedAt = DateTime.UtcNow };
        var generic = new GenericName { Name = "Azithromycin", CreatedAt = DateTime.UtcNow };
        var manufacturer = new Manufacturer { Name = "Incepta", CreatedAt = DateTime.UtcNow };
        var unit = new Unit { Name = "Tablet", Abbreviation = "TAB", CreatedAt = DateTime.UtcNow };
        var supplier = new Supplier { Name = "MedSupply Co", Phone = "+8801700000001", CreatedAt = DateTime.UtcNow };

        db.Categories.Add(category);
        db.GenericNames.Add(generic);
        db.Manufacturers.Add(manufacturer);
        db.Units.Add(unit);
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync();

        var medicine = new Medicine
        {
            Name = "Azithromycin 500mg",
            Sku = "SQL-AZI-500",
            CategoryId = category.Id,
            GenericNameId = generic.Id,
            ManufacturerId = manufacturer.Id,
            UnitId = unit.Id,
            ReorderLevel = reorderLevel,
            CreatedAt = DateTime.UtcNow
        };
        db.Medicines.Add(medicine);
        await db.SaveChangesAsync();

        return (managerId, cashierId, supplier.Id, medicine.Id);
    }

    private static async Task<string> CreateUserAsync(ApplicationDbContext db, string email, string fullName)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = fullName,
            IsActive = true,
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    private sealed class NoOpAuditLogService : API.Services.Interfaces.IAuditLogService
    {
        public Task LogAsync(
            string? userId,
            string action,
            string entityName,
            string entityId,
            string? details = null,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class FailOnStockTransactionInsertInterceptor : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO [StockTransactions]", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Simulated mid-transaction failure while writing StockTransactions.");
            }

            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO [StockTransactions]", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Simulated mid-transaction failure while writing StockTransactions.");
            }

            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
