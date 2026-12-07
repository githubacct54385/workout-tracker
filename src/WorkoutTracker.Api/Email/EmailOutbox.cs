using System.Threading.Channels;

namespace WorkoutTracker.Api.Email;

public sealed record OutgoingEmail(string To, string Subject, string Body);

/// <summary>
/// Sends mail in the background, so a request takes the same time whether or
/// not there was anything to send.
/// </summary>
public sealed partial class EmailOutbox(IEmailSender sender, ILogger<EmailOutbox> logger) : BackgroundService
{
    private readonly Channel<OutgoingEmail> _waiting = Channel.CreateBounded<OutgoingEmail>(
        new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Add(OutgoingEmail email) => _waiting.Writer.TryWrite(email);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in _waiting.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await sender.SendAsync(email.To, email.Subject, email.Body, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Never the body: it holds the reset link.
                LogSendFailed(exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not send an email.")]
    private partial void LogSendFailed(Exception exception);
}
