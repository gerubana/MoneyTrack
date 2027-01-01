using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using MoneyTrack.Api.Models;
using MoneyTrack.Api.Localization;

namespace MoneyTrack.Api.Data;

public sealed class MoneyTrackDbContext(DbContextOptions<MoneyTrackDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<UiTranslation> UiTranslations => Set<UiTranslation>();
    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<ApplicationUser>().Property(user => user.Locale).HasMaxLength(16);
        var translations = modelBuilder.Entity<UiTranslation>();
        translations.HasKey(row => new { row.Locale, row.Key });
        translations.Property(row => row.Locale).HasMaxLength(16);
        translations.Property(row => row.Key).HasMaxLength(120);
        translations.Property(row => row.Value).HasMaxLength(1000);
        translations.HasData(UiLanguages.Seed());
        var refresh = modelBuilder.Entity<RefreshSession>();
        refresh.Property(session => session.Id).HasMaxLength(32);
        refresh.Property(session => session.TokenHash).HasMaxLength(64).IsRequired();
        refresh.HasIndex(session => session.TokenHash).IsUnique();
        refresh.HasOne(session => session.User).WithMany().HasForeignKey(session => session.UserId).OnDelete(DeleteBehavior.Cascade);

        var categories = modelBuilder.Entity<Category>();
        categories.HasOne<ApplicationUser>().WithMany().HasForeignKey(category => category.UserId).OnDelete(DeleteBehavior.Restrict);
        categories.ToTable("Categories", table => table.HasCheckConstraint("CK_Categories_Type", "Type IN (1, 2)"));
        categories.Property(category => category.Name).HasMaxLength(80).IsRequired();
        categories.Property(category => category.Icon).HasMaxLength(40).HasDefaultValue("category");
        categories.HasIndex(category => new { category.UserId, category.Type, category.Name }).IsUnique();

        var transactions = modelBuilder.Entity<Transaction>();
        transactions.ToTable("Transactions", table => table.HasCheckConstraint("CK_Transactions_Amount", "Amount > 0"));
        transactions.Property(transaction => transaction.Amount).HasPrecision(14, 2);
        transactions.Property(transaction => transaction.Date)
            .HasConversion(date => date.ToDateTime(TimeOnly.MinValue), value => DateOnly.FromDateTime(value))
            .HasColumnType("date");
        transactions.Property(transaction => transaction.Note).HasMaxLength(500);
        transactions.Property(transaction => transaction.Time)
            .HasConversion(value => value!.Value.ToTimeSpan(), value => TimeOnly.FromTimeSpan(value))
            .HasColumnType("time");
        transactions.HasIndex(transaction => transaction.Date);
        transactions.HasIndex(transaction => new { transaction.CategoryId, transaction.Date, transaction.Id });
        transactions.HasOne(transaction => transaction.Category)
            .WithMany(category => category.Transactions)
            .HasForeignKey(transaction => transaction.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
