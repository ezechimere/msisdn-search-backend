using MsisdnSearchApi.DTOs;

namespace MsisdnSearchApi.Services;

public interface IAuthService
{
    Task<LoginResponseDto?> AuthenticateAsync(string username, string password);
    string GenerateJwtToken(string username, string role);
    bool ValidatePassword(string password, string hashedPassword);
    string HashPassword(string password);
}