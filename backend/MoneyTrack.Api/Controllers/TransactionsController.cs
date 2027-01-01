using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Data;
using MoneyTrack.Api.Models;
using MySql.Data.MySqlClient;

namespace MoneyTrack.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/transactions")]
public sealed class TransactionsController(MoneyTrackDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TransactionResponse>>> GetAll([FromQuery] TransactionQuery query, CancellationToken cancellationToken)
    {
        return await Project(Filter(query).OrderByDescending(transaction => transaction.Date)
            .ThenByDescending(transaction => transaction.Id)).ToListAsync(cancellationToken);
    }

    [HttpGet("page")]
    public async Task<ActionResult<TransactionPage>> Page([FromQuery] TransactionQuery query,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, 100)] int size = 20,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(0, int.MaxValue)] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        return await ReadPage(query, size, offset, cancellationToken);
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<LedgerDashboard>> Dashboard([FromQuery] TransactionQuery query,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, 100)] int size = 20,
        CancellationToken cancellationToken = default)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var categories = await db.Categories.AsNoTracking().Where(category => category.UserId == OwnerId)
                .OrderBy(category => category.Type).ThenBy(category => category.Name)
                .Select(category => new CategoryResponse(category.Id, category.Name, category.Type, category.Icon))
                .ToListAsync(cancellationToken);
            if (categories.Count == 0)
                return new LedgerDashboard(categories, new TransactionPage([], false), new SummaryResponse(0m, 0m, 0m));

            var page = await ReadPage(query, size, 0, cancellationToken);
            if (page.HasMore)
                return new LedgerDashboard(categories, page, await ReadSummary(query, cancellationToken));

            var income = page.Items.Where(row => row.Type == TransactionType.Income).Sum(row => row.Amount);
            var expense = page.Items.Where(row => row.Type == TransactionType.Expense).Sum(row => row.Amount);
            var summary = new SummaryResponse(income, expense, income - expense);
            return new LedgerDashboard(categories, page, summary);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private async Task<TransactionPage> ReadPage(TransactionQuery query, int size, int offset, CancellationToken cancellationToken)
    {
        var rows = await Project(Filter(query).OrderByDescending(row => row.Date)
            .ThenByDescending(row => row.Id).Skip(offset).Take(size + 1)).ToListAsync(cancellationToken);
        return new TransactionPage(rows.Take(size).ToList(), rows.Count > size);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TransactionResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var result = await Project(OwnedTransactions.AsNoTracking().Where(transaction => transaction.Id == id))
            .SingleOrDefaultAsync(cancellationToken);
        return result is null ? NotFound() : result;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<SummaryResponse>> Summary([FromQuery] TransactionQuery query, CancellationToken cancellationToken)
    {
        return await ReadSummary(query, cancellationToken);
    }

    private async Task<SummaryResponse> ReadSummary(TransactionQuery query, CancellationToken cancellationToken)
    {
        var totals = await Filter(query).GroupBy(transaction => transaction.Category.Type)
            .Select(group => new { Type = group.Key, Total = group.Sum(transaction => transaction.Amount) })
            .ToListAsync(cancellationToken);
        var income = totals.SingleOrDefault(total => total.Type == TransactionType.Income)?.Total ?? 0m;
        var expense = totals.SingleOrDefault(total => total.Type == TransactionType.Expense)?.Total ?? 0m;
        return new SummaryResponse(income, expense, income - expense);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TransactionResponse>> Create(TransactionRequest request, CancellationToken cancellationToken)
    {
        var category = await db.Categories.SingleOrDefaultAsync(category => category.Id == request.CategoryId && category.UserId == OwnerId, cancellationToken);
        if (category is null)
            return BadRequest("Category does not exist.");

        var transaction = new Transaction { Category = category };
        Apply(transaction, request, category);
        db.Transactions.Add(transaction);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1452 })
        {
            return BadRequest("Category does not exist.");
        }

        return CreatedAtAction(nameof(Get), new { id = transaction.Id }, ToResponse(transaction));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TransactionResponse>> Update(int id, TransactionRequest request, CancellationToken cancellationToken)
    {
        var transaction = await OwnedTransactions.SingleOrDefaultAsync(transaction => transaction.Id == id, cancellationToken);
        if (transaction is null)
            return NotFound();

        var category = await db.Categories.SingleOrDefaultAsync(category => category.Id == request.CategoryId && category.UserId == OwnerId, cancellationToken);
        if (category is null)
            return BadRequest("Category does not exist.");

        Apply(transaction, request, category);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1452 })
        {
            return BadRequest("Category does not exist.");
        }

        return ToResponse(transaction);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var transaction = await OwnedTransactions.SingleOrDefaultAsync(transaction => transaction.Id == id, cancellationToken);
        if (transaction is null)
            return NotFound();

        db.Transactions.Remove(transaction);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }

        return NoContent();
    }

    private string OwnerId => User.FindFirstValue(JwtRegisteredClaimNames.Sub)!;
    private IQueryable<Transaction> OwnedTransactions => db.Transactions.Where(transaction => transaction.Category.UserId == OwnerId);

    private IQueryable<Transaction> Filter(TransactionQuery query)
    {
        var transactions = OwnedTransactions.AsNoTracking();
        if (query.From.HasValue)
            transactions = transactions.Where(transaction => transaction.Date >= query.From.Value);
        if (query.To.HasValue)
            transactions = transactions.Where(transaction => transaction.Date <= query.To.Value);
        if (query.CategoryId.HasValue)
            transactions = transactions.Where(transaction => transaction.CategoryId == query.CategoryId.Value);
        if (query.Type.HasValue)
            transactions = transactions.Where(transaction => transaction.Category.Type == query.Type.Value);
        return transactions;
    }

    private static IQueryable<TransactionResponse> Project(IQueryable<Transaction> transactions) =>
        transactions.Select(transaction => new TransactionResponse(
            transaction.Id, transaction.CategoryId, transaction.Category.Name, transaction.Category.Type,
            transaction.Amount, transaction.Date, transaction.Note, transaction.Category.Icon, transaction.Time));

    private static void Apply(Transaction transaction, TransactionRequest request, Category category)
    {
        transaction.Category = category;
        transaction.CategoryId = category.Id;
        transaction.Amount = request.Amount;
        transaction.Date = request.Date!.Value;
        transaction.Time = request.Time;
        transaction.Note = request.Note?.Trim();
    }

    private static TransactionResponse ToResponse(Transaction transaction) =>
        new(transaction.Id, transaction.CategoryId, transaction.Category.Name, transaction.Category.Type,
            transaction.Amount, transaction.Date, transaction.Note, transaction.Category.Icon, transaction.Time);
}


