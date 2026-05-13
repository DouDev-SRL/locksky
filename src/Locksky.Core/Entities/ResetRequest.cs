namespace Locksky.Core.Entities;

public enum ResetRequestStatus
{
    Pending,
    OtpValidated,
    Completed,
    Failed,
    Expired
}

public class ResetRequest
{
    public Guid Id { get; set; }

    // email del usuario en el sistema externo que necesita el reset
    public string TargetEmail { get; set; } = string.Empty;

    public ResetRequestStatus Status { get; set; } = ResetRequestStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    public Guid? RequestedByUserId { get; set; }
    public User? RequestedByUser { get; set; }

    public OtpCode? Otp { get; set; }

    // TODO: vincular con WebhookEndpoint cuando implementemos el conector
}
