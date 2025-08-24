using System.ComponentModel.DataAnnotations;

namespace CalculatorApp.Core.DTOs
{
    public class CalculationRequestDto
    {
        [Required(ErrorMessage = "First operand is required")]
        public decimal FirstOperand { get; set; }

        [Required(ErrorMessage = "Second operand is required")]
        public decimal SecondOperand { get; set; }

        [Required(ErrorMessage = "Operation is required")]
        [RegularExpression(@"^[\+\-\*\/\%]$", ErrorMessage = "Operation must be one of: +, -, *, /, %")]
        public string Operation { get; set; } = string.Empty;
    }

    public class CalculationResponseDto
    {
        public int Id { get; set; }
        public decimal FirstOperand { get; set; }
        public decimal SecondOperand { get; set; }
        public string Operation { get; set; } = string.Empty;
        public decimal Result { get; set; }
        public string Expression { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class CalculationHistoryDto
    {
        public int Id { get; set; }
        public decimal FirstOperand { get; set; }
        public decimal SecondOperand { get; set; }
        public string Operation { get; set; } = string.Empty;
        public decimal Result { get; set; }
        public string Expression { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class PaginatedCalculationHistoryDto
    {
        public List<CalculationHistoryDto> Calculations { get; set; } = new();
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalRecords { get; set; }
        public int PageSize { get; set; }
        public bool HasNextPage { get; set; }
        public bool HasPreviousPage { get; set; }
    }

    public class CalculationHistoryQueryDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than 0")]
        public int Page { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "Page size must be between 1 and 100")]
        public int PageSize { get; set; } = 10;

        public string? Operation { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class DeleteCalculationHistoryDto
    {
        [Required(ErrorMessage = "Calculation IDs are required")]
        [MinLength(1, ErrorMessage = "At least one calculation ID must be provided")]
        public List<int> CalculationIds { get; set; } = new();
    }
}