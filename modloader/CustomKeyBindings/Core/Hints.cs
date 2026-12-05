using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace CustomKeyBindings.Core;

/// <summary>
/// A fixed key text in a game scene. Match is the scene text (the en_GB.po msgid). Whole: a badge that is
/// only the key ("ENTER"), replaced completely; otherwise a hint whose first [color=#FFD16D] part names the
/// key. Template builds the new key part, {0} is the key name. KeyPattern: the key part as a regex for a text
/// without colour tags. DropClick: the text already says "+ Click", so a click binding shows its modifiers only.
/// Owner and Property: a text the game writes from code into the label Property of an Owner node (type name
/// without generic suffix); such a hint has no Match and is found with WatchedBy.
/// </summary>
public record Hint(string ActionId, string Match, bool Whole, string Template, string? KeyPattern = null, bool DropClick = false,
    string? Owner = null, string? Property = null);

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
        // Notifications settings toggle; every translation keeps "Ctrl/CMD" ("Strg/CMD" in German).
        new("dismiss_queued_notifications", "Ctrl/CMD + Click to dismiss all guild notifications", false, "{0}",
            KeyPattern: @"(?:Ctrl|Strg)/CMD", DropClick: true),
        // Interface settings description; German says "Umschalttaste (Shift)", French "Maj (Shift)".
        new("show_equipment_stats_tooltip", "Equipment tooltips will always show the Item Stats panel, instead of only while holding Shift.",
            false, "{0}", KeyPattern: @"(?:Umschalttaste|Maj) \(Shift\)|Shift"),
        // Written from code with a fixed key ("Hold Shift", "Q", "Ctrl"; L1, R1 on Steam Deck, Cmd on macOS).
        new("show_equipment_stats_tooltip", "", false, "{0}", KeyPattern: @"\b(?:Shift|L1)\b",
            Owner: "ItemInfoTooltip", Property: "ItemStatsHintLabel"),
        new("cycle_loadout_stats", "", false, "{0}", Owner: "ItemStatsPanel", Property: "CycleLoadoutsHintLabel"),
        new("dismiss_queued_notifications", "", false, "{0}", KeyPattern: @"\b(?:Ctrl|Cmd)\b", DropClick: true,
            Owner: "BaseMasteryGuildTaskNotification", Property: "DismissHintLabel"),
    ];

    public static Hint? Find(string text) =>
        All.FirstOrDefault(h => h.Owner == null && (h.Whole ? text == h.Match : text.StartsWith(h.Match, System.StringComparison.Ordinal)));

    /// <summary>The hints whose label belongs to a node of this type ("BaseMasteryGuildTaskNotification`1" included).</summary>
    public static IEnumerable<Hint> WatchedBy(string typeName) =>
        All.Where(h => h.Owner != null && h.Owner == typeName.Split('`')[0]);

    /// <summary>True when the key the hint would show is the game's own first key ("SPACEBAR" stays "SPACEBAR").</summary>
    public static bool ShowsDefault(Chord?[] slots, IReadOnlyList<Chord> defaults) =>
        slots.FirstOrDefault(s => s != null) is Chord shown && defaults.Count > 0 && shown == defaults[0];

    static readonly Regex KeyPart = new(@"(\[color=#FFD16D\]).*?(\[/color\])", RegexOptions.Singleline);

    /// <summary>
    /// Puts key into the first [color=#FFD16D] part of a translated hint, or in place of the first keyPattern
    /// match; no such part: unchanged.
    /// </summary>
    public static string ReplaceKey(string translated, string key, string? keyPattern = null) => keyPattern == null
        ? KeyPart.Replace(translated, m => m.Groups[1].Value + key + m.Groups[2].Value, 1)
        : new Regex(keyPattern).Replace(translated, key.Replace("$", "$$"), 1);

    /// <summary>"Ctrl+Left Click" becomes "Ctrl" (click is the translated "Left Click"); anything else stays.</summary>
    public static string DropClick(string formatted, string click) =>
        formatted.EndsWith("+" + click, System.StringComparison.Ordinal) ? formatted[..^(click.Length + 1)] : formatted;

    /// <summary>A Whole badge text in upper case by the rules of the locale (Turkish "i" becomes "İ").</summary>
    public static string Upper(string text, string locale) => text.ToUpper(HoldTime.Culture(locale));
}
