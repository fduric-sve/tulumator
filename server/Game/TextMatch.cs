using System.Globalization;
using System.Text;
using Trivia.Content;

namespace Trivia.Game;

/// <summary>Forgiving comparison of typed answers (spec chapter 6).</summary>
public static class TextMatch
{
    /// <summary>Lower case, no diacritics, no punctuation, single spaces.</summary>
    public static string Normalize(string text)
    {
        var result = new StringBuilder();
        foreach (var c in text.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(c)) result.Append(c);
            else if (char.IsWhiteSpace(c) && result.Length > 0 && result[^1] != ' ') result.Append(' ');
            // combining marks (what is left of č, ć, š, ž) and punctuation are dropped
        }
        return result.ToString().Trim();
    }

    /// <summary>Comparison key: normalized and without spaces, so "Spider-Man", "spiderman" and "spider man" agree.</summary>
    public static string Key(string text) => Normalize(text).Replace(" ", "");

    public static bool Matches(string input, QuestionDef question) =>
        Matches(input, [question.Answer ?? "", .. question.Accepted ?? []]);

    public static bool Matches(string input, IEnumerable<string> accepted)
    {
        var typed = Key(input);
        if (typed.Length == 0) return false;
        foreach (var candidate in accepted)
        {
            var target = Key(candidate);
            if (target.Length == 0) continue;
            if (typed == target) return true;
            // Typos: up to 2 edits for answers longer than 6 characters, 1 for shorter ones. Very short answers
            // and anything with digits must be exact, otherwise "1985" would pass for "1984" and "at" for "It".
            var tolerance = target.Length <= 3 || target.Any(char.IsDigit) ? 0 : target.Length > 6 ? 2 : 1;
            if (tolerance > 0 && Math.Abs(typed.Length - target.Length) <= tolerance && Levenshtein(typed, target) <= tolerance) return true;
        }
        return false;
    }

    public static int Levenshtein(string a, string b)
    {
        var previous = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var current = new int[b.Length + 1];
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
                current[j] = Math.Min(Math.Min(current[j - 1], previous[j]) + 1, previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            previous = current;
        }
        return previous[b.Length];
    }

    static readonly CultureInfo Croatian = CultureInfo.GetCultureInfo("hr-HR");

    /// <summary>Number as shown on screen: thousands separators, at most two decimals, optional unit.</summary>
    public static string Format(double value, string? unit = null)
    {
        // Years and other plain 4-digit integers read better without a separator.
        var text = value == Math.Floor(value) && Math.Abs(value) < 10000 ? value.ToString("0", Croatian) : value.ToString("#,0.##", Croatian);
        return string.IsNullOrEmpty(unit) ? text : $"{text} {unit}";
    }
}
