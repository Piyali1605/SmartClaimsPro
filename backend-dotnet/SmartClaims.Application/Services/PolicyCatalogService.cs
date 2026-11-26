using SmartClaims.Application.DTOs;
using SmartClaims.Domain.Entities;
using SmartClaims.Domain.Interfaces;

namespace SmartClaims.Application.Services;

public class PolicyCatalogService
{
    private readonly IClaimsRepository _repository;

    public PolicyCatalogService(IClaimsRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<PolicyDto>> SearchPoliciesAsync(string? keyword)
    {
        var policies = await _repository.SearchPoliciesAsync(keyword);
        return policies.Select(p => new PolicyDto(
            p.PlanCode, p.PlanName, p.Category, p.SumInsured,
            p.BaseAnnualPremium, p.WaitingPeriodMonths, p.CopayPercent,
            p.Benefits, p.Exclusions
        ));
    }

    public async Task<IEnumerable<SettlementRatio>> GetSettlementRatiosAsync(string? category)
    {
        return await _repository.GetSettlementRatiosAsync(category);
    }
}
