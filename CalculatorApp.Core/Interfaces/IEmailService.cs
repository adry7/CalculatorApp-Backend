namespace CalculatorApp.Core.Interfaces
{
    public interface IEmailService
    {
        Task<bool> SendEmailVerificationAsync(string email, string firstName, string verificationToken);
        Task<bool> SendWelcomeEmailAsync(string email, string firstName);
        Task<bool> SendPasswordResetEmailAsync(string email, string firstName, string resetToken);
    }
}