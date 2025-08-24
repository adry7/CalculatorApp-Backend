using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CalculatorApp.Core.Models
{
    public class CalculationHistory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,6)")]
        public decimal FirstOperand { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,6)")]
        public decimal SecondOperand { get; set; }

        [Required]
        [MaxLength(10)]
        public string Operation { get; set; } = string.Empty; // +, -, *, /, %

        [Required]
        [Column(TypeName = "decimal(18,6)")]
        public decimal Result { get; set; }

        [Required]
        [MaxLength(500)]
        public string Expression { get; set; } = string.Empty; // e.g., "5 + 3 = 8"

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation property
        public virtual User User { get; set; } = null!;

        // Method to generate expression string
        public void GenerateExpression()
        {
            Expression = $"{FirstOperand} {Operation} {SecondOperand} = {Result}";
        }
    }

    // Enum for supported operations
    public enum CalculationOperation
    {
        Addition = 1,
        Subtraction = 2,
        Multiplication = 3,
        Division = 4,
        Modulo = 5
    }

    // Helper class for operation symbols
    public static class OperationSymbols
    {
        public const string Addition = "+";
        public const string Subtraction = "-";
        public const string Multiplication = "*";
        public const string Division = "/";
        public const string Modulo = "%";

        public static string GetSymbol(CalculationOperation operation) => operation switch
        {
            CalculationOperation.Addition => Addition,
            CalculationOperation.Subtraction => Subtraction,
            CalculationOperation.Multiplication => Multiplication,
            CalculationOperation.Division => Division,
            CalculationOperation.Modulo => Modulo,
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };

        public static CalculationOperation GetOperation(string symbol) => symbol switch
        {
            Addition => CalculationOperation.Addition,
            Subtraction => CalculationOperation.Subtraction,
            Multiplication => CalculationOperation.Multiplication,
            Division => CalculationOperation.Division,
            Modulo => CalculationOperation.Modulo,
            _ => throw new ArgumentException($"Unsupported operation symbol: {symbol}")
        };
    }
}