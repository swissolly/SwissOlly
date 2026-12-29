using System.Text.RegularExpressions;

namespace SwissOlly.Core.Models;

/// <summary>
/// Panel titles as the board shows them. Network adapters arrive with Windows' counter names,
/// such as "Network Intel[R] I211 Gigabit Network Connection  2": the ® is escaped to "[R]",
/// "_2" (a second adapter of the same model) became a double space, and the description repeats
/// "Network". Only the shown text changes; panel keys, and so saved layouts, stay as they are.
/// </summary>
public static partial class PanelTitleText
{
    public static string ForDisplay(string panelKey, string title)
    {
        if (string.IsNullOrWhiteSpace(title) || !panelKey.StartsWith("net-", StringComparison.OrdinalIgnoreCase))
        {
            return title;
        }

        var text = TrademarkMarks().Replace(title, " ");

        // "_2", "#2" or the double space Beautify leaves of them: the adapter's number.
        string? number = null;
        var suffix = AdapterNumber().Match(text);
        if (suffix.Success)
        {
            number = suffix.Groups[1].Value;
            text = text[..suffix.Index];
        }

        text = Spaces().Replace(text, " ").Trim();

        // "Network … Network Connection" says Network twice; the panel's own word is enough.
        if (text.StartsWith("Network ", StringComparison.OrdinalIgnoreCase))
        {
            var trimmed = TrailingConnection().Replace(text, string.Empty).Trim();
            if (trimmed.Length > "Network".Length)
            {
                text = trimmed;
            }
        }

        return number is null ? text : $"{text} #{number}";
    }

    [GeneratedRegex(@"\[R\]|\(R\)|®|\[TM\]|\(TM\)|™", RegexOptions.IgnoreCase)]
    private static partial Regex TrademarkMarks();

    [GeneratedRegex(@"(?:\s*[_#]\s*|\s{2,})(\d{1,3})\s*$")]
    private static partial Regex AdapterNumber();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\s+Network\s+(Connection|Adapter)$", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingConnection();
}
