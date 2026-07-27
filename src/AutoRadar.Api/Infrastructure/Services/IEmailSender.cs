namespace AutoRadar.Api.Infrastructure.Services;

public interface IEmailSender
{
    Task SendEmailAsync(string toEmail, string subject, string htmlMessage);
}

public class LoggerEmailSender : IEmailSender
{
    private readonly ILogger<LoggerEmailSender> _logger;

    public LoggerEmailSender(ILogger<LoggerEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendEmailAsync(string toEmail, string subject, string htmlMessage)
    {
        _logger.LogInformation("Sending email to {ToEmail} with Subject '{Subject}'", toEmail, subject);
        return Task.CompletedTask;
    }
}
