using System.IO;
using Godot;
using MelvorModLoader;

namespace CustomKeyBindings;

/// <summary>
/// Loads Languages/*.po next to the DLL into the mod's own translation domain. The game's language setting
/// (which the Localization Pack offers) picks the catalog; without one the page stays English.
/// </summary>
public static class Translations
{
    public static void Load(ModContext ctx)
    {
        string dir = Path.Combine(ctx.Directory, "Languages");
        if (!Directory.Exists(dir))
        {
            ctx.Log("Languages folder not found, texts stay English");
            return;
        }
        var domain = TranslationServer.GetOrAddDomain(KeyNames.Domain);
        int loaded = 0;
        foreach (string file in Directory.GetFiles(dir, "*.po"))
        {
            // Same way the Localization Pack loads its files from the Mods folder.
            if (ResourceLoader.Load<Translation>(file.Replace('\\', '/')) is Translation translation)
            {
                domain.AddTranslation(translation);
                loaded++;
            }
            else
                ctx.Log("Could not load " + Path.GetFileName(file));
        }
        ctx.Log($"{loaded} languages loaded");
    }
}
