using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Logging;

namespace AuthService.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(IConfiguration config, ILogger<EmailSender> logger)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task SendEmailAsync(string toEmail, string subject, string message)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
                throw new ArgumentException("Recipient email cannot be empty.", nameof(toEmail));

            if (string.IsNullOrWhiteSpace(subject))
                subject = "(No Subject)";

            if (string.IsNullOrWhiteSpace(message))
                message = "No content provided.";

            var email = new MimeMessage();
            email.From.Add(MailboxAddress.Parse(_config["EmailSettings:Sender"]));
            email.To.Add(MailboxAddress.Parse(toEmail));
            email.Subject = subject;
            email.Body = new TextPart("plain") { Text = message };

            try
            {
                using var client = new SmtpClient();

                var host = _config["EmailSettings:SmtpServer"];
                var port = int.TryParse(_config["EmailSettings:Port"], out var parsedPort) ? parsedPort : 587;
                var username = _config["EmailSettings:Username"];
                var password = _config["EmailSettings:Password"];

                if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException("Email settings are not properly configured in appsettings.json.");
                }

                var secure = port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

                await client.ConnectAsync(host, port, secure);
                await client.AuthenticateAsync(username, password);

                await client.SendAsync(email);
                await client.DisconnectAsync(true);

                _logger.LogInformation("✅ Email successfully sent to {Email}", toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to send email to {Email}", toEmail);
                throw new ApplicationException("Email sending failed. Please try again later.", ex);
            }
        }
    }
}
