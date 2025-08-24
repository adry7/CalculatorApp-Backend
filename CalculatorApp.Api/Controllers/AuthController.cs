using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CalculatorApp.Core.DTOs;
using CalculatorApp.Core.Interfaces;
using System.Security.Claims;

namespace CalculatorApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IAuthService authService, ILogger<AuthController> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        /// <summary>
        /// Register a new user
        /// </summary>
        /// <param name="registerDto">User registration data</param>
        /// <returns>Authentication response with JWT token and refresh token</returns>
        [HttpPost("register")]
        public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Register([FromBody] RegisterDto registerDto)
        {
            try
            {
                _logger.LogInformation("User registration attempt for email: {Email}", registerDto.Email);

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .SelectMany(x => x.Value!.Errors)
                        .Select(x => x.ErrorMessage)
                        .ToList();

                    return BadRequest(ApiResponseDto<AuthResponseDto>.ErrorResponse(
                        "Validation failed", errors));
                }

                var result = await _authService.RegisterAsync(registerDto);

                if (result.Success)
                {
                    _logger.LogInformation("User registered successfully: {Email}", registerDto.Email);
                    return Ok(result);
                }

                _logger.LogWarning("User registration failed for email: {Email}. Reason: {Message}", 
                    registerDto.Email, result.Message);
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during user registration for email: {Email}", 
                    registerDto.Email);
                return StatusCode(500, ApiResponseDto<AuthResponseDto>.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Authenticate user and return JWT token with refresh token
        /// </summary>
        /// <param name="loginDto">User login credentials</param>
        /// <returns>Authentication response with JWT token and refresh token</returns>
        [HttpPost("login")]
        public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Login([FromBody] LoginDto loginDto)
        {
            try
            {
                _logger.LogInformation("Login attempt for email: {Email}", loginDto.Email);

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .SelectMany(x => x.Value!.Errors)
                        .Select(x => x.ErrorMessage)
                        .ToList();

                    return BadRequest(ApiResponseDto<AuthResponseDto>.ErrorResponse(
                        "Validation failed", errors));
                }

                var result = await _authService.LoginAsync(loginDto);

                if (result.Success)
                {
                    _logger.LogInformation("User logged in successfully: {Email}", loginDto.Email);
                    return Ok(result);
                }

                _logger.LogWarning("Login failed for email: {Email}. Reason: {Message}", 
                    loginDto.Email, result.Message);
                return Unauthorized(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during login for email: {Email}", loginDto.Email);
                return StatusCode(500, ApiResponseDto<AuthResponseDto>.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Refresh access token using refresh token
        /// </summary>
        /// <param name="request">Refresh token request</param>
        /// <returns>New authentication tokens</returns>
        [HttpPost("refresh-token")]
        public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> RefreshToken([FromBody] RefreshTokenRequestDto request)
        {
            try
            {
                _logger.LogInformation("Token refresh attempt");

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .SelectMany(x => x.Value!.Errors)
                        .Select(x => x.ErrorMessage)
                        .ToList();

                    return BadRequest(ApiResponseDto<AuthResponseDto>.ErrorResponse(
                        "Validation failed", errors));
                }

                var result = await _authService.RefreshTokenAsync(request);

                if (result.Success)
                {
                    _logger.LogInformation("Token refreshed successfully");
                    return Ok(result);
                }

                _logger.LogWarning("Token refresh failed. Reason: {Message}", result.Message);
                return Unauthorized(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during token refresh");
                return StatusCode(500, ApiResponseDto<AuthResponseDto>.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Revoke refresh token
        /// </summary>
        /// <param name="request">Revoke token request</param>
        /// <returns>Revoke operation result</returns>
        [HttpPost("revoke-token")]
        public async Task<ActionResult<ApiResponseDto>> RevokeToken([FromBody] RevokeTokenRequestDto request)
        {
            try
            {
                _logger.LogInformation("Token revoke attempt");

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .SelectMany(x => x.Value!.Errors)
                        .Select(x => x.ErrorMessage)
                        .ToList();

                    return BadRequest(ApiResponseDto.ErrorResponse("Validation failed", errors));
                }

                var ipAddress = GetIpAddress();
                var result = await _authService.RevokeTokenAsync(request, ipAddress);

                if (result.Success)
                {
                    _logger.LogInformation("Token revoked successfully");
                    return Ok(result);
                }

                _logger.LogWarning("Token revoke failed. Reason: {Message}", result.Message);
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during token revoke");
                return StatusCode(500, ApiResponseDto.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Verify user's email address
        /// </summary>
        /// <param name="verifyEmailDto">Email verification token</param>
        /// <returns>Verification result</returns>
        [HttpPost("verify-email")]
        public async Task<ActionResult<ApiResponseDto>> VerifyEmail([FromBody] VerifyEmailDto verifyEmailDto)
        {
            try
            {
                _logger.LogInformation("Email verification attempt for token: {Token}", 
                    verifyEmailDto.Token[..Math.Min(8, verifyEmailDto.Token.Length)]);

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .SelectMany(x => x.Value!.Errors)
                        .Select(x => x.ErrorMessage)
                        .ToList();

                    return BadRequest(ApiResponseDto.ErrorResponse("Validation failed", errors));
                }

                var result = await _authService.VerifyEmailAsync(verifyEmailDto.Token);

                if (result.Success)
                {
                    _logger.LogInformation("Email verified successfully for token: {Token}", 
                        verifyEmailDto.Token[..Math.Min(8, verifyEmailDto.Token.Length)]);
                    return Ok(result);
                }

                _logger.LogWarning("Email verification failed for token: {Token}. Reason: {Message}", 
                    verifyEmailDto.Token[..Math.Min(8, verifyEmailDto.Token.Length)], result.Message);
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during email verification");
                return StatusCode(500, ApiResponseDto.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Change user password
        /// </summary>
        /// <param name="changePasswordDto">Password change request</param>
        /// <returns>Change password result</returns>
        [HttpPost("change-password")]
        [Authorize]
        public async Task<ActionResult<ApiResponseDto>> ChangePassword([FromBody] ChangePasswordDto changePasswordDto)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                {
                    return Unauthorized(ApiResponseDto.ErrorResponse("Invalid user token"));
                }

                _logger.LogInformation("Password change attempt for user {UserId}", userId);

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .SelectMany(x => x.Value!.Errors)
                        .Select(x => x.ErrorMessage)
                        .ToList();

                    return BadRequest(ApiResponseDto.ErrorResponse("Validation failed", errors));
                }

                var result = await _authService.ChangePasswordAsync(userId.Value, changePasswordDto);

                if (result.Success)
                {
                    _logger.LogInformation("Password changed successfully for user {UserId}", userId);
                    return Ok(result);
                }

                _logger.LogWarning("Password change failed for user {UserId}. Reason: {Message}", 
                    userId, result.Message);
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during password change for user {UserId}", GetCurrentUserId());
                return StatusCode(500, ApiResponseDto.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Get current authenticated user's profile
        /// </summary>
        /// <returns>User profile information</returns>
        [HttpGet("profile")]
        [Authorize]
        public async Task<ActionResult<ApiResponseDto<UserProfileDto>>> GetProfile()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                {
                    return Unauthorized(ApiResponseDto<UserProfileDto>.ErrorResponse("Invalid user token"));
                }

                _logger.LogInformation("Profile retrieval request for user {UserId}", userId);

                var result = await _authService.GetProfileAsync(userId.Value);

                if (result.Success)
                {
                    _logger.LogInformation("Profile retrieved successfully for user {UserId}", userId);
                    return Ok(result);
                }

                _logger.LogWarning("Profile retrieval failed for user {UserId}. Reason: {Message}", 
                    userId, result.Message);
                return NotFound(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during profile retrieval for user {UserId}", GetCurrentUserId());
                return StatusCode(500, ApiResponseDto<UserProfileDto>.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Update user profile
        /// </summary>
        /// <param name="updateProfileDto">Profile update data</param>
        /// <returns>Updated profile information</returns>
        [HttpPut("profile")]
        [Authorize]
        public async Task<ActionResult<ApiResponseDto<UserProfileDto>>> UpdateProfile([FromBody] UpdateProfileDto updateProfileDto)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                {
                    return Unauthorized(ApiResponseDto<UserProfileDto>.ErrorResponse("Invalid user token"));
                }

                _logger.LogInformation("Profile update attempt for user {UserId}", userId);

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .SelectMany(x => x.Value!.Errors)
                        .Select(x => x.ErrorMessage)
                        .ToList();

                    return BadRequest(ApiResponseDto<UserProfileDto>.ErrorResponse("Validation failed", errors));
                }

                var result = await _authService.UpdateProfileAsync(userId.Value, updateProfileDto);

                if (result.Success)
                {
                    _logger.LogInformation("Profile updated successfully for user {UserId}", userId);
                    return Ok(result);
                }

                _logger.LogWarning("Profile update failed for user {UserId}. Reason: {Message}", 
                    userId, result.Message);
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during profile update for user {UserId}", GetCurrentUserId());
                return StatusCode(500, ApiResponseDto<UserProfileDto>.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Get current authenticated user's information (legacy endpoint)
        /// </summary>
        /// <returns>User information</returns>
        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<ApiResponseDto<object>>> GetCurrentUser()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                {
                    return Unauthorized(ApiResponseDto<object>.ErrorResponse("Invalid user token"));
                }

                var user = await _authService.GetUserByIdAsync(userId.Value);
                if (user == null)
                {
                    return NotFound(ApiResponseDto<object>.ErrorResponse("User not found"));
                }

                var userInfo = new
                {
                    user.Id,
                    user.FirstName,
                    user.LastName,
                    user.Email,
                    user.FullName,
                    user.IsEmailVerified,
                    user.CreatedAt,
                    user.UpdatedAt
                };

                return Ok(ApiResponseDto<object>.SuccessResponse(userInfo, "User information retrieved successfully"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving current user information");
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Health check endpoint for authentication service
        /// </summary>
        /// <returns>Service health status</returns>
        [HttpGet("health")]
        public ActionResult<ApiResponseDto> HealthCheck()
        {
            return Ok(ApiResponseDto.SuccessResponse("Authentication service is healthy"));
        }

        private int? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out int userId) ? userId : null;
        }

        private string GetIpAddress()
        {
            return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        }
    }
}