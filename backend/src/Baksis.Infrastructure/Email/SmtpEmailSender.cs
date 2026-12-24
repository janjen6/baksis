using Baksis.Application.Email;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Baksis.Infrastructure.Email;

internal sealed class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly EmailOptions _options = options.Value;

    public async Task SendAsync(string to, string subject, string body)
    {
        try
        {
            using var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(_options.From));
            message.To.Add(new MailboxAddress(null, to));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body };

            using var timeout = new CancellationTokenSource(Timeout);
            using var client = new SmtpClient();
            var security = _options.UseTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None;
            await client.ConnectAsync(_options.Host, _options.Port, security, timeout.Token);
            if (_options.UserName is not null)
            {
                await client.AuthenticateAsync(_options.UserName, _options.Password, timeout.Token);
            }

            await client.SendAsync(new SendRequest(message), timeout.Token);
            await client.DisconnectAsync(quit: true, timeout.Token);
        }
        catch (Exception exception)
        {
            // The recipient is personal data, so it stays out of the log.
            logger.LogError(exception, "Email \"{Subject}\" was not sent.", subject);
        }
    }
}
