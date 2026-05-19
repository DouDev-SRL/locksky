using System.ComponentModel.DataAnnotations;
using Locksky.API.Services;
using Locksky.Core.Entities;
using Locksky.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Locksky.API.Controllers;

[ApiController]
[Route("api/reset")]
public class ResetController : ControllerBase
{
    private readonly LockskeyDbContext _db;
    private readonly AuditService _audit;
    private readonly WebhookService _webhook;
    private readonly TokenService _token;
    private readonly MailService _mail;
    private readonly IConfiguration _config;

    public ResetController(LockskeyDbContext db, AuditService audit, WebhookService webhook, TokenService token, MailService mail, IConfiguration config)
    {
        _db = db;
        _audit = audit;
        _webhook = webhook;
        _token = token;
        _mail = mail;
        _config = config;
    }

    [HttpPost("request")]
    [EnableRateLimiting("reset")]
    public async Task<IActionResult> RequestReset([FromBody] ResetRequestDto dto)
    {
        var otp = GenerateOtp();

        var reset = new ResetRequest
        {
            Id = Guid.NewGuid(),
            TargetEmail = dto.Email,
            Status = ResetRequestStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow,
            Otp = new OtpCode
            {
                Id = Guid.NewGuid(),
                CodeHash = BCrypt.Net.BCrypt.HashPassword(otp),
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10)
            }
        };

        _audit.Register("RESET_REQUESTED", "ResetRequest", entityId: reset.Id.ToString(), details: new { targetEmail = dto.Email });
        _db.ResetRequests.Add(reset);
        await _db.SaveChangesAsync();

        await _mail.SendOtpAsync(dto.Email, otp);

        return Ok(new { resetRequestId = reset.Id });
    }

    [HttpPost("validate")]
    public async Task<IActionResult> ValidateOtp([FromBody] ValidateOtpDto dto)
    {
        var reset = await _db.ResetRequests
            .Include(r => r.Otp)
            .FirstOrDefaultAsync(r => r.Id == dto.ResetRequestId
                && r.Status == ResetRequestStatus.Pending);

        if (reset?.Otp is null)
            return NotFound(new { message = "Solicitud no encontrada." });

        if (reset.Otp.ExpiresAt < DateTimeOffset.UtcNow)
        {
            reset.Status = ResetRequestStatus.Expired;
            _audit.Register("OTP_EXPIRED", "ResetRequest", entityId: reset.Id.ToString());
            await _db.SaveChangesAsync();
            return BadRequest(new { message = "El código expiró." });
        }

        if (!BCrypt.Net.BCrypt.Verify(dto.Otp, reset.Otp.CodeHash))
        {
            _audit.Register("OTP_INVALID", "ResetRequest", entityId: reset.Id.ToString());
            await _db.SaveChangesAsync();
            return BadRequest(new { message = "Código incorrecto." });
        }

        reset.Otp.UsedAt = DateTimeOffset.UtcNow;
        reset.Status = ResetRequestStatus.OtpValidated;

        var encryptedToken = _token.Encrypt(
            new { email = reset.TargetEmail, resetId = reset.Id, issuedAt = DateTimeOffset.UtcNow },
            _config["Encryption:Key"]!
        );

        var activeWebhooks = await _db.WebhookEndpoints.Where(w => w.IsActive).ToListAsync();

        var allOk = true;
        foreach (var endpoint in activeWebhooks)
        {
            var dispatched = await _webhook.DispatchAsync(endpoint, dto.Otp, new
            {
                resetRequestId = reset.Id,
                targetEmail = reset.TargetEmail,
                token = encryptedToken
            });

            _audit.Register(
                dispatched ? "WEBHOOK_OK" : "WEBHOOK_FAILED",
                "WebhookEndpoint",
                entityId: endpoint.Id.ToString(),
                details: new { resetRequestId = reset.Id }
            );

            if (!dispatched) allOk = false;
        }

        reset.Status = allOk ? ResetRequestStatus.Completed : ResetRequestStatus.Failed;
        reset.CompletedAt = DateTimeOffset.UtcNow;

        _audit.Register("OTP_VALIDATED", "ResetRequest", entityId: reset.Id.ToString());
        await _db.SaveChangesAsync();

        if (allOk)
            await _mail.SendResetConfirmationAsync(reset.TargetEmail);

        return Ok(new { message = "Identidad verificada, reset en proceso." });
    }

    private static string GenerateOtp() =>
        Random.Shared.Next(100000, 999999).ToString();
}

public record ResetRequestDto([property: Required, EmailAddress] string Email);
public record ValidateOtpDto([property: Required] Guid ResetRequestId, [property: Required, StringLength(6, MinimumLength = 6)] string Otp);
