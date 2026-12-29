using System.Net;
using System.Net.Mail;

namespace MyApi.Services;

/// <summary>
/// Provider-agnostic OTP / security notification delivery seam.
/// Automatically switches to <see cref="SmtpOtpDeliveryService"/> when `Smtp:Host` is configured.
/// </summary>
public interface IOtpDeliveryService
{
    Task SendPasswordResetOtpAsync(string email, string otp, CancellationToken ct = default);
}

public sealed class LoggingOtpDeliveryService : IOtpDeliveryService
{
    private readonly ILogger<LoggingOtpDeliveryService> _logger;
    private readonly IHostEnvironment _env;

    public LoggingOtpDeliveryService(ILogger<LoggingOtpDeliveryService> logger, IHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    public Task SendPasswordResetOtpAsync(string email, string otp, CancellationToken ct = default)
    {
        if (_env.IsDevelopment())
        {
            _logger.LogInformation("Development OTP dispatched for domain {EmailDomain}.", email.Split('@').LastOrDefault());
        }
        else
        {
            _logger.LogWarning(
                "No SMTP/SMS provider is configured for IOtpDeliveryService; OTP delivery skipped in {Environment}.",
                _env.EnvironmentName);
        }
        return Task.CompletedTask;
    }
}

/// <summary>
/// Pure .NET SMTP delivery adapter configured via `Smtp:Host`, `Smtp:Port`, `Smtp:From`,
/// `Smtp:Username`, `Smtp:Password`, and `Smtp:EnableSsl`.
/// </summary>
public sealed class SmtpOtpDeliveryService : IOtpDeliveryService
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpOtpDeliveryService> _logger;

    public SmtpOtpDeliveryService(IConfiguration config, ILogger<SmtpOtpDeliveryService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_config["Smtp:Host"]) &&
        !string.IsNullOrWhiteSpace(_config["Smtp:From"]);

    public async Task SendPasswordResetOtpAsync(string email, string otp, CancellationToken ct = default)
    {
        var host = _config["Smtp:Host"];
        var from = _config["Smtp:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
            throw new InvalidOperationException("SMTP delivery requires both Smtp:Host and Smtp:From.");

        var port = int.TryParse(_config["Smtp:Port"], out var parsedPort) ? parsedPort : 587;
        var enableSsl = !bool.TryParse(_config["Smtp:EnableSsl"], out var parsedSsl) || parsedSsl;
        var username = _config["Smtp:Username"];
        var password = _config["Smtp:Password"];

        using var client = new SmtpClient(host, port) { EnableSsl = enableSsl };
        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new NetworkCredential(username, password);

        using var message = new MailMessage(from, email)
        {
            Subject = "NRP Egypt — Password Reset Code",
            Body = $"Your one-time password reset code is: {otp}\nThis code expires in 10 minutes. If you did not request it, ignore this email."
        };

        await client.SendMailAsync(message, ct);
        _logger.LogInformation("SMTP password reset OTP sent to domain {EmailDomain}.", email.Split('@').LastOrDefault());
    }
}
