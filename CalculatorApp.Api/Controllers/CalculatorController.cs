using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CalculatorApp.Core.DTOs;
using CalculatorApp.Core.Interfaces;
using System.Security.Claims;

namespace CalculatorApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // All endpoints require authentication
    public class CalculatorController : ControllerBase
    {
        private readonly ICalculatorService _calculatorService;
        private readonly ILogger<CalculatorController> _logger;

        public CalculatorController(ICalculatorService calculatorService, ILogger<CalculatorController> logger)
        {
            _calculatorService = calculatorService;
            _logger = logger;
        }

        /// <summary>
        /// Perform a calculation and save to history. Supports +, -, *, /, %
        /// </summary>
        /// <param name="request">Calculation request with operands and operation</param>
        /// <returns>Calculation result</returns>
        [HttpPost("calculate")]
        public async Task<ActionResult<ApiResponseDto<CalculationResponseDto>>> Calculate([FromBody] CalculationRequestDto request)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                {
                    return Unauthorized(ApiResponseDto<CalculationResponseDto>.ErrorResponse(
                        "Invalid user token"));
                }

                _logger.LogInformation("Calculation request from user {UserId}: {FirstOperand} {Operation} {SecondOperand}", 
                    userId, request.FirstOperand, request.Operation, request.SecondOperand);

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .SelectMany(x => x.Value!.Errors)
                        .Select(x => x.ErrorMessage)
                        .ToList();

                    return BadRequest(ApiResponseDto<CalculationResponseDto>.ErrorResponse(
                        "Validation failed", errors));
                }

                var result = await _calculatorService.CalculateAsync(request, userId.Value);

                if (result.Success)
                {
                    _logger.LogInformation("Calculation completed successfully for user {UserId}. Result: {Result}", 
                        userId, result.Data?.Result);
                    return Ok(result);
                }

                _logger.LogWarning("Calculation failed for user {UserId}. Reason: {Message}", 
                    userId, result.Message);
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during calculation for user {UserId}", GetCurrentUserId());
                return StatusCode(500, ApiResponseDto<CalculationResponseDto>.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Get paginated and filtered calculation history for the authenticated user
        /// </summary>
        /// <param name="query">Query parameters for filtering and pagination</param>
        /// <returns>Paginated calculation history</returns>
        [HttpGet("history")]
        public async Task<ActionResult<ApiResponseDto<PaginatedCalculationHistoryDto>>> GetHistory([FromQuery] CalculationHistoryQueryDto query)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                {
                    return Unauthorized(ApiResponseDto<PaginatedCalculationHistoryDto>.ErrorResponse(
                        "Invalid user token"));
                }

                _logger.LogInformation("Calculation history request from user {UserId}. Page: {Page}, PageSize: {PageSize}, Operation: {Operation}", 
                    userId, query.Page, query.PageSize, query.Operation ?? "All");

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .SelectMany(x => x.Value!.Errors)
                        .Select(x => x.ErrorMessage)
                        .ToList();

                    return BadRequest(ApiResponseDto<PaginatedCalculationHistoryDto>.ErrorResponse(
                        "Validation failed", errors));
                }

                var result = await _calculatorService.GetCalculationHistoryAsync(userId.Value, query);

                if (result.Success)
                {
                    _logger.LogInformation("Calculation history retrieved successfully for user {UserId}. Total records: {TotalRecords}", 
                        userId, result.Data?.TotalRecords);
                    return Ok(result);
                }

                _logger.LogWarning("Failed to retrieve calculation history for user {UserId}. Reason: {Message}", 
                    userId, result.Message);
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving calculation history for user {UserId}", GetCurrentUserId());
                return StatusCode(500, ApiResponseDto<PaginatedCalculationHistoryDto>.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Delete a specific calculation from history
        /// </summary>
        /// <param name="calculationId">ID of the calculation to delete</param>
        /// <returns>Deletion result</returns>
        [HttpDelete("history/{calculationId}")]
        public async Task<ActionResult<ApiResponseDto>> DeleteCalculation(int calculationId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                {
                    return Unauthorized(ApiResponseDto.ErrorResponse("Invalid user token"));
                }

                _logger.LogInformation("Delete calculation request from user {UserId} for calculation {CalculationId}", 
                    userId, calculationId);

                var result = await _calculatorService.DeleteCalculationHistoryAsync(calculationId, userId.Value);

                if (result.Success)
                {
                    _logger.LogInformation("Calculation {CalculationId} deleted successfully by user {UserId}", 
                        calculationId, userId);
                    return Ok(result);
                }

                _logger.LogWarning("Failed to delete calculation {CalculationId} for user {UserId}. Reason: {Message}", 
                    calculationId, userId, result.Message);
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting calculation {CalculationId} for user {UserId}", 
                    calculationId, GetCurrentUserId());
                return StatusCode(500, ApiResponseDto.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Delete multiple calculations from history
        /// </summary>
        /// <param name="request">List of calculation IDs to delete</param>
        /// <returns>Deletion result</returns>
        [HttpDelete("history/batch")]
        public async Task<ActionResult<ApiResponseDto>> DeleteMultipleCalculations([FromBody] DeleteCalculationHistoryDto request)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                {
                    return Unauthorized(ApiResponseDto.ErrorResponse("Invalid user token"));
                }

                _logger.LogInformation("Delete multiple calculations request from user {UserId} for {Count} calculations", 
                    userId, request.CalculationIds.Count);

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .SelectMany(x => x.Value!.Errors)
                        .Select(x => x.ErrorMessage)
                        .ToList();

                    return BadRequest(ApiResponseDto.ErrorResponse("Validation failed", errors));
                }

                var result = await _calculatorService.DeleteMultipleCalculationHistoryAsync(request, userId.Value);

                if (result.Success)
                {
                    _logger.LogInformation("Multiple calculations deleted successfully by user {UserId}", userId);
                    return Ok(result);
                }

                _logger.LogWarning("Failed to delete multiple calculations for user {UserId}. Reason: {Message}", 
                    userId, result.Message);
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting multiple calculations for user {UserId}", GetCurrentUserId());
                return StatusCode(500, ApiResponseDto.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Clear all calculation history for the authenticated user
        /// </summary>
        /// <returns>Clear operation result</returns>
        [HttpDelete("history")]
        public async Task<ActionResult<ApiResponseDto>> ClearHistory()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                {
                    return Unauthorized(ApiResponseDto.ErrorResponse("Invalid user token"));
                }

                _logger.LogInformation("Clear all calculation history request from user {UserId}", userId);

                var result = await _calculatorService.ClearAllHistoryAsync(userId.Value);

                if (result.Success)
                {
                    _logger.LogInformation("All calculation history cleared successfully for user {UserId}", userId);
                    return Ok(result);
                }

                _logger.LogWarning("Failed to clear calculation history for user {UserId}. Reason: {Message}", 
                    userId, result.Message);
                return BadRequest(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while clearing calculation history for user {UserId}", GetCurrentUserId());
                return StatusCode(500, ApiResponseDto.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Get calculation statistics for the authenticated user
        /// </summary>
        /// <returns>User's calculation statistics</returns>
        [HttpGet("statistics")]
        public async Task<ActionResult<ApiResponseDto<object>>> GetStatistics()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                {
                    return Unauthorized(ApiResponseDto<object>.ErrorResponse("Invalid user token"));
                }

                _logger.LogInformation("Statistics request from user {UserId}", userId);

                // This would typically be implemented in the calculator service
                // For now, returning a placeholder response
                var statistics = new
                {
                    TotalCalculations = 0, // This would be calculated from the database
                    MostUsedOperation = "+", // This would be calculated from the database
                    LastCalculationDate = DateTime.UtcNow,
                    CalculationsToday = 0 // This would be calculated from the database
                };

                return Ok(ApiResponseDto<object>.SuccessResponse(statistics, 
                    "Statistics retrieved successfully"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving statistics for user {UserId}", GetCurrentUserId());
                return StatusCode(500, ApiResponseDto<object>.ErrorResponse(
                    "An internal server error occurred"));
            }
        }

        /// <summary>
        /// Health check endpoint for calculator service
        /// </summary>
        /// <returns>Service health status</returns>
        [HttpGet("health")]
        [AllowAnonymous]
        public ActionResult<ApiResponseDto> HealthCheck()
        {
            return Ok(ApiResponseDto.SuccessResponse("Calculator service is healthy"));
        }

        private int? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out int userId) ? userId : null;
        }
    }
}