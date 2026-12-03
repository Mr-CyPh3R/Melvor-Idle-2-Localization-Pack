using Godot;
using RebindHotkeys.Core;

namespace RebindHotkeys;

/// <summary>English display names of chords ("Ctrl+S", "Left Click"), translatable through Tr.</summary>
public static class KeyNames
{
    public static string Tr(string text) => TranslationServer.Translate(text).ToString();

    public static string Format(Chord? chord)
    {
        if (chord is not Chord c)
            return Tr("None");
        string name = c.Kind == InputKind.Key
            ? OS.GetKeycodeString((Key)c.Code)
            : c.Code switch
            {
                1 => Tr("Left Click"),
                2 => Tr("Right Click"),
                3 => Tr("Middle Click"),
                4 => Tr("Mouse Wheel Up"),
                5 => Tr("Mouse Wheel Down"),
                _ => string.Format(Tr("Mouse {0}"), c.Code),
            };
        return (c.Ctrl ? "Ctrl+" : "") + (c.Shift ? "Shift+" : "") + (c.Alt ? "Alt+" : "") + (c.Meta ? "Meta+" : "") + name;
    }
}
