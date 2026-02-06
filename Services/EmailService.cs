using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;
using api.Interfaces;

namespace api.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true)
        {
            try
            {
                var smtpServer = _configuration["EmailSettings:SmtpServer"];
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"]);
                var senderEmail = _configuration["EmailSettings:SenderEmail"];
                var senderName = _configuration["EmailSettings:SenderName"];
                var username = _configuration["EmailSettings:Username"];
                var password = _configuration["EmailSettings:Password"];
                var enableSsl = bool.Parse(_configuration["EmailSettings:EnableSsl"]);

                using (var client = new SmtpClient(smtpServer, smtpPort))
                {
                    client.Credentials = new NetworkCredential(username, password);
                    client.EnableSsl = enableSsl;

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(senderEmail, senderName),
                        Subject = subject,
                        Body = body,
                        IsBodyHtml = isHtml
                    };
                    
                    mailMessage.To.Add(toEmail);

                    await client.SendMailAsync(mailMessage);
                    
                    _logger.LogInformation("Email sent successfully to {ToEmail}", toEmail);
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {ToEmail}", toEmail);
                return false;
            }
        }

        public async Task<bool> SendVerificationEmailAsync(string email, string name, string token)
        {
            try
            {
                var appUrl = _configuration["AppSettings:AppUrl"] ?? "https://localhost:5001";
                var verificationUrl = $"{appUrl}/api/account/verify-email?token={Uri.EscapeDataString(token)}";
                
                var subject = "Xác thực email - MinitopCV";
                var body = $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <meta charset='utf-8'>
                        <title>Xác thực email</title>
                    </head>
                    <body style='font-family: Arial, sans-serif; line-height: 1.6;'>
                        <div style='max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 10px;'>
                            <h2 style='color: #2563eb; text-align: center;'>Xác thực email</h2>
                            <p>Xin chào <strong>{name}</strong>,</p>
                            <p>Cảm ơn bạn đã đăng ký tài khoản tại <strong>MinitopCV</strong>.</p>
                            <p>Vui lòng click vào nút bên dưới để xác thực email của bạn:</p>
                            <div style='text-align: center; margin: 30px 0;'>
                                <a href='{verificationUrl}' 
                                   style='background-color: #2563eb; color: white; padding: 12px 24px; 
                                          text-decoration: none; border-radius: 5px; font-weight: bold;'>
                                    Xác thực email
                                </a>
                            </div>
                            <p>Hoặc copy link sau vào trình duyệt:</p>
                            <p style='background-color: #f3f4f6; padding: 10px; border-radius: 5px; 
                                     word-break: break-all; font-size: 14px;'>
                                {verificationUrl}
                            </p>
                            <p>Link xác thực có hiệu lực trong 24 giờ.</p>
                            <p>Nếu bạn không thực hiện đăng ký, vui lòng bỏ qua email này.</p>
                            <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'>
                            <p style='color: #666; font-size: 12px; text-align: center;'>
                                © {DateTime.Now.Year} MinitopCV. All rights reserved.
                            </p>
                        </div>
                    </body>
                    </html>";

                return await SendEmailAsync(email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send verification email to {Email}", email);
                return false;
            }
        }

        public async Task<bool> SendPasswordResetEmailAsync(string email, string name, string token)
        {
            try
            {
                var appUrl = _configuration["AppSettings:AppUrl"] ?? "https://localhost:5001";
                var resetUrl = $"{appUrl}/reset-password?token={Uri.EscapeDataString(token)}";
                
                var subject = "Đặt lại mật khẩu - MinitopCV";
                var body = $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <meta charset='utf-8'>
                        <title>Đặt lại mật khẩu</title>
                    </head>
                    <body style='font-family: Arial, sans-serif; line-height: 1.6;'>
                        <div style='max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 10px;'>
                            <h2 style='color: #dc2626; text-align: center;'>Đặt lại mật khẩu</h2>
                            <p>Xin chào <strong>{name}</strong>,</p>
                            <p>Chúng tôi đã nhận được yêu cầu đặt lại mật khẩu cho tài khoản của bạn.</p>
                            <p>Click vào nút bên dưới để đặt lại mật khẩu:</p>
                            <div style='text-align: center; margin: 30px 0;'>
                                <a href='{resetUrl}' 
                                   style='background-color: #dc2626; color: white; padding: 12px 24px; 
                                          text-decoration: none; border-radius: 5px; font-weight: bold;'>
                                    Đặt lại mật khẩu
                                </a>
                            </div>
                            <p>Hoặc copy link sau vào trình duyệt:</p>
                            <p style='background-color: #f3f4f6; padding: 10px; border-radius: 5px; 
                                     word-break: break-all; font-size: 14px;'>
                                {resetUrl}
                            </p>
                            <p><strong>Lưu ý:</strong> Link đặt lại mật khẩu có hiệu lực trong 1 giờ.</p>
                            <p>Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này.</p>
                            <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'>
                            <p style='color: #666; font-size: 12px; text-align: center;'>
                                © {DateTime.Now.Year} MinitopCV. All rights reserved.
                            </p>
                        </div>
                    </body>
                    </html>";

                return await SendEmailAsync(email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send password reset email to {Email}", email);
                return false;
            }
        }

        public async Task<bool> SendWelcomeEmailAsync(string email, string name, string role)
        {
            try
            {
                var subject = role == "Candidate" 
                    ? "Chào mừng đến với MinitopCV - Ứng viên" 
                    : "Chào mừng đến với MinitopCV - Nhà tuyển dụng";
                
                var roleText = role == "Candidate" ? "ứng viên" : "nhà tuyển dụng";
                
                var body = $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <meta charset='utf-8'>
                        <title>Chào mừng</title>
                    </head>
                    <body style='font-family: Arial, sans-serif; line-height: 1.6;'>
                        <div style='max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 10px;'>
                            <h2 style='color: #059669; text-align: center;'>Chào mừng đến với MinitopCV!</h2>
                            <p>Xin chào <strong>{name}</strong>,</p>
                            <p>Cảm ơn bạn đã đăng ký tài khoản {roleText} tại <strong>MinitopCV</strong>.</p>
                            
                            {(role == "Candidate" ? @"
                            <p><strong>Với tư cách là ứng viên, bạn có thể:</strong></p>
                            <ul>
                                <li>Tạo và quản lý CV chuyên nghiệp</li>
                                <li>Tìm kiếm việc làm phù hợp</li>
                                <li>Ứng tuyển trực tuyến</li>
                                <li>Theo dõi trạng thái ứng tuyển</li>
                            </ul>
                            " : @"
                            <p><strong>Với tư cách là nhà tuyển dụng, bạn có thể:</strong></p>
                            <ul>
                                <li>Đăng tin tuyển dụng</li>
                                <li>Quản lý hồ sơ ứng viên</li>
                                <li>Tìm kiếm ứng viên phù hợp</li>
                                <li>Liên hệ ứng viên trực tiếp</li>
                            </ul>
                            ")}
                            
                            <div style='text-align: center; margin: 30px 0;'>
                                <a href='https://minitopcv.com/login' 
                                   style='background-color: #059669; color: white; padding: 12px 24px; 
                                          text-decoration: none; border-radius: 5px; font-weight: bold;'>
                                    Đăng nhập ngay
                                </a>
                            </div>
                            
                            <p>Nếu bạn cần hỗ trợ, vui lòng liên hệ: support@minitopcv.com</p>
                            <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'>
                            <p style='color: #666; font-size: 12px; text-align: center;'>
                                © {DateTime.Now.Year} MinitopCV. All rights reserved.
                            </p>
                        </div>
                    </body>
                    </html>";

                return await SendEmailAsync(email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send welcome email to {Email}", email);
                return false;
            }
        }
    }
}