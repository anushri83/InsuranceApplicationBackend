using System.Net;
using System.Net.Mail;
using Insurance.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Insurance.Application.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendOtpEmailAsync(string email, string otp)
    {
        var smtp = _configuration.GetSection("Smtp");
        var host = smtp["Host"];
        var username = smtp["Username"];
        var password = smtp["Password"];
        var fromAddress = smtp["FromAddress"] ?? username;

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fromAddress))
        {
            throw new InvalidOperationException("SMTP email settings are not configured.");
        }

        if (!int.TryParse(smtp["Port"], out var port))
        {
            port = 587;
        }

        using var message = new MailMessage
        {
            From = new MailAddress(fromAddress, smtp["FromName"] ?? "Insurance Application"),
            Subject = "Your password reset OTP",
            Body = $"Your password reset OTP is: {otp}\n\nThis OTP expires in 1 minute.",
            IsBodyHtml = false
        };
        message.To.Add(email);

        using var client = new SmtpClient(host, port)
        {
            Credentials = new NetworkCredential(username, password),
            EnableSsl = !bool.TryParse(smtp["EnableSsl"], out var enableSsl) || enableSsl
        };

        await client.SendMailAsync(message);
    }
}
