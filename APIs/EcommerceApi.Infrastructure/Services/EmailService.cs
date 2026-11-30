using System.Net;
using System.Net.Mail;
using EcommerceApi.Application.Configuration;
using EcommerceApi.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EcommerceApi.Infrastructure.Services;

public class EmailService(
    IOptions<EmailSettings> emailSettings,
    IOptions<AppSettings> appSettings,
    ILogger<EmailService> logger)
    : IEmailService
{
    private readonly EmailSettings _emailSettings = emailSettings.Value;
    private readonly AppSettings _appSettings = appSettings.Value;

    public async Task SendEmailAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(_emailSettings.SmtpHost))
            throw new InvalidOperationException("SMTP host not configured");
        if (string.IsNullOrEmpty(_emailSettings.SmtpUser))
            throw new InvalidOperationException("SMTP user not configured");
        if (string.IsNullOrEmpty(_emailSettings.SmtpPassword))
            throw new InvalidOperationException("SMTP password not configured");

        var fromEmail = !string.IsNullOrEmpty(_emailSettings.FromEmail) ? _emailSettings.FromEmail : _emailSettings.SmtpUser;

        logger.LogInformation("Attempting to send email to {To} with subject '{Subject}'", to, subject);

        try
        {
            using var client = new SmtpClient(_emailSettings.SmtpHost, _emailSettings.SmtpPort)
            {
                Credentials = new NetworkCredential(_emailSettings.SmtpUser, _emailSettings.SmtpPassword),
                EnableSsl = true
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(fromEmail, _emailSettings.FromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            mailMessage.To.Add(to);

            await client.SendMailAsync(mailMessage, cancellationToken);
            logger.LogInformation("Email sent successfully to {To}", to);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email to {To}", to);
            throw; // Re-throw so the caller knows it failed
        }
    }

    public async Task SendPasswordResetEmailAsync(string to, string resetToken, CancellationToken cancellationToken = default)
    {
        var resetLink = $"{_appSettings.FrontendUrl}/auth/reset-password?token={Uri.EscapeDataString(resetToken)}&email={Uri.EscapeDataString(to)}";

        var subject = "Password Reset Request";
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                    <h2 style='color: #2c3e50;'>Password Reset Request</h2>
                    <p>We received a request to reset your password. Click the button below to set a new password:</p>
                    <p style='text-align: center; margin: 30px 0;'>
                        <a href='{resetLink}' 
                           style='background-color: #3498db; color: white; padding: 12px 30px; 
                                  text-decoration: none; border-radius: 5px; display: inline-block;'>
                            Reset Password
                        </a>
                    </p>
                    <p>This link will expire in 1 hour.</p>
                    <p>If you didn't request a password reset, please ignore this email.</p>
                    <hr style='border: none; border-top: 1px solid #eee; margin: 30px 0;'>
                    <p style='font-size: 12px; color: #999;'>
                        If the button doesn't work, copy and paste this link into your browser:<br>
                        <a href='{resetLink}' style='color: #3498db;'>{resetLink}</a>
                    </p>
                </div>
            </body>
            </html>";

        await SendEmailAsync(to, subject, body, cancellationToken);
    }
}
