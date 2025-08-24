using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using BCrypt.Net;
using CalculatorApp.Core.DTOs;
using CalculatorApp.Core.Interfaces;
using CalculatorApp.Core.Models;
using CalculatorApp.Infrastructure.Data;

namespace CalculatorApp.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly CalculatorDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;

        public AuthService(
            CalculatorDbContext context, 
            IConfiguration configuration,
            IEmailService emailService)
        {
            _context = context;
            _configuration = configuration;
            _emailService = emailService;
        }

        public async Task<ApiResponseDto<AuthResponseDto>> RegisterAsync(RegisterDto registerDto)
        {
            try
            {
                // Check if user already exists
                var existingUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email.ToLower() == registerDto.Email.ToLower());

                if (existingUser != null)
                {
                    return ApiResponseDto<AuthResponseDto>.ErrorResponse(
                        "User with this email already exists");
                }

                // Generate email verification token
                var verificationToken = GenerateRandomToken();
                var tokenExpiry = DateTime.UtcNow.AddHours(24); // Token expires in 24 hours

                // Create new user
                var user = new User
                {
                    FirstName = registerDto.FirstName,
                    LastName = registerDto.LastName,
                    Email = registerDto.Email.ToLower(),
                    PasswordHash = HashPassword(registerDto.Password),
                    EmailVerificationToken = verificationToken,
                    EmailVerificationTokenExpires = tokenExpiry,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Send verification email
                await _emailService.SendEmailVerificationAsync(
                    user.Email, 
                    user.FirstName, 
                    verificationToken);

                // Generate JWT token and refresh token for the user
                var jwtToken = await GenerateJwtTokenAsync(user);
                var refreshToken = await GenerateRefreshTokenAsync(user.Id);

                var authResponse = new AuthResponseDto
                {
                    UserId = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    Token = jwtToken,
                    RefreshToken = refreshToken.Token,
                    TokenExpires = DateTime.UtcNow.AddMinutes(GetJwtExpiryMinutes()),
                    RefreshTokenExpires = refreshToken.ExpiresAt,
                    IsEmailVerified = user.IsEmailVerified
                };

                return ApiResponseDto<AuthResponseDto>.SuccessResponse(
                    authResponse, 
                    "User registered successfully. Please check your email to verify your account.");
            }
            catch (Exception ex)
            {
                return ApiResponseDto<AuthResponseDto>.ErrorResponse(
                    "An error occurred during registration", 
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto<AuthResponseDto>> LoginAsync(LoginDto loginDto)
        {
            try
            {
                // Find user by email
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email.ToLower() == loginDto.Email.ToLower());

                if (user == null || !VerifyPassword(loginDto.Password, user.PasswordHash))
                {
                    return ApiResponseDto<AuthResponseDto>.ErrorResponse(
                        "Invalid email or password");
                }

                // Revoke existing refresh tokens
                await RevokeActiveRefreshTokensAsync(user.Id);

                // Generate JWT token and refresh token
                var jwtToken = await GenerateJwtTokenAsync(user);
                var refreshToken = await GenerateRefreshTokenAsync(user.Id);

                var authResponse = new AuthResponseDto
                {
                    UserId = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    Token = jwtToken,
                    RefreshToken = refreshToken.Token,
                    TokenExpires = DateTime.UtcNow.AddMinutes(GetJwtExpiryMinutes()),
                    RefreshTokenExpires = refreshToken.ExpiresAt,
                    IsEmailVerified = user.IsEmailVerified
                };

                return ApiResponseDto<AuthResponseDto>.SuccessResponse(
                    authResponse, 
                    "Login successful");
            }
            catch (Exception ex)
            {
                return ApiResponseDto<AuthResponseDto>.ErrorResponse(
                    "An error occurred during login", 
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto<AuthResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request)
        {
            try
            {
                var refreshToken = await _context.RefreshTokens
                    .Include(rt => rt.User)
                    .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken);

                if (refreshToken == null || !refreshToken.IsActive)
                {
                    return ApiResponseDto<AuthResponseDto>.ErrorResponse(
                        "Invalid or expired refresh token");
                }

                // Revoke current token and generate new tokens
                refreshToken.Revoke(reason: "Replaced by new token");
                
                var newJwtToken = await GenerateJwtTokenAsync(refreshToken.User);
                var newRefreshToken = await GenerateRefreshTokenAsync(refreshToken.UserId);

                await _context.SaveChangesAsync();

                var authResponse = new AuthResponseDto
                {
                    UserId = refreshToken.User.Id,
                    FirstName = refreshToken.User.FirstName,
                    LastName = refreshToken.User.LastName,
                    Email = refreshToken.User.Email,
                    Token = newJwtToken,
                    RefreshToken = newRefreshToken.Token,
                    TokenExpires = DateTime.UtcNow.AddMinutes(GetJwtExpiryMinutes()),
                    RefreshTokenExpires = newRefreshToken.ExpiresAt,
                    IsEmailVerified = refreshToken.User.IsEmailVerified
                };

                return ApiResponseDto<AuthResponseDto>.SuccessResponse(
                    authResponse,
                    "Token refreshed successfully");
            }
            catch (Exception ex)
            {
                return ApiResponseDto<AuthResponseDto>.ErrorResponse(
                    "An error occurred while refreshing token",
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto> RevokeTokenAsync(RevokeTokenRequestDto request, string? ipAddress = null)
        {
            try
            {
                var refreshToken = await _context.RefreshTokens
                    .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken);

                if (refreshToken == null || !refreshToken.IsActive)
                {
                    return ApiResponseDto.ErrorResponse("Invalid or expired refresh token");
                }

                refreshToken.Revoke(ipAddress, "Revoked by user");
                await _context.SaveChangesAsync();

                return ApiResponseDto.SuccessResponse("Token revoked successfully");
            }
            catch (Exception ex)
            {
                return ApiResponseDto.ErrorResponse(
                    "An error occurred while revoking token",
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto> VerifyEmailAsync(string token)
        {
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.EmailVerificationToken == token 
                                             && u.EmailVerificationTokenExpires > DateTime.UtcNow);

                if (user == null)
                {
                    return ApiResponseDto.ErrorResponse(
                        "Invalid or expired verification token");
                }

                user.IsEmailVerified = true;
                user.EmailVerificationToken = null;
                user.EmailVerificationTokenExpires = null;
                user.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                // Send welcome email
                await _emailService.SendWelcomeEmailAsync(user.Email, user.FirstName);

                return ApiResponseDto.SuccessResponse(
                    "Email verified successfully");
            }
            catch (Exception ex)
            {
                return ApiResponseDto.ErrorResponse(
                    "An error occurred during email verification", 
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto> ChangePasswordAsync(int userId, ChangePasswordDto changePasswordDto)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return ApiResponseDto.ErrorResponse("User not found");
                }

                if (!VerifyPassword(changePasswordDto.CurrentPassword, user.PasswordHash))
                {
                    return ApiResponseDto.ErrorResponse("Current password is incorrect");
                }

                user.PasswordHash = HashPassword(changePasswordDto.NewPassword);
                user.UpdatedAt = DateTime.UtcNow;

                // Revoke all refresh tokens for security
                await RevokeActiveRefreshTokensAsync(userId);

                await _context.SaveChangesAsync();

                return ApiResponseDto.SuccessResponse("Password changed successfully. Please login again.");
            }
            catch (Exception ex)
            {
                return ApiResponseDto.ErrorResponse(
                    "An error occurred while changing password",
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto<UserProfileDto>> UpdateProfileAsync(int userId, UpdateProfileDto updateProfileDto)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return ApiResponseDto<UserProfileDto>.ErrorResponse("User not found");
                }

                user.FirstName = updateProfileDto.FirstName;
                user.LastName = updateProfileDto.LastName;
                user.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                var profileDto = new UserProfileDto
                {
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    FullName = user.FullName,
                    IsEmailVerified = user.IsEmailVerified,
                    CreatedAt = user.CreatedAt,
                    UpdatedAt = user.UpdatedAt
                };

                return ApiResponseDto<UserProfileDto>.SuccessResponse(
                    profileDto,
                    "Profile updated successfully");
            }
            catch (Exception ex)
            {
                return ApiResponseDto<UserProfileDto>.ErrorResponse(
                    "An error occurred while updating profile",
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto<UserProfileDto>> GetProfileAsync(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return ApiResponseDto<UserProfileDto>.ErrorResponse("User not found");
                }

                var profileDto = new UserProfileDto
                {
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    FullName = user.FullName,
                    IsEmailVerified = user.IsEmailVerified,
                    CreatedAt = user.CreatedAt,
                    UpdatedAt = user.UpdatedAt
                };

                return ApiResponseDto<UserProfileDto>.SuccessResponse(profileDto);
            }
            catch (Exception ex)
            {
                return ApiResponseDto<UserProfileDto>.ErrorResponse(
                    "An error occurred while retrieving profile",
                    new List<string> { ex.Message });
            }
        }

        public async Task<string> GenerateJwtTokenAsync(User user)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings["SecretKey"];
            var issuer = jwtSettings["Issuer"];
            var audience = jwtSettings["Audience"];
            var expiryMinutes = GetJwtExpiryMinutes();

            var key = Encoding.UTF8.GetBytes(secretKey);
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.GivenName, user.FirstName),
                    new Claim(ClaimTypes.Surname, user.LastName),
                    new Claim("IsEmailVerified", user.IsEmailVerified.ToString()),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                }),
                Expires = DateTime.UtcNow.AddMinutes(expiryMinutes),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key), 
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        }

        public async Task<User?> GetUserByIdAsync(int userId)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId);
        }

        public string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
        }

        public bool VerifyPassword(string password, string hash)
        {
            try
            {
                return BCrypt.Net.BCrypt.Verify(password, hash);
            }
            catch
            {
                return false;
            }
        }

        private async Task<RefreshToken> GenerateRefreshTokenAsync(int userId)
        {
            var refreshToken = new RefreshToken
            {
                Token = GenerateRandomToken(),
                UserId = userId,
                ExpiresAt = DateTime.UtcNow.AddDays(7), // Refresh token expires in 7 days
                CreatedAt = DateTime.UtcNow
            };

            _context.RefreshTokens.Add(refreshToken);
            await _context.SaveChangesAsync();

            return refreshToken;
        }

        private async Task RevokeActiveRefreshTokensAsync(int userId)
        {
            var activeTokens = await _context.RefreshTokens
                .Where(rt => rt.UserId == userId && rt.IsActive)
                .ToListAsync();

            foreach (var token in activeTokens)
            {
                token.Revoke(reason: "Replaced by new login");
            }
        }

        private int GetJwtExpiryMinutes()
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            return int.Parse(jwtSettings["ExpiryMinutes"] ?? "15"); // Default 15 minutes
        }

        private string GenerateRandomToken()
        {
            using var rng = RandomNumberGenerator.Create();
            var bytes = new byte[64];
            rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes)
                .Replace("+", "-")
                .Replace("/", "_")
                .Replace("=", "");
        }
    }
}