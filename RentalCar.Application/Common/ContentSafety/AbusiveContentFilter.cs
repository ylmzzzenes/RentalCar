using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace RentalCar.Application.Common.ContentSafety;

public static class AbusiveContentFilter
{
    public const string DefaultErrorMessage = "Mesajiniz hakaret veya kufur iceremez.";

    private static readonly Regex TokenPattern = new("[a-z0-9]+", RegexOptions.Compiled);

    private static readonly HashSet<string> BlockedTokens = new(StringComparer.OrdinalIgnoreCase)
    {
        "aptal",
        "salak",
        "gerizekali",
        "mal",
        "serefsiz",
        "haysiyetsiz",
        "kahpe",
        "yavsak",
        "ibne",
        "pic",
        "oc",
        "aq",
        "amk",
        "gavat",
        "pezevenk"
    };

    private static readonly string[] BlockedFragments =
    [
        "amk",
        "orospu",
        "siktir",
        "siker",
        "sikey",
        "sikti",
        "sikik",
        "amcik",
        "yarrak",
        "yarak",
        "pezevenk"
    ];

    public static bool ContainsAbusiveLanguage(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var normalized = Normalize(input);
        var tokens = TokenPattern
            .Matches(normalized)
            .Select(match => match.Value)
            .ToArray();

        if (tokens.Any(BlockedTokens.Contains))
            return true;

        if (tokens.Any(token => BlockedFragments.Any(fragment => token.Contains(fragment, StringComparison.Ordinal))))
            return true;

        var compact = string.Concat(tokens);
        return BlockedFragments.Any(fragment => compact.Contains(fragment, StringComparison.Ordinal));
    }

    private static string Normalize(string input)
    {
        var formD = input
            .ToLowerInvariant()
            .Replace('ı', 'i')
            .Replace('ğ', 'g')
            .Replace('ü', 'u')
            .Replace('ş', 's')
            .Replace('ö', 'o')
            .Replace('ç', 'c')
            .Replace('@', 'a')
            .Replace('$', 's')
            .Replace('0', 'o')
            .Replace('1', 'i')
            .Replace('3', 'e')
            .Replace('4', 'a')
            .Normalize(NormalizationForm.FormD);

        var builder = new StringBuilder(formD.Length);
        foreach (var ch in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                builder.Append(ch);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
