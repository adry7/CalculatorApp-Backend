using Microsoft.EntityFrameworkCore;
using CalculatorApp.Core.DTOs;
using CalculatorApp.Core.Interfaces;
using CalculatorApp.Core.Models;
using CalculatorApp.Infrastructure.Data;

namespace CalculatorApp.Infrastructure.Services
{
    public class CalculatorService : ICalculatorService
    {
        private readonly CalculatorDbContext _context;

        public CalculatorService(CalculatorDbContext context)
        {
            _context = context;
        }

        public async Task<ApiResponseDto<CalculationResponseDto>> CalculateAsync(
            CalculationRequestDto request, 
            int userId)
        {
            try
            {
                // Validate operation
                if (!IsValidOperation(request.Operation))
                {
                    return ApiResponseDto<CalculationResponseDto>.ErrorResponse(
                        "Invalid operation. Supported operations are: +, -, *, /, %");
                }

                // Check for division by zero
                if ((request.Operation == "/" || request.Operation == "%") && request.SecondOperand == 0)
                {
                    return ApiResponseDto<CalculationResponseDto>.ErrorResponse(
                        $"{(request.Operation == "/" ? "Division" : "Modulo")} by zero is not allowed");
                }

                // Perform calculation
                var result = PerformCalculation(
                    request.FirstOperand, 
                    request.SecondOperand, 
                    request.Operation);

                // Create calculation history entry
                var calculationHistory = new CalculationHistory
                {
                    UserId = userId,
                    FirstOperand = request.FirstOperand,
                    SecondOperand = request.SecondOperand,
                    Operation = request.Operation,
                    Result = result,
                    CreatedAt = DateTime.UtcNow
                };

                // Generate expression string
                calculationHistory.GenerateExpression();

                // Save to database
                _context.CalculationHistories.Add(calculationHistory);
                await _context.SaveChangesAsync();

                // Create response
                var response = new CalculationResponseDto
                {
                    Id = calculationHistory.Id,
                    FirstOperand = calculationHistory.FirstOperand,
                    SecondOperand = calculationHistory.SecondOperand,
                    Operation = calculationHistory.Operation,
                    Result = calculationHistory.Result,
                    Expression = calculationHistory.Expression,
                    CreatedAt = calculationHistory.CreatedAt
                };

                return ApiResponseDto<CalculationResponseDto>.SuccessResponse(
                    response, 
                    "Calculation completed successfully");
            }
            catch (OverflowException)
            {
                return ApiResponseDto<CalculationResponseDto>.ErrorResponse(
                    "The calculation result is too large or too small to be represented");
            }
            catch (DivideByZeroException)
            {
                return ApiResponseDto<CalculationResponseDto>.ErrorResponse(
                    "Division by zero is not allowed");
            }
            catch (Exception ex)
            {
                return ApiResponseDto<CalculationResponseDto>.ErrorResponse(
                    "An error occurred during calculation", 
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto<PaginatedCalculationHistoryDto>> GetCalculationHistoryAsync(
            int userId, 
            CalculationHistoryQueryDto query)
        {
            try
            {
                // Build query
                var queryable = _context.CalculationHistories
                    .Where(c => c.UserId == userId);

                // Apply operation filter
                if (!string.IsNullOrEmpty(query.Operation))
                {
                    queryable = queryable.Where(c => c.Operation == query.Operation);
                }

                // Apply date filters
                if (query.FromDate.HasValue)
                {
                    queryable = queryable.Where(c => c.CreatedAt >= query.FromDate.Value);
                }

                if (query.ToDate.HasValue)
                {
                    var endDate = query.ToDate.Value.AddDays(1); // Include the entire day
                    queryable = queryable.Where(c => c.CreatedAt < endDate);
                }

                // Get total count
                var totalRecords = await queryable.CountAsync();

                // Calculate pagination
                var totalPages = (int)Math.Ceiling((double)totalRecords / query.PageSize);
                var skip = (query.Page - 1) * query.PageSize;

                // Get paginated data
                var calculations = await queryable
                    .OrderByDescending(c => c.CreatedAt)
                    .Skip(skip)
                    .Take(query.PageSize)
                    .Select(c => new CalculationHistoryDto
                    {
                        Id = c.Id,
                        FirstOperand = c.FirstOperand,
                        SecondOperand = c.SecondOperand,
                        Operation = c.Operation,
                        Result = c.Result,
                        Expression = c.Expression,
                        CreatedAt = c.CreatedAt
                    })
                    .ToListAsync();

                var response = new PaginatedCalculationHistoryDto
                {
                    Calculations = calculations,
                    CurrentPage = query.Page,
                    TotalPages = totalPages,
                    TotalRecords = totalRecords,
                    PageSize = query.PageSize,
                    HasNextPage = query.Page < totalPages,
                    HasPreviousPage = query.Page > 1
                };

                return ApiResponseDto<PaginatedCalculationHistoryDto>.SuccessResponse(
                    response, 
                    "Calculation history retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponseDto<PaginatedCalculationHistoryDto>.ErrorResponse(
                    "An error occurred while retrieving calculation history", 
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto> DeleteCalculationHistoryAsync(int calculationId, int userId)
        {
            try
            {
                var calculation = await _context.CalculationHistories
                    .FirstOrDefaultAsync(c => c.Id == calculationId && c.UserId == userId);

                if (calculation == null)
                {
                    return ApiResponseDto.ErrorResponse(
                        "Calculation not found or you don't have permission to delete it");
                }

                _context.CalculationHistories.Remove(calculation);
                await _context.SaveChangesAsync();

                return ApiResponseDto.SuccessResponse(
                    "Calculation deleted successfully");
            }
            catch (Exception ex)
            {
                return ApiResponseDto.ErrorResponse(
                    "An error occurred while deleting the calculation", 
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto> DeleteMultipleCalculationHistoryAsync(
            DeleteCalculationHistoryDto request, 
            int userId)
        {
            try
            {
                var calculations = await _context.CalculationHistories
                    .Where(c => request.CalculationIds.Contains(c.Id) && c.UserId == userId)
                    .ToListAsync();

                if (!calculations.Any())
                {
                    return ApiResponseDto.ErrorResponse(
                        "No calculations found or you don't have permission to delete them");
                }

                var deletedCount = calculations.Count;
                var requestedCount = request.CalculationIds.Count;

                _context.CalculationHistories.RemoveRange(calculations);
                await _context.SaveChangesAsync();

                var message = deletedCount == requestedCount
                    ? $"Successfully deleted {deletedCount} calculation(s)"
                    : $"Successfully deleted {deletedCount} out of {requestedCount} calculation(s). Some calculations may not exist or you don't have permission to delete them.";

                return ApiResponseDto.SuccessResponse(message);
            }
            catch (Exception ex)
            {
                return ApiResponseDto.ErrorResponse(
                    "An error occurred while deleting calculations", 
                    new List<string> { ex.Message });
            }
        }

        public async Task<ApiResponseDto> ClearAllHistoryAsync(int userId)
        {
            try
            {
                var calculations = _context.CalculationHistories
                    .Where(c => c.UserId == userId);

                if (!await calculations.AnyAsync())
                {
                    return ApiResponseDto.SuccessResponse(
                        "No calculation history found to clear");
                }

                _context.CalculationHistories.RemoveRange(calculations);
                var deletedCount = await _context.SaveChangesAsync();

                return ApiResponseDto.SuccessResponse(
                    $"Successfully cleared {deletedCount} calculation(s) from history");
            }
            catch (Exception ex)
            {
                return ApiResponseDto.ErrorResponse(
                    "An error occurred while clearing calculation history", 
                    new List<string> { ex.Message });
            }
        }

        public decimal PerformCalculation(decimal firstOperand, decimal secondOperand, string operation)
        {
            return operation switch
            {
                "+" => firstOperand + secondOperand,
                "-" => firstOperand - secondOperand,
                "*" => firstOperand * secondOperand,
                "/" => firstOperand / secondOperand,
                "%" => firstOperand % secondOperand,
                _ => throw new ArgumentException($"Unsupported operation: {operation}")
            };
        }

        private bool IsValidOperation(string operation)
        {
            return operation switch
            {
                "+" or "-" or "*" or "/" or "%" => true,
                _ => false
            };
        }
    }
}