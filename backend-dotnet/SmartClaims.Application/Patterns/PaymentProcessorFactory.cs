using SmartClaims.Domain.Interfaces;

namespace SmartClaims.Application.Patterns;

public class UpiPaymentProcessor : IPaymentProcessor
{
    public string PaymentMethod => "UPI";
    public Task<string> ProcessPaymentAsync(decimal amount, string referenceId)
        => Task.FromResult($"UPI-TXN-{referenceId}-{Guid.NewGuid().ToString()[..6].ToUpper()}");
}

public class CreditCardPaymentProcessor : IPaymentProcessor
{
    public string PaymentMethod => "CREDIT_CARD";
    public Task<string> ProcessPaymentAsync(decimal amount, string referenceId)
        => Task.FromResult($"CC-TXN-{referenceId}-{Guid.NewGuid().ToString()[..6].ToUpper()}");
}

public class NetBankingPaymentProcessor : IPaymentProcessor
{
    public string PaymentMethod => "NET_BANKING";
    public Task<string> ProcessPaymentAsync(decimal amount, string referenceId)
        => Task.FromResult($"NB-TXN-{referenceId}-{Guid.NewGuid().ToString()[..6].ToUpper()}");
}

// Factory Pattern resolving registered IPaymentProcessor implementations via DI
public class PaymentProcessorFactory : IPaymentProcessorFactory
{
    private readonly IEnumerable<IPaymentProcessor> _processors;

    public PaymentProcessorFactory(IEnumerable<IPaymentProcessor> processors)
    {
        _processors = processors;
    }

    public IPaymentProcessor GetProcessor(string paymentMethod)
    {
        var processor = _processors.FirstOrDefault(p =>
            p.PaymentMethod.Equals(paymentMethod.Trim(), StringComparison.OrdinalIgnoreCase));

        return processor ?? throw new ArgumentException($"Unsupported payment method: {paymentMethod}");
    }
}
