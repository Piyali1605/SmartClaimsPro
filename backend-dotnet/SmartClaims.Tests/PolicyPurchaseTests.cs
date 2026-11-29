using Moq;
using SmartClaims.Application.DTOs;
using SmartClaims.Application.Patterns;
using SmartClaims.Application.Services;
using SmartClaims.Domain.Entities;
using SmartClaims.Domain.Interfaces;
using Xunit;

namespace SmartClaims.Tests;

public class PolicyPurchaseTests
{
   
    [Fact]
    public async Task PurchasePolicy_SeniorCitizenWithUpi_Applies15PercentDiscountAndGeneratesUpiTxn()
    {
        // Arrange
        var mockRepo = new Mock<IClaimsRepository>();
        mockRepo.Setup(r => r.SearchPoliciesAsync("SC-SENIOR"))
            .ReturnsAsync(new List<InsurancePolicy>
            {
                new() { PlanCode = "SC-SENIOR", BaseAnnualPremium = 20000m }
            });

        var strategies = new List<IDiscountStrategy>
        {
            new SeniorCitizenDiscountStrategy(),
            new StandardNoDiscountStrategy()
        };

        var factory = new PaymentProcessorFactory(new List<IPaymentProcessor>
        {
            new UpiPaymentProcessor()
        });

        var mockPublisher = new Mock<IEventPublisher>();
        var service = new PolicyPurchaseService(mockRepo.Object, strategies, factory, mockPublisher.Object);
        var request = new PurchasePolicyRequest("SC-SENIOR", "Ramesh Roy", 65, 2, "SENIOR15", "UPI");

        // Act
        var result = await service.PurchasePolicyAsync(request);

        // Assert
        Assert.Equal(17000m, result.FinalPremium);
        Assert.Equal("SENIOR15", result.DiscountApplied);
        Assert.StartsWith("UPI-TXN-", result.PaymentTransactionId);
        mockPublisher.Verify(
            p => p.PublishPolicyPurchasedAsync(It.IsAny<string>(), "SC-SENIOR", "Ramesh Roy", 17000m),
            Times.Once);
    }

    [Fact]
    public void PaymentFactory_UnsupportedMethod_ThrowsArgumentException()
    {
        var factory = new PaymentProcessorFactory(new List<IPaymentProcessor> { new UpiPaymentProcessor() });
        Assert.Throws<ArgumentException>(() => factory.GetProcessor("CRYPTO"));
    }

}
