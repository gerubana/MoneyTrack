using System.ComponentModel.DataAnnotations;
using MoneyTrack.Api.Models;

namespace MoneyTrack.Api.Contracts;

public sealed class TransactionRequest : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int CategoryId { get; init; }

    [Range(typeof(decimal), "0.01", "999999999999.99")]
    public decimal Amount { get; init; }

    [Required]
    public DateOnly? Date { get; init; }

    public TimeOnly? Time { get; init; }

    [StringLength(500)]
    public string? Note { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (decimal.Round(Amount, 2) != Amount)
            yield return new ValidationResult("Amount must have at most two decimal places.", [nameof(Amount)]);

        if (Date is { Year: < 1000 })
            yield return new ValidationResult("Date must be between 1000-01-01 and 9999-12-31.", [nameof(Date)]);
    }
}

public sealed class TransactionQuery : IValidatableObject
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }

    [Range(1, int.MaxValue)]
    public int? CategoryId { get; init; }

    [EnumDataType(typeof(TransactionType))]
    public TransactionType? Type { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From is { Year: < 1000 } || To is { Year: < 1000 })
            yield return new ValidationResult("Dates must be at least 1000-01-01.", [nameof(From), nameof(To)]);

        if (From.HasValue && To.HasValue && From > To)
            yield return new ValidationResult("From must be on or before To.", [nameof(From), nameof(To)]);
    }
}

public sealed record TransactionResponse(
    int Id, int CategoryId, string CategoryName, TransactionType Type,
    decimal Amount, DateOnly Date, string? Note, string CategoryIcon, TimeOnly? Time);

public sealed record SummaryResponse(decimal Income, decimal Expense, decimal Balance);

public sealed record TransactionPage(List<TransactionResponse> Items, bool HasMore);

public sealed record LedgerDashboard(List<CategoryResponse> Categories, TransactionPage Page, SummaryResponse Summary);
