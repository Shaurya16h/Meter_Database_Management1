using System.Security.Claims;
using MDMS.Application.MeterCommands;
using MDMS.Application.Phase2Contracts;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.PostgreSql;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MDMS.API.Controllers;

[ApiController, Authorize(Policy = "ZoneOrEnterprise"), Route("api/meter-commands")]
public sealed class MeterCommandsController(ApplicationDbContext db) : ControllerBase
{
    private IQueryable<Meter> PermittedMeters()
    {
        if (User.IsInRole(MdmsRoles.EnterpriseAdmin)) return db.Meters;
        return int.TryParse(User.FindFirstValue("zone_id"), out var zone)
            ? db.Meters.Where(m => m.Owner.ZoneId == zone)
            : db.Meters.Where(m => false);
    }

    private IQueryable<BulkCommandRequest> VisibleRequests()
    {
        var permitted = PermittedMeters().Select(m => m.Id);
        return db.Set<BulkCommandRequest>().Where(r => r.Commands.All(c => permitted.Contains(c.MeterId)));
    }

    [HttpPost("bulk")]
    public async Task<IActionResult> Submit(BulkCommandInput input, CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue("profile_id"), out var profileId)) return Forbid();
        if (await PermittedMeters().CountAsync(m => input.MeterIds.Contains(m.Id), ct) != input.MeterIds.Length)
            return Forbid();

        var request = new BulkCommandRequest
        {
            RequestedById = profileId,
            CommandType = input.CommandType,
            Commands = input.MeterIds.Select(id => new MeterCommand { MeterId = id }).ToList()
        };
        db.Add(request);
        await db.SaveChangesAsync(ct);
        return AcceptedAtAction(nameof(Summary), new { requestId = request.Id },
            new { request.Id, request.CommandType, count = request.Commands.Count });
    }

    [HttpGet("{requestId:guid}")]
    public async Task<IActionResult> Summary(Guid requestId, CancellationToken ct)
    {
        var request = await VisibleRequests().Where(r => r.Id == requestId)
            .Select(r => new { r.Id, r.CommandType, r.CreatedUtc, statuses = r.Commands.Select(c => c.Status).ToList() })
            .SingleOrDefaultAsync(ct);
        return request == null ? NotFound() : Ok(new { request.Id, request.CommandType, request.CreatedUtc,
            total = request.statuses.Count, counts = request.statuses.CountBy(s => s).ToDictionary() });
    }

    [HttpGet("{requestId:guid}/commands")]
    public async Task<IActionResult> Commands(Guid requestId, CancellationToken ct)
    {
        var result = await VisibleRequests().Where(r => r.Id == requestId)
            .Select(r => r.Commands.OrderBy(c => c.MeterId)
                .Select(c => new { c.Id, c.MeterId, c.Status, c.Result }).ToList()).SingleOrDefaultAsync(ct);
        return result == null ? NotFound() : Ok(result);
    }
}
