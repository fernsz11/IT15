using System.Net;
using System.Net.Mail;

namespace IT15_HotelSafe.Services
{
    public class EmailSettings
    {
        public string SmtpServer { get; set; } = string.Empty;
        public int SmtpPort { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string SenderEmail { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool EnableSsl { get; set; }
    }

    public class EmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(EmailSettings settings, ILogger<EmailService> logger)
        {
            _settings = settings;
            _logger = logger;
        }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true)
        {
            try
            {
                using var client = new SmtpClient(_settings.SmtpServer, _settings.SmtpPort)
                {
                    Credentials = new NetworkCredential(_settings.Username, _settings.Password),
                    EnableSsl = _settings.EnableSsl
                };

                var message = new MailMessage
                {
                    From = new MailAddress(_settings.SenderEmail, _settings.SenderName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = isHtml
                };
                message.To.Add(toEmail);

                await client.SendMailAsync(message);
                _logger.LogInformation("Email sent successfully to {Email}", toEmail);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Email}", toEmail);
                return false;
            }
        }

        public async Task<bool> SendNotificationEmailAsync(string toEmail, string userName, string notificationMessage)
        {
            var subject = "HotelSafe Pro - New Notification";
            var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f4f6f9; margin: 0; padding: 0; }}
        .container {{ max-width: 600px; margin: 30px auto; background: #fff; border-radius: 8px; box-shadow: 0 2px 8px rgba(0,0,0,0.1); overflow: hidden; }}
        .header {{ background: linear-gradient(135deg, #1a237e, #283593); color: #fff; padding: 24px; text-align: center; }}
        .header h1 {{ margin: 0; font-size: 22px; }}
        .body {{ padding: 30px; color: #333; }}
        .notification-box {{ background: #e8eaf6; border-left: 4px solid #1a237e; padding: 16px; border-radius: 4px; margin: 20px 0; font-size: 15px; }}
        .footer {{ background: #f4f6f9; padding: 16px; text-align: center; font-size: 12px; color: #888; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>🏨 HotelSafe Pro</h1>
        </div>
        <div class='body'>
            <p>Hello <strong>{userName}</strong>,</p>
            <p>You have a new notification:</p>
            <div class='notification-box'>
                {notificationMessage}
            </div>
            <p>Please log in to <a href='http://hotelsafe.runasp.net'>HotelSafe Pro</a> to view more details.</p>
        </div>
        <div class='footer'>
            <p>&copy; {DateTime.Now.Year} HotelSafe Pro. All rights reserved.</p>
            <p>This is an automated notification. Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<bool> SendPasswordResetEmailAsync(string toEmail, string userName, string newPassword)
        {
            var subject = "HotelSafe Pro - Password Reset";
            var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f4f6f9; margin: 0; padding: 0; }}
        .container {{ max-width: 600px; margin: 30px auto; background: #fff; border-radius: 8px; box-shadow: 0 2px 8px rgba(0,0,0,0.1); overflow: hidden; }}
        .header {{ background: linear-gradient(135deg, #b71c1c, #c62828); color: #fff; padding: 24px; text-align: center; }}
        .header h1 {{ margin: 0; font-size: 22px; }}
        .body {{ padding: 30px; color: #333; }}
        .password-box {{ background: #fff3e0; border-left: 4px solid #e65100; padding: 16px; border-radius: 4px; margin: 20px 0; font-size: 15px; }}
        .password-box strong {{ font-size: 18px; color: #e65100; }}
        .footer {{ background: #f4f6f9; padding: 16px; text-align: center; font-size: 12px; color: #888; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>🔑 Password Reset</h1>
        </div>
        <div class='body'>
            <p>Hello <strong>{userName}</strong>,</p>
            <p>Your password has been reset by an administrator. Your new temporary password is:</p>
            <div class='password-box'>
                <strong>{newPassword}</strong>
            </div>
            <p>Please log in at <a href='http://hotelsafe.runasp.net'>HotelSafe Pro</a> and change your password as soon as possible.</p>
        </div>
        <div class='footer'>
            <p>&copy; {DateTime.Now.Year} HotelSafe Pro. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, subject, body);
        }
    }
}
