using CalculatorApp.Core.DTOs;

namespace CalculatorApp.Core.Interfaces
{
    public interface ICalculatorService
    {
        Task<ApiResponseDto<CalculationResponseDto>> CalculateAsync(CalculationRequestDto request, int userId);
        Task<ApiResponseDto<PaginatedCalculationHistoryDto>> GetCalculationHistoryAsync(
            int userId, CalculationHistoryQueryDto query);
        Task<ApiResponseDto> DeleteCalculationHistoryAsync(int calculationId, int userId);
        Task<ApiResponseDto> DeleteMultipleCalculationHistoryAsync(DeleteCalculationHistoryDto request, int userId);
        Task<ApiResponseDto> ClearAllHistoryAsync(int userId);
        decimal PerformCalculation(decimal firstOperand, decimal secondOperand, string operation);
    }
}