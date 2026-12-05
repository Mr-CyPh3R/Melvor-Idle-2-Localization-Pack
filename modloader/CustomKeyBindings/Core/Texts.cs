using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CustomKeyBindings.Core;

/// <summary>
/// Every English text the mod translates through its domain "CustomKeyBindings": the msgids of
/// Languages/CustomKeyBindings.pot and of every Languages/*.po. A test fails when the code uses a text that is not here.
/// </summary>
public static class Texts
{
    /// <summary>Godot key names (OS.GetKeycodeString) that are translated; others stay as Godot names them.</summary>
    public static readonly IReadOnlyList<string> Keys =
    [
        "Ctrl", "Shift", "Alt", "Meta", "Space", "Enter", "Escape", "Tab", "Backspace", "Delete", "Insert", "Home", "End",
        "PageUp", "PageDown", "Up", "Down", "Left", "Right", "CapsLock",
    ];

    /// <summary>A Godot key name, translated only when listed: Godot's "Clear" key must not read as the "Clear" button.</summary>
    /// Numpad keys ("Kp Enter", "Kp Add") read "Numpad Enter", "Numpad +".
    public static string KeyName(string godotName, System.Func<string, string> tr)
    {
        if (!godotName.StartsWith("Kp "))
            return Keys.Contains(godotName) ? tr(godotName) : godotName;
        string inner = godotName[3..] switch
        {
            "Add" => "+",
            "Subtract" => "-",
            "Multiply" => "*",
            "Divide" => "/",
            "Period" => ".",
            var rest => KeyName(rest, tr),
        };
        return string.Format(tr("Numpad {0}"), inner);
    }

    public static readonly IReadOnlyList<string> Fixed =
    [
        // Page
        "Key Bindings", "Hold", "Hold time", "How long a key is held for a Hold binding", "{0} s", "Reset all",
        "Left click to assign, right click for options", "Not used by the game yet", "Not set up by the mod",
        "Also used by: {0}", "Also: {0}", "{0} (mod)",
        // Capture dialog, options, Reset all confirmation
        "Press a key or a combination like Alt+M", "Keep it held for a Hold binding", "Esc to cancel",
        "Clear", "Reset", "Cancel", "Reset all key bindings and the hold time to their defaults?",
        // Key and mouse names
        "None", "(Hold)", "Left Click", "Right Click", "Middle Click", "Mouse Wheel Up", "Mouse Wheel Down", "Mouse {0}",
        .. Keys,
        "Numpad {0}",
        .. Hints.All.Select(h => h.Template).Where(t => t != "{0}").Distinct(),
    ];

    public static readonly IReadOnlyList<string> All = Fixed
        .Concat(Catalog.Groups)
        .Concat(Catalog.Actions.SelectMany(a => new[] { a.Name, a.Description, a.Note }).OfType<string>())
        .Distinct().ToList();

    /// <summary>The gettext template with one empty entry per text.</summary>
    public static string Pot()
    {
        var pot = new StringBuilder("msgid \"\"\nmsgstr \"\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n");
        foreach (string text in All)
            pot.Append("\nmsgid \"").Append(Escape(text)).Append("\"\nmsgstr \"\"\n");
        return pot.ToString();
    }

    public static string Escape(string text) => text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");
}
