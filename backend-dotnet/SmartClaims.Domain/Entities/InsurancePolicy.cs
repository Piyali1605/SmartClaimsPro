namespace SmartClaims.Domain.Entities;

public class InsurancePolicy
{
    public int Id { get; set; }
    public string PlanCode { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal SumInsured { get; set; }
    public decimal BaseAnnualPremium { get; set; }
    public int WaitingPeriodMonths { get; set; }
    public int CopayPercent { get; set; }
    public string Benefits { get; set; } = string.Empty;
    public string Exclusions { get; set; } = string.Empty;
}
