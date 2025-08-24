using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using CalculatorApp.Core.Interfaces;
using System.Net;
using System.Net.Mail;

namespace CalculatorApp.Infrastructure.Services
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

        public async Task<bool> SendEmailVerificationAsync(string email, string firstName, string verificationToken)
        {
            var subject = "Verify Your Email - Calculator App";
            var verificationUrl = $"{_configuration["AppSettings:FrontendUrl"]}/verify-email?token={verificationToken}";
            
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
                    <div style='background-color: #f8f9fa; padding: 20px; text-align: center;'>
                        <h1 style='color: #343a40;'>Welcome to Calculator App!</h1>
                    </div>
                    <div style='padding: 20px;'>
                        <p>Hi {firstName},</p>
                        <p>Thank you for registering with Calculator App. Please verify your email address by clicking the button below:</p>
                        <div style='text-align: center; margin: 30px 0;'>
                            <a href='{verificationUrl}' 
                               style='background-color: #007bff; color: white; padding: 12px 24px; 
                                      text-decoration: none; border-radius: 4px; display: inline-block;'>
                                Verify Email Address
                            </a>
                        </div>
                        <p>If the button doesn't work, copy and paste this link into your browser:</p>
                        <p style='word-break: break-all; color: #6c757d;'>{verificationUrl}</p>
                        <p><strong>Note:</strong> This verification link will expire in 24 hours.</p>
                        <p>If you didn't create an account with Calculator App, please ignore this email.</p>
                    </div>
                    <div style='background-color: #f8f9fa; padding: 15px; text-align: center; margin-top: 20px;'>
                        <p style='color: #6c757d; font-size: 12px; margin: 0;'>
                            Calculator App - Your Personal Calculation Assistant
                        </p>
                    </div>
                </body>
                </html>";

            return await SendEmailAsync(email, subject, body);
        }

        public async Task<bool> SendWelcomeEmailAsync(string email, string firstName)
        {
            var subject = "Welcome to Calculator App!";
            
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
                    <div style='background-color: #28a745; padding: 20px; text-align: center;'>
                        <h1 style='color: white;'>Email Verified Successfully!</h1>
                    </div>
                    <div style='padding: 20px;'>
                        <p>Hi {firstName},</p>
                        <p>Congratulations! Your email has been verified successfully.</p>
                        <p>You now have full access to Calculator App features:</p>
                        <ul>
                            <li>Perform calculations with our powerful calculator</li>
                            <li>View and manage your calculation history</li>
                            <li>Access your account from any device</li>
                        </ul>
                        <p>Start calculating now and enjoy the convenience of having your calculation history saved!</p>
                        <div style='text-align: center; margin: 30px 0;'>
                            <a href='{_configuration["AppSettings:FrontendUrl"]}/login' 
                               style='background-color: #28a745; color: white; padding: 12px 24px; 
                                      text-decoration: none; border-radius: 4px; display: inline-block;'>
                                Start Calculating
                            </a>
                        </div>
                    </div>
                    <div style='background-color: #f8f9fa; padding: 15px; text-align: center; margin-top: 20px;'>
                        <p style='color: #6c757d; font-size: 12px; margin: 0;'>
                            Calculator App - Your Personal Calculation Assistant
                        </p>
                    </div>
                </body>
                </html>";

            return await SendEmailAsync(email, subject, body);
        }

        public async Task<bool> SendPasswordResetEmailAsync(string email, string firstName, string resetToken)
        {
            var subject = "Password Reset - Calculator App";
            var resetUrl = $"{_configuration["AppSettings:FrontendUrl"]}/reset-password?token={resetToken}";
            
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
                    <div style='background-color: #dc3545; padding: 20px; text-align: center;'>
                        <h1 style='color: white;'>Password Reset Request</h1>
                    </div>
                    <div style='padding: 20px;'>
                        <p>Hi {firstName},</p>
                        <p>We received a request to reset your password for your Calculator App account.</p>
                        <p>Click the button below to reset your password:</p>
                        <div style='text-align: center; margin: 30px 0;'>
                            <a href='{resetUrl}' 
                               style='background-color: #dc3545; color: white; padding: 12px 24px; 
                                      text-decoration: none; border-radius: 4px; display: inline-block;'>
                                Reset Password
                            </a>
                        </div>
                        <p>If the button doesn't work, copy and paste this link into your browser:</p>
                        <p style='word-break: break-all; color: #6c757d;'>{resetUrl}</p>
                        <p><strong>Note:</strong> This password reset link will expire in 1 hour for security reasons.</p>
                        <p>If you didn't request a password reset, please ignore this email. Your password will remain unchanged.</p>
                    </div>
                    <div style='background-color: #f8f9fa; padding: 15px; text-align: center; margin-top: 20px;'>
                        <p style='color: #6c757d; font-size: 12px; margin: 0;'>
                            Calculator App - Your Personal Calculation Assistant
                        </p>
                    </div>
                </body>
                </html>";

            return await SendEmailAsync(email, subject, body);
        }

        private async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            try
            {
                var smtpSettings = _configuration.GetSection("SmtpSettings");
                var fromEmail = smtpSettings["FromEmail"];
                var fromName = smtpSettings["FromName"];
                var smtpServer = smtpSettings["Server"];
                var smtpPort = int.Parse(smtpSettings["Port"] ?? "587");
                var username = smtpSettings["Username"];
                var password = smtpSettings["Password"];
                var enableSsl = bool.Parse(smtpSettings["EnableSsl"] ?? "true");

                using var client = new SmtpClient(smtpServer, smtpPort)
                {
                    EnableSsl = enableSsl,
                    Credentials = new NetworkCredential(username, password)
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, fromName),
                    Subject = subject,
                    Body = htmlBody,
                    IsBodyHtml = true
                };

                mailMessage.To.Add(toEmail);

                await client.SendMailAsync(mailMessage);
                
                _logger.LogInformation("Email sent successfully to {Email} with subject: {Subject}", 
                    toEmail, subject);
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Email} with subject: {Subject}", 
                    toEmail, subject);
                
                return false;
            }
        }
    }
}