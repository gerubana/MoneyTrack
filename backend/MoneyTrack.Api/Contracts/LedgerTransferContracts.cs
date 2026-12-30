using System.ComponentModel.DataAnnotations;

namespace MoneyTrack.Api.Contracts;

public sealed record LedgerCsvResponse(string Csv);
public sealed record LedgerImportResponse(int Imported);
public sealed class LedgerImportRequest
{
    [Required, StringLength(2_000_000)]
    public string Csv { get; init; } = string.Empty;
}
