namespace SmartClaims.Domain.Interfaces;

public interface IDiscountStrategy
{
    string DiscountCode { get; }
    decimal ApplyDiscount(decimal basePremium, int memberAge, int familySize);
}
