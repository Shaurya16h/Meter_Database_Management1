using MDMS.Domain.Entities;
using MDMS.Infrastructure.MeterCommands;
using MDMS.Infrastructure.PostgreSql;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;

namespace MDMS.API.RequestHandling;

public sealed class CommandPublisher(IServiceScopeFactory scopes, IConfiguration config, ILogger<CommandPublisher> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var pending = db.Set<MeterCommand>().Where(c => c.Status == "Pending");
                var ids = await pending.OrderBy(c => c.Request.CreatedUtc).ThenBy(c => c.Id)
                    .Select(c => c.Id).Take(100).ToListAsync(ct);
                if (ids.Count > 0)
                {
                    await using var connection = await CommandBroker.ConnectAsync(config, ct);
                    await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), ct);
                    await CommandBroker.DeclareAsync(channel, ct);
                    foreach (var id in ids)
                    {
                        await channel.BasicPublishAsync(CommandBroker.Exchange, CommandBroker.RoutingKey, true,
                            new BasicProperties { Persistent = true }, id.ToByteArray(), ct);
                        await pending.Where(c => c.Id == id).ExecuteUpdateAsync(
                            s => s.SetProperty(c => c.Status, "Queued"), ct);
                    }
                }
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                log.LogWarning(ex, "Command publication failed. Pending commands will be retried.");
            }
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
        }
    }
}
