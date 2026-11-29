using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;
using SmartClaims.Domain.Interfaces;

namespace SmartClaims.Infrastructure.Messaging;

public class RabbitMqEventPublisher : IEventPublisher
{
    private readonly ConnectionFactory _factory;
    private const string QueueName = "policy_purchased_queue";

    public RabbitMqEventPublisher(IConfiguration configuration)
    {
        _factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:Host"] ?? "localhost",
            UserName = configuration["RabbitMQ:User"] ?? "guest",
            Password = configuration["RabbitMQ:Pass"] ?? "guest"
        };
    }

    public Task PublishPolicyPurchasedAsync(string policyNumber, string planCode, string memberName, decimal finalPremium)
    {
        using var connection = _factory.CreateConnection();
        using var channel = connection.CreateModel();

        // Declare a durable queue so messages survive broker restarts
        channel.QueueDeclare(queue: QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

        var payload = JsonSerializer.Serialize(new
        {
            policy_number = policyNumber,
            plan_code = planCode,
            member_name = memberName,
            final_premium = finalPremium
        });

        var body = Encoding.UTF8.GetBytes(payload);
        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;

        channel.BasicPublish(exchange: "", routingKey: QueueName, basicProperties: properties, body: body);
        return Task.CompletedTask;
    }
}
