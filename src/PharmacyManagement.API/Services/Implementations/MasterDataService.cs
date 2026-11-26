using Microsoft.EntityFrameworkCore;
using PharmacyManagement.API.Data;
using PharmacyManagement.API.DTOs.Common;
using PharmacyManagement.API.DTOs.MasterData;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Helpers;
using PharmacyManagement.API.Models;
using PharmacyManagement.API.Services.Interfaces;

namespace PharmacyManagement.API.Services.Implementations;

public sealed class MasterDataService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : IMasterDataService
{
    public async Task<PagedResponse<CategoryResponse>> GetCategoriesAsync(
        MasterDataQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Categories.AsNoTracking();

        if (queryParameters.IsActive.HasValue)
        {
            query = query.Where(c => c.IsActive == queryParameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(term));
        }

        query = query.OrderBy(c => c.Name).ThenBy(c => c.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            c => new CategoryResponse(c.Id, c.Name, c.Description, c.IsActive, c.CreatedAt),
            cancellationToken);
    }

    public async Task<CategoryResponse> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await dbContext.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower(), cancellationToken))
        {
            throw new ConflictException($"Category '{name}' already exists.");
        }

        var entity = new Category
        {
            Name = name,
            Description = NormalizeOptional(request.Description),
            IsActive = true,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        dbContext.Categories.Add(entity);
        await SaveWithUniqueConflictAsync($"Category '{name}' already exists.", cancellationToken);

        return new CategoryResponse(entity.Id, entity.Name, entity.Description, entity.IsActive, entity.CreatedAt);
    }

    public async Task<CategoryResponse> UpdateCategoryAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {id} was not found.");

        var name = request.Name.Trim();
        if (await dbContext.Categories.AnyAsync(c => c.Id != id && c.Name.ToLower() == name.ToLower(), cancellationToken))
        {
            throw new ConflictException($"Category '{name}' already exists.");
        }

        entity.Name = name;
        entity.Description = NormalizeOptional(request.Description);
        entity.IsActive = request.IsActive;

        await SaveWithUniqueConflictAsync($"Category '{name}' already exists.", cancellationToken);

        return new CategoryResponse(entity.Id, entity.Name, entity.Description, entity.IsActive, entity.CreatedAt);
    }

    public async Task DeactivateCategoryAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {id} was not found.");

        if (!entity.IsActive)
        {
            return;
        }

        entity.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<GenericNameResponse>> GetGenericNamesAsync(
        MasterDataQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.GenericNames.AsNoTracking();

        if (queryParameters.IsActive.HasValue)
        {
            query = query.Where(g => g.IsActive == queryParameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(g => g.Name.ToLower().Contains(term));
        }

        query = query.OrderBy(g => g.Name).ThenBy(g => g.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            g => new GenericNameResponse(g.Id, g.Name, g.Description, g.IsActive, g.CreatedAt),
            cancellationToken);
    }

    public async Task<GenericNameResponse> CreateGenericNameAsync(CreateGenericNameRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await dbContext.GenericNames.AnyAsync(g => g.Name.ToLower() == name.ToLower(), cancellationToken))
        {
            throw new ConflictException($"Generic name '{name}' already exists.");
        }

        var entity = new GenericName
        {
            Name = name,
            Description = NormalizeOptional(request.Description),
            IsActive = true,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        dbContext.GenericNames.Add(entity);
        await SaveWithUniqueConflictAsync($"Generic name '{name}' already exists.", cancellationToken);

        return new GenericNameResponse(entity.Id, entity.Name, entity.Description, entity.IsActive, entity.CreatedAt);
    }

    public async Task<GenericNameResponse> UpdateGenericNameAsync(int id, UpdateGenericNameRequest request, CancellationToken cancellationToken)
    {
        var entity = await dbContext.GenericNames.FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Generic name with ID {id} was not found.");

        var name = request.Name.Trim();
        if (await dbContext.GenericNames.AnyAsync(g => g.Id != id && g.Name.ToLower() == name.ToLower(), cancellationToken))
        {
            throw new ConflictException($"Generic name '{name}' already exists.");
        }

        entity.Name = name;
        entity.Description = NormalizeOptional(request.Description);
        entity.IsActive = request.IsActive;

        await SaveWithUniqueConflictAsync($"Generic name '{name}' already exists.", cancellationToken);

        return new GenericNameResponse(entity.Id, entity.Name, entity.Description, entity.IsActive, entity.CreatedAt);
    }

    public async Task DeactivateGenericNameAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await dbContext.GenericNames.FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Generic name with ID {id} was not found.");

        if (!entity.IsActive)
        {
            return;
        }

        entity.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<ManufacturerResponse>> GetManufacturersAsync(
        MasterDataQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Manufacturers.AsNoTracking();

        if (queryParameters.IsActive.HasValue)
        {
            query = query.Where(m => m.IsActive == queryParameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(term));
        }

        query = query.OrderBy(m => m.Name).ThenBy(m => m.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            m => new ManufacturerResponse(m.Id, m.Name, m.Country, m.ContactInfo, m.IsActive, m.CreatedAt),
            cancellationToken);
    }

    public async Task<ManufacturerResponse> CreateManufacturerAsync(CreateManufacturerRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await dbContext.Manufacturers.AnyAsync(m => m.Name.ToLower() == name.ToLower(), cancellationToken))
        {
            throw new ConflictException($"Manufacturer '{name}' already exists.");
        }

        var entity = new Manufacturer
        {
            Name = name,
            Country = NormalizeOptional(request.Country),
            ContactInfo = NormalizeOptional(request.ContactInfo),
            IsActive = true,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        dbContext.Manufacturers.Add(entity);
        await SaveWithUniqueConflictAsync($"Manufacturer '{name}' already exists.", cancellationToken);

        return new ManufacturerResponse(entity.Id, entity.Name, entity.Country, entity.ContactInfo, entity.IsActive, entity.CreatedAt);
    }

    public async Task<ManufacturerResponse> UpdateManufacturerAsync(int id, UpdateManufacturerRequest request, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Manufacturers.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Manufacturer with ID {id} was not found.");

        var name = request.Name.Trim();
        if (await dbContext.Manufacturers.AnyAsync(m => m.Id != id && m.Name.ToLower() == name.ToLower(), cancellationToken))
        {
            throw new ConflictException($"Manufacturer '{name}' already exists.");
        }

        entity.Name = name;
        entity.Country = NormalizeOptional(request.Country);
        entity.ContactInfo = NormalizeOptional(request.ContactInfo);
        entity.IsActive = request.IsActive;

        await SaveWithUniqueConflictAsync($"Manufacturer '{name}' already exists.", cancellationToken);

        return new ManufacturerResponse(entity.Id, entity.Name, entity.Country, entity.ContactInfo, entity.IsActive, entity.CreatedAt);
    }

    public async Task DeactivateManufacturerAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Manufacturers.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Manufacturer with ID {id} was not found.");

        if (!entity.IsActive)
        {
            return;
        }

        entity.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<UnitResponse>> GetUnitsAsync(
        MasterDataQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Units.AsNoTracking();

        if (queryParameters.IsActive.HasValue)
        {
            query = query.Where(u => u.IsActive == queryParameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(u => u.Name.ToLower().Contains(term) || u.Abbreviation.ToLower().Contains(term));
        }

        query = query.OrderBy(u => u.Name).ThenBy(u => u.Id);

        return await QueryPaginationHelper.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            u => new UnitResponse(u.Id, u.Name, u.Abbreviation, u.IsActive, u.CreatedAt),
            cancellationToken);
    }

    public async Task<UnitResponse> CreateUnitAsync(CreateUnitRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var abbr = request.Abbreviation.Trim();

        if (await dbContext.Units.AnyAsync(
                u => u.Name.ToLower() == name.ToLower() || u.Abbreviation.ToLower() == abbr.ToLower(),
                cancellationToken))
        {
            throw new ConflictException($"Unit '{name}' or abbreviation '{abbr}' already exists.");
        }

        var entity = new Unit
        {
            Name = name,
            Abbreviation = abbr,
            IsActive = true,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        dbContext.Units.Add(entity);
        await SaveWithUniqueConflictAsync($"Unit '{name}' or abbreviation '{abbr}' already exists.", cancellationToken);

        return new UnitResponse(entity.Id, entity.Name, entity.Abbreviation, entity.IsActive, entity.CreatedAt);
    }

    public async Task<UnitResponse> UpdateUnitAsync(int id, UpdateUnitRequest request, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Units.FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Unit with ID {id} was not found.");

        var name = request.Name.Trim();
        var abbr = request.Abbreviation.Trim();

        if (await dbContext.Units.AnyAsync(
                u => u.Id != id && (u.Name.ToLower() == name.ToLower() || u.Abbreviation.ToLower() == abbr.ToLower()),
                cancellationToken))
        {
            throw new ConflictException($"Unit '{name}' or abbreviation '{abbr}' already exists.");
        }

        entity.Name = name;
        entity.Abbreviation = abbr;
        entity.IsActive = request.IsActive;

        await SaveWithUniqueConflictAsync($"Unit '{name}' or abbreviation '{abbr}' already exists.", cancellationToken);

        return new UnitResponse(entity.Id, entity.Name, entity.Abbreviation, entity.IsActive, entity.CreatedAt);
    }

    public async Task DeactivateUnitAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Units.FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Unit with ID {id} was not found.");

        if (!entity.IsActive)
        {
            return;
        }

        entity.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SaveWithUniqueConflictAsync(string conflictMessage, CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (DbExceptionClassifier.IsUniqueViolation(ex))
        {
            throw new ConflictException(conflictMessage);
        }
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
