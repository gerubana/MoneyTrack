using System.ComponentModel.DataAnnotations;

namespace MoneyTrack.Api.Contracts;

public sealed record LanguageOption(string Code, string Name);
public sealed record LocalizationResponse(string Locale, IList<LanguageOption> Languages, Dictionary<string, string> Messages);
public sealed class LocaleRequest
{
    [Required, StringLength(16)]
    public string Locale { get; init; } = string.Empty;
}
