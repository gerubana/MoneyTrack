using System.ComponentModel.DataAnnotations;
using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Models;

namespace MoneyTrack.Api.Tests;

public class ContractTests
{
    [Theory]
    [InlineData("0.01", true)]
    [InlineData("999999999999.99", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("1.001", false)]
    [InlineData("1000000000000", false)]
    public void TransactionAmountValidation(string amount, bool expected)
    {
        var request = new TransactionRequest
        {
            CategoryId = 1,
            Amount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture),
            Date = new DateOnly(2026, 1, 1)
        };
        Assert.Equal(expected, IsValid(request));
    }

    [Theory]
    [InlineData(999, 1, false)]
    [InlineData(1000, 1, true)]
    [InlineData(2026, 0, false)]
    public void TransactionDateAndCategoryValidation(int year, int categoryId, bool expected)
    {
        var request = new TransactionRequest { CategoryId = categoryId, Amount = 1, Date = new DateOnly(year, 1, 1) };
        Assert.Equal(expected, IsValid(request));
    }

    [Fact]
    public void TransactionRequiresDateAndLimitsNote()
    {
        Assert.False(IsValid(new TransactionRequest { CategoryId = 1, Amount = 1 }));
        Assert.False(IsValid(new TransactionRequest { CategoryId = 1, Amount = 1, Date = new DateOnly(2026, 1, 1), Note = new string('x', 501) }));
    }

    [Fact]
    public void QueryRejectsReversedDatesAndInvalidCategory()
    {
        Assert.False(IsValid(new TransactionQuery { From = new DateOnly(2026, 2, 1), To = new DateOnly(2026, 1, 1) }));
        Assert.False(IsValid(new TransactionQuery { CategoryId = 0 }));
        Assert.True(IsValid(new TransactionQuery { From = new DateOnly(2026, 1, 1), To = new DateOnly(2026, 1, 1) }));
        Assert.True(IsValid(new TransactionQuery()));
    }

    [Fact]
    public void CategoryRequiresNameAndDefinedType()
    {
        Assert.False(IsValid(new CategoryRequest { Name = " ", Type = TransactionType.Expense }));
        Assert.False(IsValid(new CategoryRequest { Name = new string('x', 81), Type = TransactionType.Expense }));
        Assert.False(IsValid(new CategoryRequest { Name = "Food", Type = (TransactionType)999 }));
        Assert.True(IsValid(new CategoryRequest { Name = "Food", Type = TransactionType.Expense }));
    }

    [Theory]
    [InlineData("person@example.invalid", "Ab1!xyZ9", true)]
    [InlineData("invalid-email", "Ab1!xyZ9", false)]
    [InlineData("person@example.invalid", "Ab1!xyZ", false)]
    public void RegistrationContractValidatesEmailAndPasswordLength(string email, string password, bool expected)
    {
        Assert.Equal(expected, IsValid(new RegisterRequest { Email = email, Password = password }));
    }

    [Theory]
    [InlineData("test@gmai", false)]
    [InlineData("person", false)]
    [InlineData("person@@example.com", false)]
    [InlineData("person@example..com", false)]
    [InlineData("person@-example.com", false)]
    [InlineData("person@example-.com", false)]
    [InlineData("person@example.c", false)]
    [InlineData("person@example.123", false)]
    [InlineData("person..name@example.com", false)]
    [InlineData(".person@example.com", false)]
    [InlineData("person name@example.com", false)]
    [InlineData("person@example.com ", false)]
    [InlineData("person@example.invalid", true)]
    [InlineData("person.name+tag@sub.example.com", true)]
    [InlineData("person_name@example.co.uk", true)]
    [InlineData("person@example.XN--P1AI", true)]
    public void LoginAndRegistrationUseSameEmailRules(string email, bool expected)
    {
        const string password = "Ab1!xyZ9";
        Assert.Equal(expected, IsValid(new RegisterRequest { Email = email, Password = password }));
        Assert.Equal(expected, IsValid(new LoginRequest { Email = email, Password = password }));
    }

    [Fact]
    public void EmailLimitsLocalPartAndDomainLabelLength()
    {
        const string password = "Ab1!xyZ9";
        foreach (var email in new[] { new string('a', 65) + "@example.com", "a@" + new string('b', 64) + ".com" })
        {
            Assert.False(IsValid(new RegisterRequest { Email = email, Password = password }));
            Assert.False(IsValid(new LoginRequest { Email = email, Password = password }));
        }
    }

    private static bool IsValid(object value) =>
        Validator.TryValidateObject(value, new ValidationContext(value), [], validateAllProperties: true);
}
