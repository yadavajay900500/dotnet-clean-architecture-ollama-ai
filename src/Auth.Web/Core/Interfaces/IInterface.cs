using Auth.Web.Core.Entities;

namespace Auth.Web.Core.Interfaces;

public interface IUserRepository
{
    Task AddAsync(User user);
    Task AddRegiterAsync(RegisterUser user);
    Task<User?> GetByEmailAsync(string email);
    Task SaveChangesAsync();

}


public interface IAuthService
{
    Task<(bool Success, string Message)> RegisterAsync(string email, string password);
    Task<(bool Success, string Message)> VerifyOtpAsync(string email, string otp);
    Task<(bool Success, string? Token, string? Error)> LoginAsync(string email, string password);
    Task<(bool Success, string Message)> ResendOtpAsync(string email);
}