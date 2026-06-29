using System.Net;
using System.Net.Mail;

namespace STMPromoters.Web.Services;

public class EmailOtpSender
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailOtpSender> _logger;

    public EmailOtpSender(IConfiguration configuration, ILogger<EmailOtpSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> SendOtpAsync(string email, string otp, string purpose)
    {
        var host = _configuration["Smtp:Host"];
        var from = _configuration["Smtp:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
        {
            _logger.LogWarning("SMTP is not configured. Email OTP for {Purpose} was generated for {Email}, but no email was sent.", purpose, MaskEmail(email));
            return false;
        }

        using var client = new SmtpClient(host, _configuration.GetValue<int>("Smtp:Port", 587))
        {
            EnableSsl = _configuration.GetValue<bool>("Smtp:EnableSsl", true)
        };

        var username = _configuration["Smtp:Username"];
        var password = _configuration["Smtp:Password"];
        if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
            client.Credentials = new NetworkCredential(username, password);

        using var message = new MailMessage(from, email)
        {
            Subject = "STM Promoters email verification OTP",
            Body = $"Your STM Promoters OTP is {otp}. It expires in 10 minutes.",
            IsBodyHtml = false
        };

        try
        {
            await client.SendMailAsync(message);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to send email OTP for {Purpose} to {Email}.", purpose, MaskEmail(email));
            return false;
        }
    }

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at <= 1 ? "***" : $"{email[0]}***{email[at..]}";
    }
}
