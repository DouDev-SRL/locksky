using Locksky.API.Services;
using Locksky.Core.Entities;
using Locksky.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Locksky.API.Controllers;

[ApiController]
[Route("api/reset")]
public class ResetController : ControllerBase
{
    private readonly LockskeyDbContext _db;
    private readonly AuditService _audit;

    public ResetController(LockskeyDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpPost("request")]
    public async Task<IActionResult> RequestReset([FromBody] ResetRequestDto dto)
    {
        // TODO: día 5 — enviar el OTP por mail acá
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

        // en producción esto no se devuelve, se manda por mail
        return Ok(new { resetRequestId = reset.Id, otp });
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
        _audit.Register("OTP_VALIDATED", "ResetRequest", entityId: reset.Id.ToString());
        await _db.SaveChangesAsync();

        // TODO: día 4 — acá disparamos el webhook con el token temporal
        return Ok(new { message = "Identidad verificada." });
    }

    private static string GenerateOtp() =>
        Random.Shared.Next(100000, 999999).ToString();
}

public record ResetRequestDto(string Email);
public record ValidateOtpDto(Guid ResetRequestId, string Otp);
