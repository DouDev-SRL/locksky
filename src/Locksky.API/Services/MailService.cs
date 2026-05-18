using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Locksky.API.Services;

public class MailService
{
    private readonly IConfiguration _config;

    public MailService(IConfiguration config)
    {
        _config = config;
    }

    public async Task SendOtpAsync(string toEmail, string otp)
    {
        var subject = "Tu código de verificación — Locksky";
        var body = $"""
            <p>Hola,</p>
            <p>Tu código de verificación es:</p>
            <h2 style="letter-spacing: 4px;">{otp}</h2>
            <p>Expira en <strong>10 minutos</strong>. Si no solicitaste este código, ignorá este mail.</p>
            <p>— Locksky</p>
            """;

        await SendAsync(toEmail, subject, body);
    }

    public async Task SendResetConfirmationAsync(string toEmail)
    {
        var subject = "Reset procesado — Locksky";
        var body = """
            <p>Hola,</p>
            <p>Tu solicitud de reset fue procesada correctamente. El sistema externo debería reflejar el cambio en los próximos minutos.</p>
            <p>Si no reconocés esta acción, contactá a tu administrador de inmediato.</p>
            <p>— Locksky</p>
            """;

        await SendAsync(toEmail, subject, body);
    }

    private async Task SendAsync(string toEmail, string subject, string htmlBody)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_config["Mail:FromName"], _config["Mail:From"]));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };

        using var client = new SmtpClient();
        await client.ConnectAsync(_config["Mail:Host"], int.Parse(_config["Mail:Port"]!), SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(_config["Mail:Username"], _config["Mail:Password"]);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}
