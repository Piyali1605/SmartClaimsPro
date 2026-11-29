namespace SmartClaims.Domain.Interfaces;

public interface IEventPublisher
{
     Task PublishPolicyPurchasedAsync(string policyNumber, string planCode, string memberName, decimal finalPremium);
}
