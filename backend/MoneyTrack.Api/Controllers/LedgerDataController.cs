using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Data;
using MoneyTrack.Api.Models;

namespace MoneyTrack.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/ledger-data")]
public sealed class LedgerDataController(MoneyTrackDbContext db) : ControllerBase
{
    private static readonly string[] Header = ["Date", "Type", "Category", "Amount", "Note", "Time", "Icon"];
    private string OwnerId => User.FindFirstValue(JwtRegisteredClaimNames.Sub)!;

    [HttpGet("export")]
    public async Task<ActionResult<LedgerCsvResponse>> Export(CancellationToken cancellationToken)
    {
        var rows = await db.Transactions.AsNoTracking().Where(row => row.Category.UserId == OwnerId)
            .Include(row => row.Category).OrderBy(row => row.Date).ThenBy(row => row.Id).ToListAsync(cancellationToken);
        var csv = new StringBuilder().AppendLine(string.Join(',', Header));
        foreach (var row in rows)
        {
            string[] fields = [row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), row.Category.Type.ToString(),
                row.Category.Name, row.Amount.ToString(CultureInfo.InvariantCulture), row.Note ?? "", row.Time?.ToString("HH:mm:ss") ?? "", row.Category.Icon];
            csv.AppendLine(string.Join(',', fields.Select(Escape)));
        }
        return new LedgerCsvResponse(csv.ToString());
    }

    [HttpPost("import")]
    public async Task<ActionResult<LedgerImportResponse>> Import(LedgerImportRequest request, CancellationToken cancellationToken)
    {
        var entries = new List<(DateOnly Date, TransactionType Type, string Category, decimal Amount, string? Note, TimeOnly? Time, string Icon)>();
        try
        {
            using var parser = new TextFieldParser(new StringReader(request.Csv.TrimStart('\uFEFF'))) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false };
            parser.SetDelimiters(",");
            var header = parser.ReadFields();
            if (header is null || !header.Take(5).SequenceEqual(Header.Take(5), StringComparer.OrdinalIgnoreCase) || header.Length < 5 || header.Length > 7 || !header.SequenceEqual(Header.Take(header.Length), StringComparer.OrdinalIgnoreCase))
                return BadRequest("Expected CSV columns Date,Type,Category,Amount,Note[,Time,Icon].");
            while (!parser.EndOfData)
            {
                var fields = parser.ReadFields();
                if (fields is null || fields.Length != header.Length || entries.Count >= 5000) return BadRequest("Invalid CSV row or more than 5000 rows.");
                var category = Unescape(fields[2]).Trim();
                var note = Unescape(fields[4]);
                var icon = fields.Length == 7 ? fields[6] : "category";
                if (!DateOnly.TryParseExact(fields[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) || date.Year < 1000
                    || !Enum.TryParse<TransactionType>(fields[1], true, out var type) || !Enum.IsDefined(type)
                    || !decimal.TryParse(fields[3], NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount < .01m || amount > 999999999999.99m || decimal.Round(amount, 2) != amount
                    || category.Length is 0 or > 80 || note.Length > 500 || icon.Length > 40)
                    return BadRequest($"Invalid CSV data on row {entries.Count + 2}.");
                TimeOnly? time = null;
                if (fields.Length >= 6 && fields[5].Length > 0)
                {
                    if (!TimeOnly.TryParse(fields[5], CultureInfo.InvariantCulture, out var parsed)) return BadRequest("Invalid time.");
                    time = parsed;
                }
                entries.Add((date, type, category, amount, note, time, string.IsNullOrWhiteSpace(icon) ? "category" : icon));
            }
        }
        catch (MalformedLineException) { return BadRequest("Invalid CSV quoting."); }
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var categories = await db.Categories.Where(category => category.UserId == OwnerId).ToListAsync(cancellationToken);
        foreach (var entry in entries)
        {
            var category = categories.FirstOrDefault(value => value.Type == entry.Type && string.Equals(value.Name, entry.Category, StringComparison.OrdinalIgnoreCase));
            if (category is null)
            {
                category = new Category { Name = entry.Category, Type = entry.Type, UserId = OwnerId, Icon = entry.Icon };
                categories.Add(category);
                db.Categories.Add(category);
            }
            db.Transactions.Add(new Transaction { Category = category, Date = entry.Date, Amount = entry.Amount, Note = entry.Note, Time = entry.Time });
        }
        try { await db.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken); }
        catch (DbUpdateException) { return Conflict("Import could not be saved. No records were imported."); }
        return new LedgerImportResponse(entries.Count);
    }

    private static string Escape(string value) => "\"" + (value.Length > 0 && "=+-@\t\r'".Contains(value[0]) ? "'" + value : value).Replace("\"", "\"\"") + "\"";
    private static string Unescape(string value) => value.Length > 1 && value[0] == '\'' && "=+-@\t\r'".Contains(value[1]) ? value[1..] : value;
}
