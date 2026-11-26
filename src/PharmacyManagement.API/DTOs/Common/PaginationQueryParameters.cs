using System.ComponentModel.DataAnnotations;

namespace PharmacyManagement.API.DTOs.Common;

public class PaginationQueryParameters
{
    public const int MaxPageSize = 100;

    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; set; } = 20;
}
