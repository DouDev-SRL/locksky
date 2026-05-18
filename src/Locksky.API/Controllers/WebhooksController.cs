using System.ComponentModel.DataAnnotations;
using Locksky.Core.Entities;
using Locksky.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Locksky.API.Controllers;

[ApiController]
[Route("api/webhooks")]
[Authorize]
public class WebhooksController : ControllerBase
{
    private readonly LockskeyDbContext _db;

    public WebhooksController(LockskeyDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok(await _db.WebhookEndpoints
            .Where(w => w.IsActive)
            .Select(w => new { w.Id, w.Name, w.Url, w.CreatedAt })
            .ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateWebhookDto dto)
    {
        var endpoint = new WebhookEndpoint
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Url = dto.Url,
            SecretHash = BCrypt.Net.BCrypt.HashPassword(dto.Secret),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _db.WebhookEndpoints.Add(endpoint);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(List), new { id = endpoint.Id }, new { endpoint.Id, endpoint.Name, endpoint.Url });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        var endpoint = await _db.WebhookEndpoints.FindAsync(id);

        if (endpoint is null) return NotFound();

        endpoint.IsActive = false;
        await _db.SaveChangesAsync();

        return NoContent();
    }
}

public record CreateWebhookDto(
    [property: Required, StringLength(100, MinimumLength = 2)] string Name,
    [property: Required, Url] string Url,
    [property: Required, MinLength(16)] string Secret
);
