using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

namespace MDMS.Infrastructure.MeterCommands;

public static class CommandBroker
{
    public const string Exchange = "mdms.commands";
    public const string Queue = "mdms.meter-commands";
    public const string RoutingKey = "meter.command";

    public static Task<IConnection> ConnectAsync(IConfiguration config, CancellationToken ct)
    {
        var uri = config["RabbitMQ:Uri"] ?? throw new InvalidOperationException("Configure RabbitMQ:Uri.");
        return new ConnectionFactory { Uri = new Uri(uri) }.CreateConnectionAsync(ct);
    }

    public static async Task DeclareAsync(IChannel channel, CancellationToken ct)
    {
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Direct, durable: true, cancellationToken: ct);
        await channel.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.QueueBindAsync(Queue, Exchange, RoutingKey, cancellationToken: ct);
    }
}
