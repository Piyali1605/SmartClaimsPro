namespace SmartClaims.Domain.Interfaces;

public interface IPaymentProcessor
{
    string PaymentMethod { get; }
    Task<string> ProcessPaymentAsync(decimal amount, string referenceId);
}

public interface IPaymentProcessorFactory
{
    IPaymentProcessor GetProcessor(string paymentMethod);
}
