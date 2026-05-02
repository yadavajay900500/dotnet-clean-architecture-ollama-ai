using Auth.Web.Core.Entities;
using Auth.Web.Core.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;

namespace Auth.Web.Infrastruture.Services
{
    public class AuthService(IUserRepository userRepo) : IAuthService
    {
        private static string GenerateOtp() =>
        new Random().Next(100000, 999999).ToString();
        public Task<(bool Success, string? Token, string? Error)> LoginAsync(string email, string password)
        {
            throw new NotImplementedException();
        }

        public async Task<(bool Success, string Message)> RegisterAsync(string email, string password)
        {
            var normalizedEmail = email.ToLower().Trim();
            var existing = await userRepo.GetByEmailAsync(normalizedEmail);
            if (existing is not null)
                return (false, "Email is already registered.");

            var otp = GenerateOtp();
            var user = new User
            {
                Email = normalizedEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                OtpCode = otp,
                OtpExpiry = DateTime.UtcNow.AddMinutes(10),
                IsVerified = false
            };
            var registerUser = new RegisterUser
            {
                Email = normalizedEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                OtpCode = otp,
                OtpExpiry = DateTime.UtcNow.AddMinutes(10),
                IsVerified = false
            };

            await userRepo.AddAsync(user);
            await userRepo.AddRegiterAsync(registerUser);
            await userRepo.SaveChangesAsync();

            //try { await emailService.SendOtpEmailAsync(normalizedEmail, otp); }
            //catch (Exception ex)
            //{
            //    logger.LogError(ex, "Email sending failed for {Email}", normalizedEmail);
            //}

            return (true, "Registration successful. Please verify your email with the OTP sent.");
        }

        public Task<(bool Success, string Message)> ResendOtpAsync(string email)
        {
            throw new NotImplementedException();
        }

        public Task<(bool Success, string Message)> VerifyOtpAsync(string email, string otp)
        {
            throw new NotImplementedException();
        }
    }
}
