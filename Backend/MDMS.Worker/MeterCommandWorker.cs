using MDMS.Domain.Entities;
using MDMS.Infrastructure.MeterCommands;
using MDMS.Infrastructure.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace MDMS.Worker;

public sealed class MeterCommandWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<MeterCommandWorker> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var connection = await CommandBroker.ConnectAsync(config, ct);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
                await CommandBroker.DeclareAsync(channel, ct);
                while (!ct.IsCancellationRequested)
                {
                    var delivery = await channel.BasicGetAsync(CommandBroker.Queue, autoAck: false, ct);
                    if (delivery == null)
                    {
                        await Task.Delay(250, ct);
                        continue;
                    }
                    if (delivery.Body.Length != 16)
                    {
                        log.LogWarning("Discarding a message with an invalid command identifier.");
                        await channel.BasicRejectAsync(delivery.DeliveryTag, false, ct);
                        continue;
                    }
                    await ProcessAsync(new Guid(delivery.Body.Span), ct);
                    await channel.BasicAckAsync(delivery.DeliveryTag, false, ct);
                }
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                log.LogWarning(ex, "Command delivery interrupted. Reconnecting in five seconds.");
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }
    }

    private async Task ProcessAsync(Guid id, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var active = db.Set<MeterCommand>().Where(c => c.Id == id && c.Status != "Succeeded" && c.Status != "Failed");
        if (await active.ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, "Processing"), ct) == 0)
            return;

        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                var command = await active.Select(c => new { c.Request.CommandType, c.Meter.IsActive,
                    Reading = c.Meter.Readings.OrderByDescending(r => r.Timestamp).ThenByDescending(r => r.Id)
                        .Select(r => (decimal?)r.Reading).FirstOrDefault() }).SingleOrDefaultAsync(ct);
                if (command == null) return;
                var (status, result) = CommandSimulator.Execute(command.CommandType, command.IsActive, command.Reading);
                await active.ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, status)
                    .SetProperty(c => c.Result, result), ct);
                return;
            }
            catch (Npgsql.NpgsqlException ex) when (ex.IsTransient && !ct.IsCancellationRequested)
            {
                log.LogWarning(ex, "Transient error on attempt {Attempt} for command {Id}.", attempt, id);
                if (attempt < 3) await Task.Delay(TimeSpan.FromSeconds(attempt), ct);
            }
        }
        // A database outage here leaves the delivery unacknowledged for recovery.
        await active.ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, "Failed")
            .SetProperty(c => c.Result, "Processing failed after three attempts."), ct);
    }
}
