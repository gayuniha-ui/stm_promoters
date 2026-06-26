using System.Globalization;
using System.Text.RegularExpressions;

namespace STMPromoters.Web.Utilities;

public static partial class PriceParser
{
    [GeneratedRegex(@"(?<amount>\d+(?:\.\d+)?)\s*(?<unit>crores?|cr|lakhs?|lacs?|lac|l)?\b")]
    private static partial Regex AmountWithUnitPattern();

    [GeneratedRegex(@"[^\d.]+")]
    private static partial Regex NonAmountCharactersPattern();

    public static decimal Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return 0;

        var normalized = value.ToLowerInvariant()
            .Replace(",", string.Empty)
            .Replace("₹", " ")
            .Replace("rs.", " ")
            .Replace("rs", " ");

        var match = AmountWithUnitPattern().Match(normalized);
        if (!match.Success ||
            !decimal.TryParse(match.Groups["amount"].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
            return 0;

        var unit = match.Groups["unit"].Value;
        if (unit.StartsWith("cr") || unit.StartsWith("crore"))
            return amount * 10000000;
        if (unit.StartsWith("l") || unit.StartsWith("lac") || unit.StartsWith("lakh"))
            return amount * 100000;

        var compactValue = NonAmountCharactersPattern().Replace(normalized, string.Empty);
        return decimal.TryParse(compactValue, NumberStyles.Number, CultureInfo.InvariantCulture, out var fullAmount)
            ? fullAmount
            : amount;
    }
}
