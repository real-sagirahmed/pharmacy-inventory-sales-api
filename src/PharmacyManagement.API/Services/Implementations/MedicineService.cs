using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PharmacyManagement.API.Configuration;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Medicines;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Models;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Services.Implementations;

public sealed class MedicineService(
    ApplicationDbContext dbContext,
    IOptions<PharmacyOptions> pharmacyOptions,
    TimeProvider timeProvider) : IMedicineService
{
    private readonly PharmacyOptions _pharmacyOptions = pharmacyOptions.Value;

    public async Task<PagedResponse<MedicineSummaryResponse>> GetMedicinesAsync(
        MedicineQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var expiryCutoff = GetExpiryCutoffDate();
        var query = dbContext.Medicines.AsNoTracking();

        if (queryParameters.CategoryId.HasValue)
        {
            query = query.Where(m => m.CategoryId == queryParameters.CategoryId.Value);
        }

        if (queryParameters.GenericNameId.HasValue)
        {
            query = query.Where(m => m.GenericNameId == queryParameters.GenericNameId.Value);
        }

        if (queryParameters.ManufacturerId.HasValue)
        {
            query = query.Where(m => m.ManufacturerId == queryParameters.ManufacturerId.Value);
        }

        if (queryParameters.IsActive.HasValue)
        {
            query = query.Where(m => m.IsActive == queryParameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(m =>
                m.Name.ToLower().Contains(term) ||
                m.Sku.ToLower().Contains(term) ||
                (m.Barcode != null && m.Barcode.ToLower().Contains(term)) ||
                m.GenericName.Name.ToLower().Contains(term));
        }

        query = query.OrderBy(m => m.Name).ThenBy(m => m.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            m => new MedicineSummaryResponse(
                m.Id,
                m.Name,
                m.Sku,
                m.Barcode,
                m.Category.Name,
                m.GenericName.Name,
                m.Manufacturer.Name,
                m.Unit.Abbreviation,
                m.ReorderLevel,
                m.Batches
                    .Where(b => b.AvailableQuantity > 0 && b.ExpiryDate > expiryCutoff)
                    .Sum(b => (int?)b.AvailableQuantity) ?? 0,
                m.IsActive),
            cancellationToken);
    }

    public async Task<IReadOnlyList<MedicineSummaryResponse>> SearchMedicinesAsync(
        string term,
        int limit,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            return [];
        }

        var normalized = term.Trim().ToLower();
        var clampedLimit = Math.Clamp(limit, 1, 50);
        var expiryCutoff = GetExpiryCutoffDate();

        return await dbContext.Medicines
            .AsNoTracking()
            .Where(m => m.IsActive && (
                m.Name.ToLower().Contains(normalized) ||
                m.Sku.ToLower().Contains(normalized) ||
                (m.Barcode != null && m.Barcode.ToLower().Contains(normalized)) ||
                m.GenericName.Name.ToLower().Contains(normalized)))
            .OrderBy(m => m.Name)
            .Take(clampedLimit)
            .Select(m => new MedicineSummaryResponse(
                m.Id,
                m.Name,
                m.Sku,
                m.Barcode,
                m.Category.Name,
                m.GenericName.Name,
                m.Manufacturer.Name,
                m.Unit.Abbreviation,
                m.ReorderLevel,
                m.Batches
                    .Where(b => b.AvailableQuantity > 0 && b.ExpiryDate > expiryCutoff)
                    .Sum(b => (int?)b.AvailableQuantity) ?? 0,
                m.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<MedicineResponse> GetMedicineByIdAsync(int id, CancellationToken cancellationToken)
    {
        var expiryCutoff = GetExpiryCutoffDate();

        var medicine = await dbContext.Medicines
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new MedicineResponse(
                m.Id,
                m.Name,
                m.Sku,
                m.Barcode,
                m.CategoryId,
                m.Category.Name,
                m.GenericNameId,
                m.GenericName.Name,
                m.ManufacturerId,
                m.Manufacturer.Name,
                m.UnitId,
                m.Unit.Name,
                m.Unit.Abbreviation,
                m.ReorderLevel,
                m.Batches
                    .Where(b => b.AvailableQuantity > 0 && b.ExpiryDate > expiryCutoff)
                    .Sum(b => (int?)b.AvailableQuantity) ?? 0,
                m.IsActive,
                m.CreatedAt,
                m.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return medicine ?? throw new NotFoundException($"Medicine with ID {id} was not found.");
    }

    public async Task<MedicineStockDetailsResponse> GetMedicineStockAsync(int id, CancellationToken cancellationToken)
    {
        var medicine = await dbContext.Medicines
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new { m.Id, m.Name, m.Sku, m.ReorderLevel })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Medicine with ID {id} was not found.");

        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);

        var batches = await dbContext.Batches
            .AsNoTracking()
            .Where(b => b.MedicineId == id && b.AvailableQuantity > 0)
            .OrderBy(b => b.ExpiryDate)
            .ThenBy(b => b.Id)
            .Select(b => new
            {
                b.Id,
                b.BatchNumber,
                b.ManufacturingDate,
                b.ExpiryDate,
                b.PurchasePrice,
                b.SellingPrice,
                b.AvailableQuantity
            })
            .ToListAsync(cancellationToken);

        var mappedBatches = batches
            .Select(b => new MedicineBatchSummaryDto(
                b.Id,
                b.BatchNumber,
                b.ManufacturingDate,
                b.ExpiryDate,
                b.PurchasePrice,
                b.SellingPrice,
                b.AvailableQuantity,
                BusinessClock.IsBatchExpired(b.ExpiryDate, businessDate, _pharmacyOptions.AllowSaleOnExpiryDate)))
            .ToList();

        var totalSellable = mappedBatches.Where(b => !b.IsExpired).Sum(b => b.AvailableQuantity);
        var expiredStock = mappedBatches.Where(b => b.IsExpired).Sum(b => b.AvailableQuantity);

        return new MedicineStockDetailsResponse(
            medicine.Id,
            medicine.Name,
            medicine.Sku,
            medicine.ReorderLevel,
            totalSellable,
            expiredStock,
            totalSellable <= medicine.ReorderLevel,
            mappedBatches);
    }

    public async Task<MedicineResponse> CreateMedicineAsync(CreateMedicineRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var sku = request.Sku.Trim().ToUpperInvariant();
        var barcode = NormalizeOptional(request.Barcode);

        await ValidateForeignKeysAsync(
            request.CategoryId,
            request.GenericNameId,
            request.ManufacturerId,
            request.UnitId,
            cancellationToken);

        await EnsureUniqueIdentifiersAsync(null, sku, barcode, cancellationToken);

        var entity = new Medicine
        {
            Name = name,
            Sku = sku,
            Barcode = barcode,
            CategoryId = request.CategoryId,
            GenericNameId = request.GenericNameId,
            ManufacturerId = request.ManufacturerId,
            UnitId = request.UnitId,
            ReorderLevel = request.ReorderLevel,
            IsActive = true,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        dbContext.Medicines.Add(entity);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (DbExceptionClassifier.IsUniqueViolation(ex))
        {
            throw new ConflictException($"Medicine SKU '{sku}' or Barcode already exists.");
        }

        return await GetMedicineByIdAsync(entity.Id, cancellationToken);
    }

    public async Task<MedicineResponse> UpdateMedicineAsync(
        int id,
        UpdateMedicineRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await dbContext.Medicines.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Medicine with ID {id} was not found.");

        var name = request.Name.Trim();
        var sku = request.Sku.Trim().ToUpperInvariant();
        var barcode = NormalizeOptional(request.Barcode);

        await ValidateForeignKeysAsync(
            request.CategoryId,
            request.GenericNameId,
            request.ManufacturerId,
            request.UnitId,
            cancellationToken);

        await EnsureUniqueIdentifiersAsync(id, sku, barcode, cancellationToken);

        entity.Name = name;
        entity.Sku = sku;
        entity.Barcode = barcode;
        entity.CategoryId = request.CategoryId;
        entity.GenericNameId = request.GenericNameId;
        entity.ManufacturerId = request.ManufacturerId;
        entity.UnitId = request.UnitId;
        entity.ReorderLevel = request.ReorderLevel;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (DbExceptionClassifier.IsUniqueViolation(ex))
        {
            throw new ConflictException($"Medicine SKU '{sku}' or Barcode already exists.");
        }

        return await GetMedicineByIdAsync(entity.Id, cancellationToken);
    }

    public async Task DeactivateMedicineAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Medicines.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Medicine with ID {id} was not found.");

        if (!entity.IsActive)
        {
            return;
        }

        // ARCHITECTURAL INTENT: Medicines are soft-deactivated (MED-06) rather than hard-deleted
        // so historical purchases, batches, sales, and stock ledger entries remain intact.
        entity.IsActive = false;
        entity.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private DateOnly GetExpiryCutoffDate()
    {
        var businessDate = BusinessClock.GetBusinessDate(timeProvider, _pharmacyOptions);
        return _pharmacyOptions.AllowSaleOnExpiryDate ? businessDate.AddDays(-1) : businessDate;
    }

    private async Task ValidateForeignKeysAsync(
        int categoryId,
        int genericNameId,
        int manufacturerId,
        int unitId,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Categories.AnyAsync(c => c.Id == categoryId && c.IsActive, cancellationToken))
        {
            throw new BadRequestException($"Active Category with ID {categoryId} was not found.");
        }

        if (!await dbContext.GenericNames.AnyAsync(g => g.Id == genericNameId && g.IsActive, cancellationToken))
        {
            throw new BadRequestException($"Active GenericName with ID {genericNameId} was not found.");
        }

        if (!await dbContext.Manufacturers.AnyAsync(m => m.Id == manufacturerId && m.IsActive, cancellationToken))
        {
            throw new BadRequestException($"Active Manufacturer with ID {manufacturerId} was not found.");
        }

        if (!await dbContext.Units.AnyAsync(u => u.Id == unitId && u.IsActive, cancellationToken))
        {
            throw new BadRequestException($"Active Unit with ID {unitId} was not found.");
        }
    }

    private async Task EnsureUniqueIdentifiersAsync(
        int? excludeId,
        string sku,
        string? barcode,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Medicines.AnyAsync(
                m => (!excludeId.HasValue || m.Id != excludeId.Value) && m.Sku.ToUpper() == sku,
                cancellationToken))
        {
            throw new ConflictException($"Medicine with SKU '{sku}' already exists.");
        }

        if (barcode is not null && await dbContext.Medicines.AnyAsync(
                m => (!excludeId.HasValue || m.Id != excludeId.Value) && m.Barcode == barcode,
                cancellationToken))
        {
            throw new ConflictException($"Medicine with Barcode '{barcode}' already exists.");
        }
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
