using System.ComponentModel.DataAnnotations;
using Locksky.API.Services;
using Locksky.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Locksky.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly LockskeyDbContext _db;
    private readonly JwtService _jwt;
    private readonly AuditService _audit;

    public AuthController(LockskeyDbContext db, JwtService jwt, AuditService audit)
    {
        _db = db;
        _jwt = jwt;
        _audit = audit;
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            _audit.Register("LOGIN_FAILED", "User", details: new { email = request.Email });
            await _db.SaveChangesAsync();
            return Unauthorized(new { message = "Credenciales inválidas." });
        }

        var token = _jwt.Generate(user);

        _audit.Register("LOGIN_OK", "User", entityId: user.Id.ToString(), userId: user.Id);
        await _db.SaveChangesAsync();

        return Ok(new { token });
    }
}

public record LoginRequest(
    [property: Required, EmailAddress] string Email,
    [property: Required, MinLength(8)] string Password
);
