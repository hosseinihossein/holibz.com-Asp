using MailKit;
using MimeKit;
using MailKit.Net.Smtp;

namespace AspApp.Helpers
{
    public interface IEmailSender
    {
        Task SendEmailAsync(string receiverUserName, string receiverEmail, string subject, string message, CancellationToken cancellationToken);
        void SendEmail(string receiverUserName, string receiverEmail, string subject, string message, CancellationToken cancellationToken);
    }

    public class EmailSender : IEmailSender
    {
        //private readonly IConfiguration configuration;
        private readonly string _sourceAddress;
        private readonly string _sourcePassword;
        private const string _sourceName = "no-reply";
        public EmailSender(IConfiguration configuration)
        {
            _sourceAddress = configuration["EmailSender:Address"]!;
            _sourcePassword = configuration["EmailSender:Password"]!;
        }

        public async Task SendEmailAsync(string receiverUserName, string receiverEmail,
        string subject, string message, CancellationToken cancellationToken = default)
        {
            MimeMessage email = new MimeMessage();
            email.From.Add(new MailboxAddress(_sourceName, _sourceAddress));
            email.To.Add(new MailboxAddress(receiverUserName, receiverEmail));
            email.Subject = subject;
            email.Body = new TextPart(MimeKit.Text.TextFormat.Html)
            {
                Text = message,
            };

            await using var smtp = new SmtpClient();
            await smtp.ConnectAsync("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls, cancellationToken);
            await smtp.AuthenticateAsync(_sourceAddress, _sourcePassword, cancellationToken);
            await smtp.SendAsync(email, cancellationToken);
            await smtp.DisconnectAsync(true, cancellationToken);

        }

        public void SendEmail(string receiverUserName, string receiverEmail,
        string subject, string message, CancellationToken cancellationToken = default)
        {
            MimeMessage email = new MimeMessage();
            email.From.Add(new MailboxAddress(_sourceName, _sourceAddress));
            email.To.Add(new MailboxAddress(receiverUserName, receiverEmail));
            email.Subject = subject;
            email.Body = new TextPart(MimeKit.Text.TextFormat.Html)
            {
                Text = message,
            };

            using var smtp = new SmtpClient();
            smtp.Connect("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls, cancellationToken);
            smtp.Authenticate(_sourceAddress, _sourcePassword, cancellationToken);
            smtp.Send(email, cancellationToken);
            smtp.Disconnect(true, cancellationToken);

        }
    }
}