using System.Text.RegularExpressions;

namespace portfolio.Helpers;

// The one place that knows what a good image URL looks like.
// Used by the single-image model, by the project form (line by line) and by the browser script.
public static class ImageUrlRules
{
    // http(s)://, no spaces, ends in an image extension (an optional ?query is allowed).
    // Written without (?i:) so the SAME pattern also works in the browser (JavaScript has no inline flags).
    public const string Pattern = @"^(/uploads/projects/[a-f0-9]{32}\.(jpe?g|png|gif|webp)|https?://\S+\.(jpe?g|JPE?G|png|PNG|gif|GIF|webp|WEBP|svg|SVG)(\?\S*)?)$";

    private static readonly Regex Rule = new(Pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Splits the textarea into trimmed, non-empty lines.
    public static List<string> SplitLines(string? text)
    {
        return (text ?? "")
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToList();
    }

    // Checks every line with Regex.IsMatch and returns one message per bad line.
    public static List<string> Check(IReadOnlyList<string> lines)
    {
        var problems = new List<string>();
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Length > 300)
                problems.Add($"Line {i + 1}: the URL is longer than 300 characters.");
            else if (!Rule.IsMatch(lines[i]))
                problems.Add($"Line {i + 1}: \"{Shorten(lines[i])}\" is not a public image URL (it must start with http(s):// and end in .jpg, .png, .gif, .webp or .svg).");
        }
        return problems;
    }

    private static string Shorten(string s) => s.Length <= 40 ? s : s[..40] + "…";
}
