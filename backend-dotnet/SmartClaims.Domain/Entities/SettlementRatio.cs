namespace SmartClaims.Domain.Entities;

public class SettlementRatio
{
    public int Id { get; set; }
    public string FiscalYear { get; set; } = string.Empty;
    public string ClaimCategory { get; set; } = string.Empty;
    public int TotalClaims { get; set; }
    public int SettledClaims { get; set; }
    public int RejectedClaims { get; set; }
    public decimal SettlementRatioPercent { get; set; }
    public decimal AvgTatDays { get; set; }
}
