using Microsoft.EntityFrameworkCore;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.Customers;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Models;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Services.Implementations;

public sealed class CustomerService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : ICustomerService
{
    public async Task<PagedResponse<CustomerResponse>> GetCustomersAsync(
        CustomerQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Customers.AsNoTracking();

        if (queryParameters.IsActive.HasValue)
        {
            query = query.Where(c => c.IsActive == queryParameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(c =>
                c.Name.ToLower().Contains(term) ||
                (c.Phone != null && c.Phone.ToLower().Contains(term)) ||
                (c.Email != null && c.Email.ToLower().Contains(term)));
        }

        query = query.OrderBy(c => c.Name).ThenBy(c => c.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            c => new CustomerResponse(
                c.Id,
                c.Name,
                c.Phone,
                c.Email,
                c.Address,
                c.IsActive,
                c.CreatedAt,
                c.UpdatedAt),
            cancellationToken);
    }

    public async Task<CustomerResponse> GetCustomerByIdAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await dbContext.Customers
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerResponse(
                c.Id,
                c.Name,
                c.Phone,
                c.Email,
                c.Address,
                c.IsActive,
                c.CreatedAt,
                c.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return customer ?? throw new NotFoundException($"Customer with ID {id} was not found.");
    }

    public async Task<CustomerResponse> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var phone = NormalizeOptional(request.Phone);
        if (phone is not null && await dbContext.Customers.AnyAsync(c => c.Phone == phone, cancellationToken))
        {
            throw new ConflictException($"A customer with phone '{phone}' already exists.");
        }

        var entity = new Customer
        {
            Name = request.Name.Trim(),
            Phone = phone,
            Email = NormalizeOptional(request.Email),
            Address = NormalizeOptional(request.Address),
            IsActive = true,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        dbContext.Customers.Add(entity);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (DbExceptionClassifier.IsUniqueViolation(ex))
        {
            throw new ConflictException($"A customer with phone '{phone}' already exists.");
        }

        return Map(entity);
    }

    public async Task<CustomerResponse> UpdateCustomerAsync(int id, UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Customer with ID {id} was not found.");

        var phone = NormalizeOptional(request.Phone);
        if (phone is not null && await dbContext.Customers.AnyAsync(c => c.Id != id && c.Phone == phone, cancellationToken))
        {
            throw new ConflictException($"A customer with phone '{phone}' already exists.");
        }

        entity.Name = request.Name.Trim();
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
            throw new ConflictException($"A customer with phone '{phone}' already exists.");
        }

        return Map(entity);
    }

    public async Task<PagedResponse<CustomerSaleHistoryItemDto>> GetCustomerSalesAsync(
        int customerId,
        PaginationQueryParameters queryParameters,
        string? restrictToUserId,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Customers.AsNoTracking().AnyAsync(c => c.Id == customerId, cancellationToken))
        {
            throw new NotFoundException($"Customer with ID {customerId} was not found.");
        }

        var query = dbContext.Sales
            .AsNoTracking()
            .Where(s => s.CustomerId == customerId);

        if (!string.IsNullOrWhiteSpace(restrictToUserId))
        {
            query = query.Where(s => s.CreatedBy == restrictToUserId);
        }

        query = query.OrderByDescending(s => s.SaleDate).ThenByDescending(s => s.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            s => new CustomerSaleHistoryItemDto(
                s.Id,
                s.InvoiceNumber,
                s.SaleDate,
                s.GrandTotal,
                s.PaidAmount,
                s.DueAmount,
                s.Status.ToString(),
                s.PaymentStatus.ToString()),
            cancellationToken);
    }

    private static CustomerResponse Map(Customer c)
        => new(c.Id, c.Name, c.Phone, c.Email, c.Address, c.IsActive, c.CreatedAt, c.UpdatedAt);

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
