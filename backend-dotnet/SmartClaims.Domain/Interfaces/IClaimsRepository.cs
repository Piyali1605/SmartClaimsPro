using SmartClaims.Domain.Entities;

namespace SmartClaims.Domain.Interfaces;

public interface IClaimsRepository
{
    Task<IEnumerable<InsurancePolicy>> SearchPoliciesAsync(string? keyword);
    Task<IEnumerable<SettlementRatio>> GetSettlementRatiosAsync(string? category);
    Task InvalidateCatalogCacheAsync();
    Task<string?> ValidateUserAndGetRoleAsync(string username, string password);

}
