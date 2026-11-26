namespace SmartClaims.Application.DTOs;

public record PolicyDto(
    string PlanCode,
    string PlanName,
    string Category,
    decimal SumInsured,
    decimal BaseAnnualPremium,
    int WaitingPeriodMonths,
    int CopayPercent,
    string Benefits,
    string Exclusions
);
