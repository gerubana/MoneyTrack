using System.Security.Cryptography;
using MoneyTrack.Api.Auth;
using MoneyTrack.Api.Localization;

namespace MoneyTrack.Api.Tests;

public class SecurityAndLocalizationTests
{
    [Theory]
    [InlineData("en-GB", "zh-TW", "en-US")]
    [InlineData("zh-HK", "en-US", "zh-TW")]
    [InlineData(null, "en-US,en;q=0.9", "en-US")]
    [InlineData(" ", "zh-Hant;q=0.9,en;q=0.8", "zh-TW")]
    [InlineData("ja-JP", "en-US", "zh-TW")]
    [InlineData(null, null, "zh-TW")]
    public void LocaleResolution(string? explicitLocale, string? acceptLanguage, string expected)
    {
        Assert.Equal(expected, UiLanguages.Resolve(explicitLocale, acceptLanguage));
    }

    [Fact]
    public void TranslationDictionariesHaveMatchingUniqueKeys()
    {
        var dictionaries = UiLanguages.Seed().GroupBy(entry => entry.Locale)
            .ToDictionary(group => group.Key, group => group.ToDictionary(entry => entry.Key, entry => entry.Value));
        Assert.Equal(UiLanguages.Supported.Select(language => language.Code).Order(), dictionaries.Keys.Order());
        Assert.NotEmpty(dictionaries["zh-TW"]);
        Assert.Equal(dictionaries["zh-TW"].Keys.Order(), dictionaries["en-US"].Keys.Order());
        Assert.All(dictionaries.Values.SelectMany(dictionary => dictionary.Values), value => Assert.False(string.IsNullOrWhiteSpace(value)));
    }

    [Theory]
    [InlineData(32)]
    [InlineData(64)]
    public void SigningKeySupportsAtLeast256Bits(int bytes)
    {
        var key = RandomNumberGenerator.GetBytes(bytes);
        var options = new JwtTokenOptions { SigningKey = Convert.ToBase64String(key) };
        Assert.Equal(key, options.GetSigningKey().Key);
    }

    [Fact]
    public void InvalidSigningKeysAreRejected()
    {
        Assert.Throws<InvalidOperationException>(() => new JwtTokenOptions { SigningKey = Convert.ToBase64String(new byte[31]) }.GetSigningKey());
        Assert.Throws<FormatException>(() => new JwtTokenOptions { SigningKey = "invalid-base64!" }.GetSigningKey());
    }
}

