using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RebindHotkeys.Core;

/// <summary>
/// A fixed key text in a game scene. Match is the scene text (the en_GB.po msgid). Whole: a badge that is
/// only the key ("ENTER"), replaced completely; otherwise a hint whose first [color=#FFD16D] part names the
/// key. Template builds the new key part, {0} is the key name.
/// </summary>
public record Hint(string ActionId, string Match, bool Whole, string Template);

public static class Hints
{
    // Left alone: "Shift + Left Click" (the bank checks the physical Shift), "Ctrl + A" and "Double Click"
    // (no input action behind them).
    public static readonly IReadOnlyList<Hint> All =
    [
        new("manual_eat", "ENTER", true, "{0}"),
        new("pause_resume", "SPACEBAR", true, "{0}"),
        new("delete_bank_tab", "[color=#FFD16D]Middle Mouse Click[/color]", false, "{0}"),
        new("select_multiple_modifier", "[color=#FFD16D]Ctrl + Left Click[/color]", false, "{0} + Left Click"),
        new("interact_with_tooltip", "[color=#FFD16D]Alt (Hold)[/color]", false, "{0} (Hold)"),
    ];

    public static Hint? Find(string text) =>
        All.FirstOrDefault(h => h.Whole ? text == h.Match : text.StartsWith(h.Match, System.StringComparison.Ordinal));

    /// <summary>True when the key the hint would show is the game's own first key ("SPACEBAR" stays "SPACEBAR").</summary>
    public static bool ShowsDefault(Chord?[] slots, IReadOnlyList<Chord> defaults) =>
        slots.FirstOrDefault(s => s != null) is Chord shown && defaults.Count > 0 && shown == defaults[0];

    static readonly Regex KeyPart = new(@"(\[color=#FFD16D\]).*?(\[/color\])", RegexOptions.Singleline);

    /// <summary>Puts key into the first [color=#FFD16D] part of a translated hint; no such part: unchanged.</summary>
    public static string ReplaceKey(string translated, string key) =>
        KeyPart.Replace(translated, m => m.Groups[1].Value + key + m.Groups[2].Value, 1);
}
