namespace SmartClaims.Application.DTOs;

public record PurchasePolicyRequest(
    string PlanCode,
    string MemberName,
    int MemberAge,
    int FamilySize,
    string DiscountCode,
    string PaymentMethod
);

public record PurchasePolicyResponse(
    string PolicyNumber,
    string PlanCode,
    decimal BasePremium,
    decimal FinalPremium,
    string DiscountApplied,
    string PaymentTransactionId,
    string Status
);
