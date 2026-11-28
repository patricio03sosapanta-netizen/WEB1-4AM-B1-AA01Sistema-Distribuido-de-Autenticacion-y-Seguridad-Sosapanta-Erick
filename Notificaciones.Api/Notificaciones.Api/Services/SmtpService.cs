using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Notificaciones.Api.Services;

public class SmtpSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool UseSsl { get; set; } = true;
}

public class SmtpService : ISmtpService
{
    private readonly SmtpSettings _s;
    private readonly ILogger<SmtpService> _log;

    public SmtpService(IOptions<SmtpSettings> s, ILogger<SmtpService> log)
    {
        _s = s.Value;
        _log = log;
    }

    public async Task<SmtpResult> SendEmailAsync(string toEmail, string subject, string htmlBody)
    {
        try
        {
            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(_s.DisplayName, _s.FromEmail));
            msg.To.Add(new MailboxAddress("", toEmail));
            msg.Subject = subject;
            msg.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient();

            var socket = _s.Port == 465
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

            await client.ConnectAsync(_s.Host, _s.Port, socket);

            if (!string.IsNullOrEmpty(_s.Username))
                await client.AuthenticateAsync(_s.Username, _s.Password);

            await client.SendAsync(msg);
            await client.DisconnectAsync(true);

            _log.LogInformation("Correo enviado a {Email}", toEmail);
            return new SmtpResult { Success = true };
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Fallo SMTP a {Email}", toEmail);
            return new SmtpResult { Success = false, Error = ex.Message };
        }
    }
}