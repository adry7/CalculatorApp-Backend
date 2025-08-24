using CalculatorApp.Core.DTOs;
using CalculatorApp.Core.Models;

namespace CalculatorApp.Core.Interfaces
{
    public interface IAuthService
    {
        Task<ApiResponseDto<AuthResponseDto>> RegisterAsync(RegisterDto registerDto);
        Task<ApiResponseDto<AuthResponseDto>> LoginAsync(LoginDto loginDto);
        Task<ApiResponseDto<AuthResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request);
        Task<ApiResponseDto> RevokeTokenAsync(RevokeTokenRequestDto request, string? ipAddress = null);
        Task<ApiResponseDto> VerifyEmailAsync(string token);
        Task<ApiResponseDto> ChangePasswordAsync(int userId, ChangePasswordDto changePasswordDto);
        Task<ApiResponseDto<UserProfileDto>> UpdateProfileAsync(int userId, UpdateProfileDto updateProfileDto);
        Task<ApiResponseDto<UserProfileDto>> GetProfileAsync(int userId);
        Task<string> GenerateJwtTokenAsync(User user);
        Task<User?> GetUserByEmailAsync(string email);
        Task<User?> GetUserByIdAsync(int userId);
        string HashPassword(string password);
        bool VerifyPassword(string password, string hash);
    }
}