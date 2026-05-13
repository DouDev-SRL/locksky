namespace Locksky.Core.Entities;

public class OtpCode
{
    public Guid Id { get; set; }
    public Guid ResetRequestId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }

    public ResetRequest ResetRequest { get; set; } = null!;
}
