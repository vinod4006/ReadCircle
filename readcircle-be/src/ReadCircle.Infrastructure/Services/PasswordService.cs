using BCrypt.Net;
using ReadCircle.Core.Interfaces.Infrastructure;

namespace ReadCircle.Infrastructure.Services;

public class PasswordService : IPasswordService
{
    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, BCrypt.Net.BCrypt.GenerateSalt());
    }

    public bool VerifyPassword(string password, string hashedPassword)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
        }
        catch
        {
            return false;
        }
    }
}

public class EmailService : IEmailService
{
    // This is a placeholder implementation
    // In a real application, you would integrate with an email service like SendGrid, AWS SES, etc.
    
    public async Task SendEmailAsync(string to, string subject, string body)
    {
        // Placeholder implementation
        await Task.Delay(100); // Simulate async operation
        
        // In production, implement actual email sending logic
        Console.WriteLine($"Email sent to {to}: {subject}");
    }

    public async Task SendEmailConfirmationAsync(string to, string confirmationLink)
    {
        var subject = "Confirm your ReadCircle account";
        var body = $@"
            <h2>Welcome to ReadCircle!</h2>
            <p>Please confirm your email address by clicking the link below:</p>
            <a href='{confirmationLink}'>Confirm Email</a>
            <p>If you didn't create an account with ReadCircle, please ignore this email.</p>
        ";
        
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendPasswordResetAsync(string to, string resetLink)
    {
        var subject = "Reset your ReadCircle password";
        var body = $@"
            <h2>Password Reset Request</h2>
            <p>You have requested to reset your password. Click the link below to reset it:</p>
            <a href='{resetLink}'>Reset Password</a>
            <p>This link will expire in 24 hours.</p>
            <p>If you didn't request a password reset, please ignore this email.</p>
        ";
        
        await SendEmailAsync(to, subject, body);
    }
}