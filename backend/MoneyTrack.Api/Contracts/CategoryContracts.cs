using System.ComponentModel.DataAnnotations;
using MoneyTrack.Api.Models;

namespace MoneyTrack.Api.Contracts;

public sealed class CategoryRequest
{
    [Required, StringLength(80)]
    public string Name { get; init; } = string.Empty;

    [Required, EnumDataType(typeof(TransactionType))]
    public TransactionType? Type { get; init; }

    [StringLength(40)]
    public string? Icon { get; init; }
}

public sealed record CategoryResponse(int Id, string Name, TransactionType Type, string Icon);
