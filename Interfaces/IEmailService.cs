using System.Threading.Tasks;

namespace api.Interfaces
{
    public interface IEmailService
    {
        Task<bool> SendVerificationEmailAsync(string email, string name, string token,string userId);
        Task<bool> SendPasswordResetEmailAsync(string email, string name, string token);
        Task<bool> SendWelcomeEmailAsync(string email, string name, string role);
        Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true);
    }
}