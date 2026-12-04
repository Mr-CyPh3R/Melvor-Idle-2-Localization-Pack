using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using MelvorModLoader;
using RebindHotkeys.Core;

namespace RebindHotkeys;

/// <summary>
/// Reads the other mods' keybinds.json once every mod has loaded, and takes in each listed action as soon as
/// its mod has put it into the InputMap.
/// </summary>
public static class ModBindings
{
    static readonly List<string> Missing = [];
    static SceneTree? _tree;

    public static void Start(ModContext ctx)
    {
        _tree = ctx.Tree;
        // The loader runs every OnLoad in one pass; mods after ours in folder order add their actions later.
        Callable.From(() => Load(ctx)).CallDeferred();
    }

    static void Load(ModContext ctx)
    {
        string modsDir = Path.GetDirectoryName(ctx.Directory.TrimEnd('/', '\\'))!;
        var actions = ModKeybinds.LoadAll(modsDir,
            id => Catalog.IsGameAction(id) || ProjectSettings.HasSetting("input/" + id), ctx.Log);
        Catalog.SetModActions(actions);
        ctx.Log($"{actions.Count} mod key bindings from {actions.Select(a => a.Group).Distinct().Count()} mods");
        Missing.AddRange(actions.Select(a => a.Id));
        Tick();
        if (Missing.Count > 0)
            _tree!.ProcessFrame += Tick;
    }

    static void Tick()
    {
        for (int i = Missing.Count - 1; i >= 0; i--)
        {
            string id = Missing[i];
            if (!InputMap.HasAction(id))
                continue;
            Missing.RemoveAt(i);
            if (InputMapBridge.Snapshot(id))
                RebindHotkeysMod.Activate(id);
        }
        if (Missing.Count == 0)
            _tree!.ProcessFrame -= Tick;
    }
}
