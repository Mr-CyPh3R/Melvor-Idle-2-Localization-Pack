using Godot;
using CustomKeyBindings.Core;

namespace CustomKeyBindings;

/// <summary>English display names of chords ("Ctrl+S", "Left Click"), translatable through Tr.</summary>
public static class KeyNames
{
    /// <summary>
    /// Translation from the mod's own translation domain "CustomKeyBindings", so game texts with the same English
    /// words ("Clear" is "Klar" for the weather in German) never leak onto this page. A translation pack adds
    /// its catalogs with TranslationServer.GetOrAddDomain("CustomKeyBindings").AddTranslation(...).
    /// </summary>
    public static string Tr(string text) => TranslationServer.GetOrAddDomain(Domain).Translate(text).ToString();

    public const string Domain = "CustomKeyBindings";

    /// <summary>
    /// Marks the node and everything under it so the Localization Pack leaves its texts alone: it rewrites
    /// every English Label and Button on screen otherwise ("None" became "Keine", "Clear" became "Klar").
    /// </summary>
    public static void Own(Node node)
    {
        node.SetMeta("localization_pack_skip", true);
        foreach (Node child in node.GetChildren())
            Own(child);
    }

    /// <summary>A modifier under the name the key alone shows (Meta is "Windows" on Windows, Alt is "Option" on macOS).</summary>
    public static string Modifier(Key key) => Texts.KeyName(OS.GetKeycodeString(key), Tr);

    public static string Format(Chord? chord)
    {
        if (chord is not Chord c)
            return Tr("None");
        string name = c.Kind == InputKind.Key
            ? KeySymbol.Of(c.Code) ?? Texts.KeyName(OS.GetKeycodeString((Key)c.Code), Tr)   // common names are translated ("Space" is "Leertaste"), letters stay
            : c.Code switch
            {
                1 => Tr("Left Click"),
                2 => Tr("Right Click"),
                3 => Tr("Middle Click"),
                4 => Tr("Mouse Wheel Up"),
                5 => Tr("Mouse Wheel Down"),
                _ => string.Format(Tr("Mouse {0}"), c.Code),
            };
        return (c.Ctrl ? Modifier(Key.Ctrl) + "+" : "") + (c.Shift ? Modifier(Key.Shift) + "+" : "") + (c.Alt ? Modifier(Key.Alt) + "+" : "")
               + (c.Meta ? Modifier(Key.Meta) + "+" : "") + name
               + (c.Hold ? " " + Tr("(Hold)") : "");
    }
}
