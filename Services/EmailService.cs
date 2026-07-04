using System;
using System.Net;
using System.Net.Mail;
using System.Net.Security;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace AttendanceManagementSystem.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string body);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            var smtpServer = _configuration["EmailSettings:SmtpServer"];
            var portStr = _configuration["EmailSettings:Port"];
            var username = _configuration["EmailSettings:Username"];
            var password = _configuration["EmailSettings:Password"];
            var fromEmail = _configuration["EmailSettings:FromEmail"] ?? username;
            var fromName = _configuration["EmailSettings:FromName"] ?? "Attendance System";
            var allowInvalidCertificate = bool.TryParse(_configuration["EmailSettings:AllowInvalidServerCertificate"], out var parsedAllowInvalidCertificate)
                && parsedAllowInvalidCertificate;

            if (string.IsNullOrWhiteSpace(smtpServer) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogError("Email configuration is missing or incomplete.");
                throw new Exception("Email configuration is missing or incomplete.");
            }

            if (!int.TryParse(portStr, out var configuredPort)) configuredPort = 587;
            var connectionAttempts = BuildConnectionAttempts(configuredPort);

            Exception? lastEx = null;

            foreach (var attempt in connectionAttempts)
            {
                try
                {
                    var message = new MimeMessage();
                    message.From.Add(new MailboxAddress(fromName, fromEmail));
                    message.To.Add(MailboxAddress.Parse(toEmail));
                    message.Subject = subject;
                    message.Body = new BodyBuilder { HtmlBody = body }.ToMessageBody();

                    using var client = new MailKit.Net.Smtp.SmtpClient();

                    if (allowInvalidCertificate || _logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
                    {
                        client.ServerCertificateValidationCallback = (s, c, h, e) => true;
                    }

                    _logger.LogInformation("Trying to send email to {Email} via {Smtp}:{Port} using {Secure}", toEmail, smtpServer, attempt.Port, attempt.SecureSocketOptions);

                    await client.ConnectAsync(smtpServer, attempt.Port, attempt.SecureSocketOptions);

                    if (!string.IsNullOrWhiteSpace(username))
                        await client.AuthenticateAsync(username, password);

                    await client.SendAsync(message);
                    await client.DisconnectAsync(true);

                    _logger.LogInformation("Email sent successfully to {Email}", toEmail);
                    return;
                }
                catch (MailKit.Security.AuthenticationException authEx)
                {
                    lastEx = authEx;
                    _logger.LogError(authEx, "Authentication error sending to {Email} via {Port}: {Message}", toEmail, attempt.Port, authEx.Message);
                    break;
                }
                catch (MailKit.Net.Smtp.SmtpCommandException cmdEx)
                {
                    lastEx = cmdEx;
                    _logger.LogError(cmdEx, "SMTP command error sending to {Email} via {Port}: {Message}", toEmail, attempt.Port, cmdEx.Message);
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    _logger.LogError(ex, "Unexpected error sending to {Email} via {Port}: {Message}", toEmail, attempt.Port, ex.Message);
                }
            }

            throw new Exception("Email sending failed after trying multiple ports.", lastEx);
        }

        private static IReadOnlyList<SmtpAttempt> BuildConnectionAttempts(int configuredPort)
        {
            var attempts = new List<SmtpAttempt>();
            AddAttempt(attempts, configuredPort);
            AddAttempt(attempts, 587);
            AddAttempt(attempts, 465);
            AddAttempt(attempts, 25);

            return attempts;
        }

        private static void AddAttempt(List<SmtpAttempt> attempts, int port)
        {
            if (attempts.Exists(a => a.Port == port && a.SecureSocketOptions == GetPreferredSecureOptions(port)))
                return;

            attempts.Add(new SmtpAttempt(port, GetPreferredSecureOptions(port)));

            if (port == 587 || port == 465 || port == 25)
            {
                if (!attempts.Exists(a => a.Port == port && a.SecureSocketOptions == SecureSocketOptions.Auto))
                    attempts.Add(new SmtpAttempt(port, SecureSocketOptions.Auto));
            }
        }

        private static SecureSocketOptions GetPreferredSecureOptions(int port)
        {
            return port switch
            {
                465 => SecureSocketOptions.SslOnConnect,
                25 => SecureSocketOptions.None,
                _ => SecureSocketOptions.StartTls
            };
        }

        private sealed record SmtpAttempt(int Port, SecureSocketOptions SecureSocketOptions);
    }
}
