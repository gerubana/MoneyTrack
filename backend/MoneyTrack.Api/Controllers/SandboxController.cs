using Microsoft.AspNetCore.Mvc;
using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Demo;
using MoneyTrack.Api.Localization;
using MoneyTrack.Api.Models;
using System.Net.Http.Headers;

namespace MoneyTrack.Api.Controllers;

[ApiController]
[Route("api/sandbox")]
public sealed class SandboxController(SandboxStore store) : ControllerBase
{
    [HttpPost("session")]
    [ProducesResponseType(typeof(SandboxTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public IActionResult Session()
    {
        var session = store.Create(UiLanguages.Resolve(null, Request.Headers.AcceptLanguage));
        return session is null ? StatusCode(StatusCodes.Status429TooManyRequests) : Ok(session);
    }

    [HttpGet("categories")]
    [ProducesResponseType(typeof(List<CategoryResponse>), StatusCodes.Status200OK)]
    public IActionResult Categories() => WithLedger(ledger => Ok(ledger.Categories.ToArray()));

    [HttpGet("categories/{id:int}")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
    public IActionResult Category(int id) => WithLedger(ledger =>
        ledger.Categories.Find(category => category.Id == id) is { } category ? Ok(category) : NotFound());

    [HttpPost("categories")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status201Created)]
    public IActionResult CreateCategory(CategoryRequest request) => WithLedger(ledger =>
    {
        var name = request.Name.Trim();
        if (name.Length == 0) return BadRequest("Category name must not be blank.");
        if (ledger.Categories.Count >= 50) return Conflict("Sandbox category limit reached.");
        if (Duplicate(ledger, name, request.Type!.Value)) return Conflict("Category already exists.");
        var category = new CategoryResponse(ledger.NextCategoryId++, name, request.Type.Value, request.Icon ?? "category");
        ledger.Categories.Add(category);
        return CreatedAtAction(nameof(Category), new { id = category.Id }, category);
    });

    [HttpPut("categories/{id:int}")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
    public IActionResult UpdateCategory(int id, CategoryRequest request) => WithLedger(ledger =>
    {
        var index = ledger.Categories.FindIndex(category => category.Id == id);
        if (index < 0) return NotFound();
        var current = ledger.Categories[index];
        var name = request.Name.Trim();
        if (name.Length == 0) return BadRequest("Category name must not be blank.");
        if (current.Type != request.Type) return Conflict("Category type is immutable.");
        if (Duplicate(ledger, name, current.Type, id)) return Conflict("Category already exists.");
        var updated = current with { Name = name, Icon = request.Icon ?? current.Icon };
        ledger.Categories[index] = updated;
        for (var i = 0; i < ledger.Transactions.Count; i++)
        {
            var row = ledger.Transactions[i];
            if (row.CategoryId == id)
                ledger.Transactions[i] = row with { CategoryName = updated.Name, CategoryIcon = updated.Icon };
        }
        return Ok(updated);
    });

    [HttpDelete("categories/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult DeleteCategory(int id) => WithLedger(ledger =>
    {
        if (ledger.Transactions.Any(row => row.CategoryId == id)) return Conflict("The category is used by transactions.");
        return ledger.Categories.RemoveAll(category => category.Id == id) == 1 ? NoContent() : NotFound();
    });

    [HttpGet("transactions")]
    [ProducesResponseType(typeof(List<TransactionResponse>), StatusCodes.Status200OK)]
    public IActionResult Transactions([FromQuery] TransactionQuery query) => WithLedger(ledger => Ok(Filter(ledger, query).ToArray()));

    [HttpGet("transactions/{id:int}")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status200OK)]
    public IActionResult Transaction(int id) => WithLedger(ledger =>
        ledger.Transactions.Find(row => row.Id == id) is { } row ? Ok(row) : NotFound());

    [HttpPost("transactions")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    public IActionResult CreateTransaction(TransactionRequest request) => WithLedger(ledger =>
    {
        var category = ledger.Categories.Find(category => category.Id == request.CategoryId);
        if (category is null) return BadRequest("Category does not exist.");
        if (ledger.Transactions.Count >= 100) return Conflict("Sandbox transaction limit reached.");
        var row = ToResponse(ledger.NextTransactionId++, category, request);
        ledger.Transactions.Add(row);
        return CreatedAtAction(nameof(Transaction), new { id = row.Id }, row);
    });

    [HttpPut("transactions/{id:int}")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status200OK)]
    public IActionResult UpdateTransaction(int id, TransactionRequest request) => WithLedger(ledger =>
    {
        var index = ledger.Transactions.FindIndex(row => row.Id == id);
        if (index < 0) return NotFound();
        var category = ledger.Categories.Find(category => category.Id == request.CategoryId);
        if (category is null) return BadRequest("Category does not exist.");
        var updated = ToResponse(id, category, request);
        ledger.Transactions[index] = updated;
        return Ok(updated);
    });

    [HttpDelete("transactions/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult DeleteTransaction(int id) => WithLedger(ledger =>
        ledger.Transactions.RemoveAll(row => row.Id == id) == 1 ? NoContent() : NotFound());

    [HttpGet("transactions/summary")]
    [ProducesResponseType(typeof(SummaryResponse), StatusCodes.Status200OK)]
    public IActionResult Summary([FromQuery] TransactionQuery query) => WithLedger(ledger =>
    {
        var rows = Filter(ledger, query).ToList();
        var income = rows.Where(row => row.Type == TransactionType.Income).Sum(row => row.Amount);
        var expense = rows.Where(row => row.Type == TransactionType.Expense).Sum(row => row.Amount);
        return Ok(new SummaryResponse(income, expense, income - expense));
    });

    private IActionResult WithLedger(Func<SandboxLedger, IActionResult> action)
    {
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var authorization) ||
            !authorization.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) ||
            authorization.Parameter is not { } token || token.Length != 72 ||
            !token.StartsWith("sandbox_", StringComparison.Ordinal) || store.Find(token) is not { } ledger)
            return Unauthorized("A valid sandbox token is required.");
        lock (ledger) return action(ledger);
    }

    private static bool Duplicate(SandboxLedger ledger, string name, TransactionType type, int? exceptId = null) =>
        ledger.Categories.Any(category => category.Id != exceptId && category.Type == type &&
            category.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<TransactionResponse> Filter(SandboxLedger ledger, TransactionQuery query) =>
        ledger.Transactions.Where(row => (!query.From.HasValue || row.Date >= query.From.Value) &&
            (!query.To.HasValue || row.Date <= query.To.Value) && (!query.CategoryId.HasValue || row.CategoryId == query.CategoryId) &&
            (!query.Type.HasValue || row.Type == query.Type)).OrderByDescending(row => row.Date).ThenByDescending(row => row.Id);

    private static TransactionResponse ToResponse(int id, CategoryResponse category, TransactionRequest request) =>
        new(id, category.Id, category.Name, category.Type, request.Amount, request.Date!.Value,
            request.Note, category.Icon, request.Time);
}
