namespace Locksky.Core.Entities;

public class WebhookEndpoint
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;

    // clave de firma HMAC-SHA256, nunca se guarda en texto plano
    public string SecretHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }

    // TODO: agregar soporte para headers personalizados en día 4
}
