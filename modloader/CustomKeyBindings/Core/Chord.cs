using System;

namespace CustomKeyBindings.Core;

public enum InputKind { Key, Mouse }

/// <summary>
/// One key or mouse button with modifiers. Code is the Godot Key value (keycode, or the physical keycode
/// when the keycode is 0) or the MouseButton index. Hold: fires only after the key is held for a moment
/// (HoldWatcher), never put into the InputMap. Kept free of Godot types so it can be tested.
/// </summary>
public readonly record struct Chord(InputKind Kind, long Code, bool Ctrl = false, bool Shift = false, bool Alt = false, bool Meta = false, bool Hold = false)
{
    /// <summary>The key itself, tap or Hold: the same key is a conflict either way.</summary>
    public Chord Key => this with { Hold = false };

    /// <summary>"Ctrl+Shift+Key:83", "Hold+Key:77", "Mouse:2": the form stored in bindings.json.</summary>
    public override string ToString() =>
        (Hold ? "Hold+" : "") + (Ctrl ? "Ctrl+" : "") + (Shift ? "Shift+" : "") + (Alt ? "Alt+" : "") + (Meta ? "Meta+" : "") + Kind + ":" + Code;

    /// <summary>The reverse of ToString, or null for anything else.</summary>
    public static Chord? Parse(string? s)
    {
        if (string.IsNullOrEmpty(s))
            return null;
        string[] parts = s.Split('+');
        string[] last = parts[^1].Split(':');
        if (last.Length != 2 || !Enum.TryParse(last[0], out InputKind kind) || !Enum.IsDefined(kind) || !long.TryParse(last[1], out long code))
            return null;
        var chord = new Chord(kind, code);
        foreach (string mod in parts[..^1])
        {
            switch (mod)
            {
                case "Ctrl": chord = chord with { Ctrl = true }; break;
                case "Shift": chord = chord with { Shift = true }; break;
                case "Alt": chord = chord with { Alt = true }; break;
                case "Meta": chord = chord with { Meta = true }; break;
                case "Hold": chord = chord with { Hold = true }; break;
                default: return null;
            }
        }
        return chord;
    }
}

public static class Slots
{
    /// <summary>
    /// The two columns of a row after putting chord into column index. The other column is cleared when it
    /// holds the same chord, so a row never conflicts with itself.
    /// </summary>
    public static Chord?[] Assign(Chord?[] slots, int index, Chord? chord)
    {
        var result = new Chord?[] { slots.Length > 0 ? slots[0] : null, slots.Length > 1 ? slots[1] : null };
        result[index] = chord;
        if (chord is Chord c && result[1 - index]?.Key == c.Key)
            result[1 - index] = null;
        return result;
    }
}
