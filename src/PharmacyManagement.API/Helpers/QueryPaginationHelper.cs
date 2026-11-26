using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.API.DTOs.Common;

namespace PharmacyManagement.API.Helpers;

internal static class QueryPaginationHelper
{
    public static async Task<PagedResponse<TResult>> ToPagedResponseAsync<TSource, TResult>(
        IQueryable<TSource> query,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TResult>> selector,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = totalCount == 0
            ? []
            : await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(selector)
                .ToListAsync(cancellationToken);

        return new PagedResponse<TResult>(items, pageNumber, pageSize, totalCount, totalPages);
    }
}
