using Microsoft.EntityFrameworkCore;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Suppliers;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Models;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Services.Implementations;

public sealed class SupplierService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : ISupplierService
{
    public async Task<PagedResponse<SupplierResponse>> GetSuppliersAsync(
        SupplierQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Suppliers.AsNoTracking();

        if (queryParameters.IsActive.HasValue)
        {
            query = query.Where(s => s.IsActive == queryParameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(term) ||
                s.Phone.ToLower().Contains(term) ||
                (s.ContactPerson != null && s.ContactPerson.ToLower().Contains(term)));
        }

        query = query.OrderBy(s => s.Name).ThenBy(s => s.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            s => new SupplierResponse(
                s.Id,
                s.Name,
                s.ContactPerson,
                s.Phone,
                s.Email,
                s.Address,
                s.IsActive,
                s.CreatedAt,
                s.UpdatedAt),
            cancellationToken);
    }

    public async Task<SupplierResponse> GetSupplierByIdAsync(int id, CancellationToken cancellationToken)
    {
        var supplier = await dbContext.Suppliers
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new SupplierResponse(
                s.Id,
                s.Name,
                s.ContactPerson,
                s.Phone,
                s.Email,
                s.Address,
                s.IsActive,
                s.CreatedAt,
                s.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return supplier ?? throw new NotFoundException($"Supplier with ID {id} was not found.");
    }

    public async Task<SupplierResponse> CreateSupplierAsync(CreateSupplierRequest request, CancellationToken cancellationToken)
    {
        var phone = request.Phone.Trim();
        if (await dbContext.Suppliers.AnyAsync(s => s.Phone == phone, cancellationToken))
        {
            throw new ConflictException($"A supplier with phone '{phone}' already exists.");
        }

        var entity = new Supplier
        {
            Name = request.Name.Trim(),
            ContactPerson = NormalizeOptional(request.ContactPerson),
            Phone = phone,
            Email = NormalizeOptional(request.Email),
            Address = NormalizeOptional(request.Address),
            IsActive = true,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        dbContext.Suppliers.Add(entity);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (DbExceptionClassifier.IsUniqueViolation(ex))
        {
            throw new ConflictException($"A supplier with phone '{phone}' already exists.");
        }

        return Map(entity);
    }

    public async Task<SupplierResponse> UpdateSupplierAsync(int id, UpdateSupplierRequest request, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Suppliers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Supplier with ID {id} was not found.");

        var phone = request.Phone.Trim();
        if (await dbContext.Suppliers.AnyAsync(s => s.Id != id && s.Phone == phone, cancellationToken))
        {
            throw new ConflictException($"A supplier with phone '{phone}' already exists.");
        }

        entity.Name = request.Name.Trim();
        entity.ContactPerson = NormalizeOptional(request.ContactPerson);
        entity.Phone = phone;
        entity.Email = NormalizeOptional(request.Email);
        entity.Address = NormalizeOptional(request.Address);
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (DbExceptionClassifier.IsUniqueViolation(ex))
        {
            throw new ConflictException($"A supplier with phone '{phone}' already exists.");
        }

        return Map(entity);
    }

    public async Task DeactivateSupplierAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Suppliers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Supplier with ID {id} was not found.");

        if (!entity.IsActive)
        {
            return;
        }

        entity.IsActive = false;
        entity.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static SupplierResponse Map(Supplier s)
        => new(s.Id, s.Name, s.ContactPerson, s.Phone, s.Email, s.Address, s.IsActive, s.CreatedAt, s.UpdatedAt);

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
