using BeTre.Leads.Application.Communication.Delivery;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MimeKit;
using Polly;
using Polly.Retry;

namespace BeTre.Leads.Infrastructure.Email;

public sealed class SmtpEmailDeliveryChannel : IEmailDeliveryChannel
{
    private readonly IConfiguration _cfg;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<SmtpEmailDeliveryChannel> _logger;

    private readonly AsyncRetryPolicy _retry = Policy
        .Handle<EmailDeliveryException>(ex => ex.IsRetryable)
        .WaitAndRetryAsync(new[]
        {
            TimeSpan.FromSeconds(2),
            TimeSpan.FromSeconds(4),
            TimeSpan.FromSeconds(8),
        });

    public SmtpEmailDeliveryChannel(
        IConfiguration cfg,
        IHostEnvironment environment,
        ILogger<SmtpEmailDeliveryChannel> logger)
    {
        _cfg = cfg;
        _environment = environment;
        _logger = logger;
    }

    public async Task DeliverAsync(EmailMessage message, CancellationToken ct)
    {
        message.EnsureDeliverable();

        var mime = ToMimeMessage(message);
        var host = _cfg["SMTP_HOST"];

        if (string.IsNullOrWhiteSpace(host))
        {
            if (_environment.IsDevelopment())
            {
                await SaveDevelopmentMessageAsync(mime, ct);
                return;
            }

            throw new EmailDeliveryException(
                EmailDeliveryFailure.Configuration,
                "SMTP_HOST ausente.");
        }

        var port = int.TryParse(_cfg["SMTP_PORT"], out var p) ? p : 587;
        var user = Required("SMTP_USERNAME");
        var pass = Required("SMTP_PASSWORD");
        var socketOptions = ResolveSocketOptions(port);

        _logger.LogInformation(
            "SMTP - host: {Host}, port: {Port}, security: {Security}, correlation: {Correlation}",
            host,
            port,
            socketOptions,
            message.CorrelationId ?? "-");

        await _retry.ExecuteAsync(async () =>
        {
            try
            {
                using var smtp = new SmtpClient();
                await smtp.ConnectAsync(host, port, socketOptions, ct);
                await smtp.AuthenticateAsync(user, pass, ct);
                await smtp.SendAsync(mime, ct);
                await smtp.DisconnectAsync(true, ct);
            }
            catch (Exception ex) when (ex is not EmailDeliveryException and not OperationCanceledException)
            {
                throw Classify(ex);
            }

            _logger.LogInformation(
                "E-mail entregue (destinatarios: {Count}, correlation: {Correlation})",
                mime.To.Count,
                message.CorrelationId ?? "-");
        });
    }

    private static EmailDeliveryException Classify(Exception ex) => ex switch
    {

        SmtpCommandException cmd when (int)cmd.StatusCode >= 500
            => new EmailDeliveryException(
                EmailDeliveryFailure.Permanent,
                $"SMTP recusou a mensagem ({(int)cmd.StatusCode}).",
                cmd),

        AuthenticationException
            => new EmailDeliveryException(
                EmailDeliveryFailure.Configuration,
                "SMTP recusou a autenticacao.",
                ex),

        SmtpCommandException or SmtpProtocolException or IOException or TimeoutException
        or System.Net.Sockets.SocketException
            => new EmailDeliveryException(
                EmailDeliveryFailure.Transient,
                "Falha transitoria ao entregar e-mail.",
                ex),

        _ => new EmailDeliveryException(
            EmailDeliveryFailure.Permanent,
            "Falha nao classificada ao entregar e-mail.",
            ex),
    };

    private MimeMessage ToMimeMessage(EmailMessage message)
    {
        var mime = new MimeMessage();
        var fromEmail = _cfg["SMTP_FROM_EMAIL"];
        if (string.IsNullOrWhiteSpace(fromEmail))
            throw new InvalidOperationException("SMTP_FROM_EMAIL não configurado.");

        mime.From.Add(new MailboxAddress(
            _cfg["SMTP_FROM_NAME"] ?? "BeTre",
            fromEmail));

        foreach (var to in message.To)
            mime.To.Add(ToMailbox(to));

        foreach (var replyTo in message.ReplyTo)
            mime.ReplyTo.Add(ToMailbox(replyTo));

        mime.Subject = message.Subject;

        if (message.Attachments.Count == 0 && message.HtmlBody is null)
        {
            mime.Body = new TextPart("plain") { Text = message.TextBody! };
            return mime;
        }

        var body = new BodyBuilder
        {
            TextBody = message.TextBody,
            HtmlBody = message.HtmlBody,
        };

        foreach (var attachment in message.Attachments)
        {
            body.Attachments.Add(
                attachment.FileName,
                attachment.Content,
                ContentType.Parse(attachment.ContentType));
        }

        mime.Body = body.ToMessageBody();
        return mime;
    }

    private static MailboxAddress ToMailbox(EmailRecipient recipient)
    {
        try
        {
            return recipient.DisplayName is { Length: > 0 } name
                ? new MailboxAddress(name, recipient.Address)
                : MailboxAddress.Parse(recipient.Address);
        }
        catch (ParseException ex)
        {

            throw new EmailDeliveryException(
                EmailDeliveryFailure.Permanent,
                "Endereco de destinatario invalido.",
                ex);
        }
    }

    private string Required(string key)
        => _cfg[key] is { Length: > 0 } value
            ? value
            : throw new EmailDeliveryException(
                EmailDeliveryFailure.Configuration,
                $"{key} ausente.");

    private async Task SaveDevelopmentMessageAsync(MimeMessage message, CancellationToken ct)
    {
        var pickupDirectory = _cfg["EMAIL_PICKUP_DIRECTORY"];
        if (string.IsNullOrWhiteSpace(pickupDirectory))
            pickupDirectory = Path.Combine(Path.GetTempPath(), "betre-crm-emails");

        Directory.CreateDirectory(pickupDirectory);
        var filePath = Path.Combine(
            pickupDirectory,
            $"{DateTime.UtcNow:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}.eml");

        await using var stream = File.Create(filePath);
        await message.WriteToAsync(stream, ct);

        _logger.LogWarning(
            "SMTP nao configurado em Development. E-mail salvo localmente em {PickupDirectory}.",
            pickupDirectory);
    }

    private SecureSocketOptions ResolveSocketOptions(int port)
    {
        var configured = _cfg["SMTP_SECURITY"]?.Trim().ToLowerInvariant();
        return configured switch
        {
            "ssl" or "ssl/tls" or "ssl-on-connect" => SecureSocketOptions.SslOnConnect,
            "starttls" => SecureSocketOptions.StartTls,
            "auto" => SecureSocketOptions.Auto,
            null or "" when port == 465 => SecureSocketOptions.SslOnConnect,
            null or "" => SecureSocketOptions.StartTls,
            _ => throw new EmailDeliveryException(
                EmailDeliveryFailure.Configuration,
                "SMTP_SECURITY invalido. Use ssl, starttls ou auto."),
        };
    }
}
