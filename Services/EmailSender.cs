using MailKit.Net.Smtp; 
using MailKit.Security; 
using Microsoft.Extensions.Options;
using MimeKit;
using System.Threading.Tasks; 
using ToDoListApp.Api.Services.Interfaces;

namespace ToDoListApp.Api.Services
{
    public class MailSettings
    {
        public string Mail { get; set; }
        public string DisplayName { get; set; }
        public string Password { get; set; } 
        public string Host { get; set; } = "smtp.gmail.com"; 
        public int Port { get; set; } = 587; 
    }

    public class EmailSender : IEmailSender
    {
        private readonly MailSettings _mailSettings;

        public EmailSender(IOptions<MailSettings> mailSettings)
        {
            _mailSettings = mailSettings.Value;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var emailMessage = new MimeMessage();

            emailMessage.From.Add(new MailboxAddress(_mailSettings.DisplayName, _mailSettings.Mail));
            
            emailMessage.To.Add(MailboxAddress.Parse(email));
            
            emailMessage.Subject = subject;
            
            var bodyBuilder = new BodyBuilder { HtmlBody = htmlMessage };
            emailMessage.Body = bodyBuilder.ToMessageBody();

            using var smtp = new SmtpClient();
            try
            {
                await smtp.ConnectAsync(_mailSettings.Host, _mailSettings.Port, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(_mailSettings.Mail, _mailSettings.Password);
                await smtp.SendAsync(emailMessage);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending email: {ex.Message}");
                throw; 
            }
            finally
            {
                await smtp.DisconnectAsync(true);
            }
        }
    }
}
