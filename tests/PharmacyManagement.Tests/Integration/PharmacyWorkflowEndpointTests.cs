using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Admin;
using PharmacyManagement.API.DTOs.Customers;
using PharmacyManagement.API.DTOs.Inventory;
using PharmacyManagement.API.DTOs.MasterData;
using PharmacyManagement.API.DTOs.Medicines;
using PharmacyManagement.API.DTOs.Purchases;
using PharmacyManagement.API.DTOs.Reports;
using PharmacyManagement.API.DTOs.Sales;
using PharmacyManagement.API.DTOs.Suppliers;
using PharmacyManagement.API.Enums;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Models;

namespace PharmacyManagement.Tests.Integration;

public sealed class PharmacyWorkflowEndpointTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task EndToEnd_Catalog_Purchase_Inventory_FEFO_Sales_Return_And_Reports_WorkWithRbacIsolation()
    {
        using var adminClient = factory.CreateCookieClient();
        await CustomWebApplicationFactory.LoginAsync(
            adminClient,
            CustomWebApplicationFactory.SeedAdminEmail,
            CustomWebApplicationFactory.SeedAdminPassword);

        // Create Manager and two Cashiers
        using var managerClient = factory.CreateCookieClient();
        var managerEmail = $"mgr.{Guid.NewGuid():N}@pharmacy.local";
        var (mgrAuth, _, _) = await CustomWebApplicationFactory.RegisterAndLoginAsync(managerClient, "Store Manager", managerEmail);
        var roleRes = await adminClient.PutAsJsonAsync(
            $"/api/admin/users/{mgrAuth.User.Id}/role",
            new ChangeUserRoleRequest(RoleNames.Manager));
        Assert.Equal(HttpStatusCode.NoContent, roleRes.StatusCode);
        await CustomWebApplicationFactory.LoginAsync(managerClient, managerEmail, "Password123!");

        using var cashierAClient = factory.CreateCookieClient();
        await CustomWebApplicationFactory.RegisterAndLoginAsync(
            cashierAClient,
            "Cashier One",
            $"cashier1.{Guid.NewGuid():N}@pharmacy.local");

        using var cashierBClient = factory.CreateCookieClient();
        await CustomWebApplicationFactory.RegisterAndLoginAsync(
            cashierBClient,
            "Cashier Two",
            $"cashier2.{Guid.NewGuid():N}@pharmacy.local");

        // RBAC check: Cashier cannot create categories, suppliers, or purchases (403 Forbidden)
        var cashierCatTry = await cashierAClient.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest($"Forbidden-{Guid.NewGuid():N}"[..20], null));
        Assert.Equal(HttpStatusCode.Forbidden, cashierCatTry.StatusCode);

        // Manager creates Master Data (MED-T01..T05)
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var catRes = await managerClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"Analgesic-{suffix}", "Pain relief"));
        Assert.Equal(HttpStatusCode.Created, catRes.StatusCode);
        var category = (await catRes.Content.ReadFromJsonAsync<CategoryResponse>(CustomWebApplicationFactory.TestJsonOptions))!;

        var genRes = await managerClient.PostAsJsonAsync("/api/generic-names", new CreateGenericNameRequest($"Paracetamol-{suffix}", null));
        Assert.Equal(HttpStatusCode.Created, genRes.StatusCode);
        var generic = (await genRes.Content.ReadFromJsonAsync<GenericNameResponse>(CustomWebApplicationFactory.TestJsonOptions))!;

        var mfgRes = await managerClient.PostAsJsonAsync("/api/manufacturers", new CreateManufacturerRequest($"SquarePharma-{suffix}", "BD", null));
        Assert.Equal(HttpStatusCode.Created, mfgRes.StatusCode);
        var manufacturer = (await mfgRes.Content.ReadFromJsonAsync<ManufacturerResponse>(CustomWebApplicationFactory.TestJsonOptions))!;

        var unitRes = await managerClient.PostAsJsonAsync("/api/units", new CreateUnitRequest($"Tablet-{suffix}", $"TAB-{suffix[..4]}"));
        Assert.Equal(HttpStatusCode.Created, unitRes.StatusCode);
        var unit = (await unitRes.Content.ReadFromJsonAsync<UnitResponse>(CustomWebApplicationFactory.TestJsonOptions))!;

        var medReq = new CreateMedicineRequest(
            $"Napa 500mg {suffix}",
            $"SKU-{suffix}",
            category.Id,
            generic.Id,
            manufacturer.Id,
            unit.Id,
            $"BAR-{suffix}",
            ReorderLevel: 20);
        var medRes = await managerClient.PostAsJsonAsync("/api/medicines", medReq);
        Assert.Equal(HttpStatusCode.Created, medRes.StatusCode);
        var medicine = (await medRes.Content.ReadFromJsonAsync<MedicineResponse>(CustomWebApplicationFactory.TestJsonOptions))!;

        // MED-T02: Duplicate SKU -> 409 Conflict
        var dupSkuRes = await managerClient.PostAsJsonAsync("/api/medicines", medReq with { Name = "Other", Barcode = null });
        Assert.Equal(HttpStatusCode.Conflict, dupSkuRes.StatusCode);

        // MED-T04: Invalid Category -> 400 Bad Request
        var badCatRes = await managerClient.PostAsJsonAsync("/api/medicines", medReq with { CategoryId = 999999, Sku = $"BAD-{suffix}", Barcode = null });
        Assert.Equal(HttpStatusCode.BadRequest, badCatRes.StatusCode);

        // Supplier + Customer
        var supRes = await managerClient.PostAsJsonAsync("/api/suppliers", new CreateSupplierRequest($"Supplier-{suffix}", "Ali", $"+88017{suffix[..6]}", null, "Dhaka"));
        Assert.Equal(HttpStatusCode.Created, supRes.StatusCode);
        var supplier = (await supRes.Content.ReadFromJsonAsync<SupplierResponse>(CustomWebApplicationFactory.TestJsonOptions))!;

        var custRes = await cashierAClient.PostAsJsonAsync("/api/customers", new CreateCustomerRequest($"Customer-{suffix}", $"+88018{suffix[..6]}", null, null));
        Assert.Equal(HttpStatusCode.Created, custRes.StatusCode);
        var customer = (await custRes.Content.ReadFromJsonAsync<CustomerResponse>(CustomWebApplicationFactory.TestJsonOptions))!;

        // PUR-T02: Invalid Supplier -> 400
        var badPurchaseRes = await managerClient.PostAsJsonAsync(
            "/api/purchases",
            new CreatePurchaseRequest(
                999999,
                "INV-BAD",
                DateTime.UtcNow,
                0m,
                0m,
                [new CreatePurchaseItemRequest(medicine.Id, "B1", 10, 0, 5m, 8m, new DateOnly(2026, 10, 1), new DateOnly(2028, 1, 1))]));
        Assert.Equal(HttpStatusCode.BadRequest, badPurchaseRes.StatusCode);

        // PUR-T01: Create Draft Purchase (Stock remains 0 until Receive!)
        var draftPurRes = await managerClient.PostAsJsonAsync(
            "/api/purchases",
            new CreatePurchaseRequest(
                supplier.Id,
                $"SUP-{suffix}",
                DateTime.UtcNow,
                DiscountAmount: 50m,
                TaxAmount: 0m,
                Items:
                [
                    // Batch-Later expires 2028-06-30 (10 paid + 0 free @ cost 8.00, sell 15.00)
                    new CreatePurchaseItemRequest(medicine.Id, $"BATCH-LATER-{suffix}", 20, 0, 8.00m, 15.00m, new DateOnly(2026, 10, 1), new DateOnly(2028, 6, 30)),
                    // Batch-Soon expires 2027-01-10 (10 paid + 0 free @ cost 10.00, sell 15.00)
                    new CreatePurchaseItemRequest(medicine.Id, $"BATCH-SOON-{suffix}", 10, 0, 10.00m, 15.00m, new DateOnly(2026, 10, 1), new DateOnly(2027, 1, 10))
                ]));
        Assert.Equal(HttpStatusCode.Created, draftPurRes.StatusCode);
        var draftPurchase = (await draftPurRes.Content.ReadFromJsonAsync<PurchaseDetailResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        Assert.Equal("Draft", draftPurchase.Status);

        var stockBeforeReceive = await managerClient.GetFromJsonAsync<MedicineStockDetailsResponse>(
            $"/api/medicines/{medicine.Id}/stock",
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(0, stockBeforeReceive!.TotalSellableStock);

        // PUR-T06 & PUR-T07: Cancel Draft, then fail receiving cancelled purchase (409)
        var cancelTestDraftRes = await managerClient.PostAsJsonAsync(
            "/api/purchases",
            new CreatePurchaseRequest(
                supplier.Id,
                $"SUP-CAN-{suffix}",
                DateTime.UtcNow,
                0m,
                0m,
                [new CreatePurchaseItemRequest(medicine.Id, $"B-CAN-{suffix}", 5, 0, 5m, 10m, new DateOnly(2026, 10, 1), new DateOnly(2028, 1, 1))]));
        var cancelDraft = (await cancelTestDraftRes.Content.ReadFromJsonAsync<PurchaseDetailResponse>(CustomWebApplicationFactory.TestJsonOptions))!;

        var cancelRes = await managerClient.PostAsJsonAsync($"/api/purchases/{cancelDraft.Id}/cancel", new CancelPurchaseRequest("Ordered by mistake"));
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);

        var recvCancelledRes = await managerClient.PostAsJsonAsync($"/api/purchases/{cancelDraft.Id}/receive", new ReceivePurchaseRequest());
        Assert.Equal(HttpStatusCode.Conflict, recvCancelledRes.StatusCode);

        // PUR-T03 & PUR-T04: Receive valid Purchase -> stock increases to 30
        var recvRes = await managerClient.PostAsJsonAsync($"/api/purchases/{draftPurchase.Id}/receive", new ReceivePurchaseRequest());
        Assert.Equal(HttpStatusCode.OK, recvRes.StatusCode);
        var recvBody = (await recvRes.Content.ReadFromJsonAsync<ReceivePurchaseResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        Assert.Equal(30, recvBody.TotalReceivedQuantity);

        // PUR-T05: Receiving same purchase again -> 409 Conflict
        var recvAgainRes = await managerClient.PostAsJsonAsync($"/api/purchases/{draftPurchase.Id}/receive", new ReceivePurchaseRequest());
        Assert.Equal(HttpStatusCode.Conflict, recvAgainRes.StatusCode);

        // Seed an expired batch directly for INV-T03 & SAL-T03 verification
        int expiredBatchId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var purchaseItem = new PurchaseItem
            {
                PurchaseId = draftPurchase.Id,
                MedicineId = medicine.Id,
                BatchNumber = $"BATCH-EXP-{suffix}",
                Quantity = 5,
                FreeQuantity = 0,
                UnitCost = 6m,
                SellingPrice = 15m,
                ManufacturingDate = new DateOnly(2024, 1, 1),
                ExpiryDate = new DateOnly(2025, 1, 1)
            };
            db.PurchaseItems.Add(purchaseItem);
            await db.SaveChangesAsync();

            var expiredBatch = new Batch
            {
                MedicineId = medicine.Id,
                PurchaseItemId = purchaseItem.Id,
                BatchNumber = purchaseItem.BatchNumber,
                ManufacturingDate = purchaseItem.ManufacturingDate,
                ExpiryDate = purchaseItem.ExpiryDate,
                PurchasePrice = 6m,
                SellingPrice = 15m,
                InitialQuantity = 5,
                AvailableQuantity = 5,
                CreatedAt = DateTime.UtcNow
            };
            db.Batches.Add(expiredBatch);
            await db.SaveChangesAsync();
            expiredBatchId = expiredBatch.Id;
        }

        // INV-T03 & INV-T04: Expired and Near Expiry detection
        var expiredList = await managerClient.GetFromJsonAsync<ExpiredStockListResponse>("/api/inventory/expired", CustomWebApplicationFactory.TestJsonOptions);
        Assert.Contains(expiredList!.Items, b => b.BatchId == expiredBatchId);

        var nearExpiryList = await managerClient.GetFromJsonAsync<NearExpiryListResponse>("/api/inventory/near-expiry?days=90", CustomWebApplicationFactory.TestJsonOptions);
        Assert.Contains(nearExpiryList!.Items, b => b.BatchNumber == $"BATCH-SOON-{suffix}");

        // INV-T05: Deducting more than available on a batch is rejected (409 Conflict)
        var overAdjRes = await managerClient.PostAsJsonAsync(
            "/api/inventory/adjustments",
            new CreateStockAdjustmentRequest(expiredBatchId, StockTransactionType.ExpiryWriteOff, 99, "Too high"),
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, overAdjRes.StatusCode);

        // RBAC check: Manager cannot CreateSale (403)
        var mgrSaleTry = await managerClient.PostAsJsonAsync(
            "/api/sales",
            new CreateSaleRequest(customer.Id, 0m, [new CreateSaleItemRequest(medicine.Id, 1)]));
        Assert.Equal(HttpStatusCode.Forbidden, mgrSaleTry.StatusCode);

        // SAL-T02: Insufficient stock rejected (409; expired batch is ignored!)
        var insSaleRes = await cashierAClient.PostAsJsonAsync(
            "/api/sales",
            new CreateSaleRequest(customer.Id, 0m, [new CreateSaleItemRequest(medicine.Id, 35)]));
        Assert.Equal(HttpStatusCode.Conflict, insSaleRes.StatusCode);

        // SAL-T07: Discount > SubTotal (400) & Discount > MaxDiscountPercent policy (422)
        var badDiscountRes = await cashierAClient.PostAsJsonAsync(
            "/api/sales",
            new CreateSaleRequest(customer.Id, 5000m, [new CreateSaleItemRequest(medicine.Id, 2)]));
        Assert.Equal(HttpStatusCode.BadRequest, badDiscountRes.StatusCode);

        var policyDiscountRes = await cashierAClient.PostAsJsonAsync(
            "/api/sales",
            new CreateSaleRequest(customer.Id, 100m, [new CreateSaleItemRequest(medicine.Id, 10)])); // 100 on 150 > 20%
        Assert.Equal(HttpStatusCode.UnprocessableEntity, policyDiscountRes.StatusCode);

        // SAL-T01, SAL-T04, SAL-T05, SAL-T06, SAL-T08: FEFO Sale of 15 units with Idempotency-Key
        // 10 units from BATCH-SOON (cost 10) + 5 units from BATCH-LATER (cost 8) -> SubTotal = 225, Discount = 15, GrandTotal = 210, Paid = 100, Due = 110
        var idempKey = $"POS-{suffix}";
        using var saleReqMsg = new HttpRequestMessage(HttpMethod.Post, "/api/sales");
        saleReqMsg.Headers.Add("Idempotency-Key", idempKey);
        saleReqMsg.Content = JsonContent.Create(
            new CreateSaleRequest(
                customer.Id,
                DiscountAmount: 15m,
                Items: [new CreateSaleItemRequest(medicine.Id, 15)],
                Payments: [new CreateSalePaymentRequest(PaymentMethod.Cash, 100m)]),
            options: CustomWebApplicationFactory.TestJsonOptions);

        var saleRes = await cashierAClient.SendAsync(saleReqMsg);
        Assert.Equal(HttpStatusCode.Created, saleRes.StatusCode);
        var sale = (await saleRes.Content.ReadFromJsonAsync<SaleResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        Assert.Equal(225.00m, sale.SubTotal);
        Assert.Equal(210.00m, sale.GrandTotal);
        Assert.Equal(100.00m, sale.PaidAmount);
        Assert.Equal(110.00m, sale.DueAmount);
        Assert.Equal("Completed", sale.Status);
        Assert.Equal("PartiallyPaid", sale.PaymentStatus);

        // SAL-T08: Duplicate request with same Idempotency-Key replays existing sale without deducting stock twice
        using var replayReqMsg = new HttpRequestMessage(HttpMethod.Post, "/api/sales");
        replayReqMsg.Headers.Add("Idempotency-Key", idempKey);
        replayReqMsg.Content = JsonContent.Create(
            new CreateSaleRequest(
                customer.Id,
                DiscountAmount: 15m,
                Items: [new CreateSaleItemRequest(medicine.Id, 15)],
                Payments: [new CreateSalePaymentRequest(PaymentMethod.Cash, 100m)]),
            options: CustomWebApplicationFactory.TestJsonOptions);
        var replayRes = await cashierAClient.SendAsync(replayReqMsg);
        Assert.Equal(HttpStatusCode.OK, replayRes.StatusCode);
        var replayedSale = (await replayRes.Content.ReadFromJsonAsync<SaleResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        Assert.Equal(sale.Id, replayedSale.Id);

        // Verify FEFO allocation breakdown
        var allocations = await cashierAClient.GetFromJsonAsync<List<SaleAllocationDto>>(
            $"/api/sales/{sale.Id}/allocations",
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(2, allocations!.Count);
        Assert.Equal($"BATCH-SOON-{suffix}", allocations[0].BatchNumber);
        Assert.Equal(10, allocations[0].Quantity);
        Assert.Equal($"BATCH-LATER-{suffix}", allocations[1].BatchNumber);
        Assert.Equal(5, allocations[1].Quantity);

        // Cashier isolation: Cashier B cannot view or record payment on Cashier A's sale (403 Forbidden)
        var cashierBRead = await cashierBClient.GetAsync($"/api/sales/{sale.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, cashierBRead.StatusCode);

        // Overpayment rejected (422)
        var overPayRes = await cashierAClient.PostAsJsonAsync(
            $"/api/sales/{sale.Id}/payments",
            new RecordSalePaymentRequest(PaymentMethod.Card, 200m),
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, overPayRes.StatusCode);

        // Settle remaining 110 due -> PaymentStatus becomes Paid
        var payRes = await cashierAClient.PostAsJsonAsync(
            $"/api/sales/{sale.Id}/payments",
            new RecordSalePaymentRequest(PaymentMethod.Card, 110m, "TXN-100"),
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(HttpStatusCode.OK, payRes.StatusCode);
        var paidSale = (await payRes.Content.ReadFromJsonAsync<SaleResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        Assert.Equal(0m, paidSale.DueAmount);
        Assert.Equal("Paid", paidSale.PaymentStatus);

        // Return 5 units (Manager allowed, Cashier forbidden)
        var cashierReturnTry = await cashierAClient.PostAsJsonAsync(
            $"/api/sales/{sale.Id}/returns",
            new CreateSaleReturnRequest("Cashier not allowed", [new CreateSaleReturnItemRequest(medicine.Id, 5)]),
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(HttpStatusCode.Forbidden, cashierReturnTry.StatusCode);

        var returnRes = await managerClient.PostAsJsonAsync(
            $"/api/sales/{sale.Id}/returns",
            new CreateSaleReturnRequest("Damaged strip", [new CreateSaleReturnItemRequest(medicine.Id, 5)], PaymentMethod.Cash),
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(HttpStatusCode.Created, returnRes.StatusCode);
        var saleReturn = (await returnRes.Content.ReadFromJsonAsync<SaleReturnResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        Assert.Equal("PartiallyReturned", saleReturn.SaleStatus);
        Assert.Equal(70.00m, saleReturn.TotalRefundAmount); // 5 * 15 * (210/225) = 70.00

        // Stock after return: 30 purchased - 15 sold + 5 returned = 20 sellable
        var stockAfterReturn = await managerClient.GetFromJsonAsync<MedicineStockDetailsResponse>(
            $"/api/medicines/{medicine.Id}/stock",
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(20, stockAfterReturn!.TotalSellableStock);
        Assert.Equal(5, stockAfterReturn.ExpiredStock);

        // Reports: Manager sees Profit/Loss & Inventory Valuation; Cashier is blocked from Profit/Loss (403)
        var cashierPlTry = await cashierAClient.GetAsync("/api/reports/profit-loss");
        Assert.Equal(HttpStatusCode.Forbidden, cashierPlTry.StatusCode);

        var pl = await managerClient.GetFromJsonAsync<ProfitLossReportResponse>("/api/reports/profit-loss", CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(pl);
        Assert.True(pl.NetSalesRevenue > 0m);
        Assert.True(pl.GrossProfit > 0m);

        var valuation = await managerClient.GetFromJsonAsync<InventoryValuationResponse>("/api/reports/inventory-valuation", CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(valuation);
        Assert.True(valuation.TotalSellableUnits >= 20);

        // Cashier dashboard hides TotalInventoryCostValue (null) while Manager sees it
        var cashierDash = await cashierAClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/reports/dashboard", CustomWebApplicationFactory.TestJsonOptions);
        Assert.Null(cashierDash!.TotalInventoryCostValue);

        var mgrDash = await managerClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/reports/dashboard", CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(mgrDash!.TotalInventoryCostValue);

        // Soft deactivate medicine (MED-06) -> preserves history, rejects future purchase/sale (MED-05, INV-08)
        var deactivateMedRes = await managerClient.DeleteAsync($"/api/medicines/{medicine.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deactivateMedRes.StatusCode);

        var inactivePurchaseRes = await managerClient.PostAsJsonAsync(
            "/api/purchases",
            new CreatePurchaseRequest(
                supplier.Id,
                $"SUP-INACT-{suffix}",
                DateTime.UtcNow,
                0m,
                0m,
                [new CreatePurchaseItemRequest(medicine.Id, "B-INACT", 5, 0, 5m, 10m, new DateOnly(2026, 10, 1), new DateOnly(2028, 1, 1))]));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, inactivePurchaseRes.StatusCode);

        var inactiveSaleRes = await cashierAClient.PostAsJsonAsync(
            "/api/sales",
            new CreateSaleRequest(customer.Id, 0m, [new CreateSaleItemRequest(medicine.Id, 1)]));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, inactiveSaleRes.StatusCode);
    }

    [Fact]
    public async Task TaxEnabledSale_WithFreeQuantityAndFullReturn_ReconcilesTaxValuationAndRefunds()
    {
        await using var taxFactory = new CustomWebApplicationFactory(authPermitLimit: 1000, taxRatePercent: 5m);
        await taxFactory.InitializeAsync();

        using var adminClient = taxFactory.CreateCookieClient();
        await CustomWebApplicationFactory.LoginAsync(
            adminClient,
            CustomWebApplicationFactory.SeedAdminEmail,
            CustomWebApplicationFactory.SeedAdminPassword);

        using var managerClient = taxFactory.CreateCookieClient();
        var mgrEmail = $"taxmgr.{Guid.NewGuid():N}@pharmacy.local";
        var (mgrAuth, _, _) = await CustomWebApplicationFactory.RegisterAndLoginAsync(managerClient, "Tax Manager", mgrEmail);
        await adminClient.PutAsJsonAsync($"/api/admin/users/{mgrAuth.User.Id}/role", new ChangeUserRoleRequest(RoleNames.Manager));
        await CustomWebApplicationFactory.LoginAsync(managerClient, mgrEmail, "Password123!");

        using var cashierClient = taxFactory.CreateCookieClient();
        await CustomWebApplicationFactory.RegisterAndLoginAsync(cashierClient, "Tax Cashier", $"taxcash.{Guid.NewGuid():N}@pharmacy.local");

        var sfx = Guid.NewGuid().ToString("N")[..8];
        var cat = (await (await managerClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"Cat-{sfx}", null))).Content.ReadFromJsonAsync<CategoryResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        var gen = (await (await managerClient.PostAsJsonAsync("/api/generic-names", new CreateGenericNameRequest($"Gen-{sfx}", null))).Content.ReadFromJsonAsync<GenericNameResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        var mfg = (await (await managerClient.PostAsJsonAsync("/api/manufacturers", new CreateManufacturerRequest($"Mfg-{sfx}", null, null))).Content.ReadFromJsonAsync<ManufacturerResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        var unit = (await (await managerClient.PostAsJsonAsync("/api/units", new CreateUnitRequest($"Unit-{sfx}", $"U-{sfx[..4]}"))).Content.ReadFromJsonAsync<UnitResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        var med = (await (await managerClient.PostAsJsonAsync("/api/medicines", new CreateMedicineRequest($"Med-{sfx}", $"TAX-{sfx}", cat.Id, gen.Id, mfg.Id, unit.Id, null, 5))).Content.ReadFromJsonAsync<MedicineResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        var sup = (await (await managerClient.PostAsJsonAsync("/api/suppliers", new CreateSupplierRequest($"Sup-{sfx}", null, $"+88019{sfx[..6]}", null, null))).Content.ReadFromJsonAsync<SupplierResponse>(CustomWebApplicationFactory.TestJsonOptions))!;

        // Purchase 100 paid + 10 free @ 10.00 cost, 20.00 selling price -> Effective cost = 9.0909
        var pur = (await (await managerClient.PostAsJsonAsync("/api/purchases", new CreatePurchaseRequest(
            sup.Id,
            $"INV-{sfx}",
            DateTime.UtcNow,
            0m,
            0m,
            [new CreatePurchaseItemRequest(med.Id, $"FREE-{sfx}", 100, 10, 10.00m, 20.00m, new DateOnly(2026, 10, 1), new DateOnly(2028, 1, 1))]))).Content.ReadFromJsonAsync<PurchaseDetailResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        await managerClient.PostAsJsonAsync($"/api/purchases/{pur.Id}/receive", new ReceivePurchaseRequest());

        var stock = await managerClient.GetFromJsonAsync<MedicineStockDetailsResponse>($"/api/medicines/{med.Id}/stock", CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(110, stock!.TotalSellableStock);
        Assert.Equal(9.0909m, stock.Batches[0].PurchasePrice);

        // Sell 10 units @ 20.00 -> SubTotal = 200.00, Discount = 20.00, Taxable = 180.00, Tax 5% = 9.00, GrandTotal = 189.00
        var saleRes = await cashierClient.PostAsJsonAsync(
            "/api/sales",
            new CreateSaleRequest(null, 20.00m, [new CreateSaleItemRequest(med.Id, 10)], [new CreateSalePaymentRequest(PaymentMethod.Cash, 189.00m)]),
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(HttpStatusCode.Created, saleRes.StatusCode);
        var sale = (await saleRes.Content.ReadFromJsonAsync<SaleResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        Assert.Equal(180.00m, sale.SubTotal - sale.DiscountAmount);
        Assert.Equal(5m, sale.TaxRatePercent);
        Assert.Equal(9.00m, sale.TaxAmount);
        Assert.Equal(189.00m, sale.GrandTotal);
        Assert.Equal("Paid", sale.PaymentStatus);

        // Full return restores all 10 units to batch and marks Sale Returned + PaymentStatus Refunded
        var fullReturnRes = await managerClient.PostAsJsonAsync(
            $"/api/sales/{sale.Id}/returns",
            new CreateSaleReturnRequest("Customer returned full order", [new CreateSaleReturnItemRequest(med.Id, 10)], PaymentMethod.Cash),
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(HttpStatusCode.Created, fullReturnRes.StatusCode);
        var ret = (await fullReturnRes.Content.ReadFromJsonAsync<SaleReturnResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
        Assert.Equal(189.00m, ret.TotalRefundAmount);
        Assert.Equal("Returned", ret.SaleStatus);
        Assert.Equal("Refunded", ret.PaymentStatus);

        var pl = await managerClient.GetFromJsonAsync<ProfitLossReportResponse>("/api/reports/profit-loss", CustomWebApplicationFactory.TestJsonOptions);
        Assert.Equal(0m, pl!.NetSalesRevenue);
        Assert.Equal(0m, pl.CostOfGoodsSold);
        Assert.Equal(0m, pl.GrossProfit);
    }
}
