using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Selora.Core.Interfaces;
using Selora.Infrastructure.Configuration;

namespace Selora.Infrastructure.Services;

public class SmtpEmailNotifier : IEmailNotifier
{
    private readonly EmailSettings _settings;
    private readonly ILogger<SmtpEmailNotifier> _logger;

    public SmtpEmailNotifier(IOptions<EmailSettings> settings, ILogger<SmtpEmailNotifier> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendDeploymentFailureAsync(
        string shopName,
        string shopSlug,
        int version,
        string errorMessage,
        CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled
            || string.IsNullOrWhiteSpace(_settings.SmtpHost)
            || string.IsNullOrWhiteSpace(_settings.NotifyAddress))
        {
            return;
        }

        using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
        {
            EnableSsl = _settings.UseSsl,
            Credentials = string.IsNullOrWhiteSpace(_settings.Username)
                ? null
                : new NetworkCredential(_settings.Username, _settings.Password)
        };

        var from = string.IsNullOrWhiteSpace(_settings.FromAddress)
            ? _settings.NotifyAddress
            : _settings.FromAddress;

        var message = new MailMessage(from, _settings.NotifyAddress)
        {
            Subject = $"[Selora] Deployment failed — {shopName}",
            Body = $"""
                    Shop: {shopName} ({shopSlug})
                    Version: v{version}
                    Error: {errorMessage}
                    Time: {DateTime.UtcNow:u} UTC
                    """
        };

        await client.SendMailAsync(message, cancellationToken);
        _logger.LogInformation("Sent deployment failure email for {ShopSlug} v{Version}", shopSlug, version);
    }
}
