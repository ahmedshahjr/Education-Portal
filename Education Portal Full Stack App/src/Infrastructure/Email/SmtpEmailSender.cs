using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Secrets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EducationPortal.Infrastructure.Email;

/// <summary>Sends plain-text email through the SMTP server in <see cref="SmtpOptions"/> (MailKit).</summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly IOptions<SmtpOptions> _options;
    private readonly ISecretProvider _secrets;

    public SmtpEmailSender(IOptions<SmtpOptions> options, ISecretProvider secrets)
    {
        _options = options;
        _secrets = secrets;
    }

    public async Task SendAsync(string toAddress, string subject, string? body, CancellationToken cancellationToken)
    {
        var smtp = _options.Value;
        if (string.IsNullOrWhiteSpace(smtp.Host) || string.IsNullOrWhiteSpace(smtp.FromAddress))
        {
            // Fail closed: nothing is sent, and the outbox records the attempt as failed.
            throw new InvalidOperationException("Email is not configured.");
        }

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(smtp.FromAddress));
        message.To.Add(MailboxAddress.Parse(toAddress));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body ?? string.Empty };

        using var client = new SmtpClient();
        await client.ConnectAsync(smtp.Host, smtp.Port, smtp.UseTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto, cancellationToken);

        if (!string.IsNullOrWhiteSpace(smtp.UserName))
        {
            var password = await _secrets.GetSecretAsync(SecretKey.Platform(SmtpOptions.PasswordSecretName), cancellationToken)
                ?? throw new InvalidOperationException("The SMTP password is not set.");
            await client.AuthenticateAsync(smtp.UserName, password, cancellationToken);
        }

        await client.SendAsync(FormatOptions.Default, new SendRequest(message), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }
}
