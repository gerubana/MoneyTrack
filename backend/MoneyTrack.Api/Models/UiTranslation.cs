namespace MoneyTrack.Api.Models;

public sealed class UiTranslation
{
    public required string Locale { get; set; }
    public required string Key { get; set; }
    public required string Value { get; set; }
}
