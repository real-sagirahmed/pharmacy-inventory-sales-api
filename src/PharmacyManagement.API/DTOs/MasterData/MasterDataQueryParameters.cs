using PharmacyManagement.API.DTOs.Common;

namespace PharmacyManagement.API.DTOs.MasterData;

public sealed class MasterDataQueryParameters : PaginationQueryParameters
{
    public bool? IsActive { get; set; }

    public string? Search { get; set; }
}
