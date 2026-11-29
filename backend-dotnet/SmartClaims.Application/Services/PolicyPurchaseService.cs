using SmartClaims.Application.DTOs;
using SmartClaims.Domain.Interfaces;

namespace SmartClaims.Application.Services;

public class PolicyPurchaseService
{
    private readonly IClaimsRepository _repository;
    private readonly IEnumerable<IDiscountStrategy> _discountStrategies;
    private readonly IPaymentProcessorFactory _paymentFactory;
    private readonly IEventPublisher _eventPublisher;

    public PolicyPurchaseService(
        IClaimsRepository repository,
        IEnumerable<IDiscountStrategy> discountStrategies,
        IPaymentProcessorFactory paymentFactory, IEventPublisher eventPublisher)
    {
        _repository = repository;
        _discountStrategies = discountStrategies;
        _paymentFactory = paymentFactory;
        _eventPublisher = eventPublisher;
    }

    public async Task<PurchasePolicyResponse> PurchasePolicyAsync(PurchasePolicyRequest request)
    {
         var policies = await _repository.SearchPoliciesAsync(request.PlanCode);
        var plan = policies.FirstOrDefault(p =>
            p.PlanCode.Equals(request.PlanCode, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"Plan '{request.PlanCode}' not found.");

        // 1. Resolve Strategy dynamically
        var strategy = _discountStrategies.FirstOrDefault(s =>
            s.DiscountCode.Equals(request.DiscountCode, StringComparison.OrdinalIgnoreCase))
            ?? _discountStrategies.First(s => s.DiscountCode == "NONE");

        decimal finalPremium = Math.Round(
            strategy.ApplyDiscount(plan.BaseAnnualPremium, request.MemberAge, request.FamilySize), 2);

        // 2. Resolve Payment Processor via Factory
        var processor = _paymentFactory.GetProcessor(request.PaymentMethod);
        string policyNumber = $"POL-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        string txnId = await processor.ProcessPaymentAsync(finalPremium, policyNumber);

         // 3. Publish asynchronous event to RabbitMQ
        await _eventPublisher.PublishPolicyPurchasedAsync(
            policyNumber,
            plan.PlanCode,
            request.MemberName,
            finalPremium
        );
        return new PurchasePolicyResponse(
            policyNumber, plan.PlanCode, plan.BaseAnnualPremium,
            finalPremium, strategy.DiscountCode, txnId, "ACTIVE"
        );
    }
}
