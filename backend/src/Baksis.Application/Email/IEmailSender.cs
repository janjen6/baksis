namespace Baksis.Application.Email;

public interface IEmailSender
{
    /// <summary>
    /// Sends a plain text email. A failure is logged and not thrown, because the user can ask for another email.
    /// </summary>
    Task SendAsync(string to, string subject, string body);
}
