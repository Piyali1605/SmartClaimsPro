using SmartClaims.Domain.Interfaces;

namespace SmartClaims.Application.Patterns;

// Strategy 1: 15% off for Senior Citizens (Age >= 60)
public class SeniorCitizenDiscountStrategy : IDiscountStrategy
{
    public string DiscountCode => "SENIOR15";

    public decimal ApplyDiscount(decimal basePremium, int memberAge, int familySize)
        => memberAge >= 60 ? basePremium * 0.85m : basePremium;
}

// Strategy 2: 10% off for Family Floaters (3 or more members)
public class FamilyFloaterDiscountStrategy : IDiscountStrategy
{
    public string DiscountCode => "FAMILY10";

    public decimal ApplyDiscount(decimal basePremium, int memberAge, int familySize)
        => familySize >= 3 ? basePremium * 0.90m : basePremium;
}

// Strategy 3: Default (No Discount)
public class StandardNoDiscountStrategy : IDiscountStrategy
{
    public string DiscountCode => "NONE";

    public decimal ApplyDiscount(decimal basePremium, int memberAge, int familySize)
        => basePremium;
}
