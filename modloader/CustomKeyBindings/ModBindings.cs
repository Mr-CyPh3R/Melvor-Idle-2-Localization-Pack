using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using MelvorModLoader;
using CustomKeyBindings.Core;

namespace CustomKeyBindings;

/// <summary>
/// Reads the other mods' keybinds.json once every mod has loaded, and takes in each listed action as soon as
/// its mod has put it into the InputMap.
/// </summary>
public static class ModBindings
{
    static readonly List<string> Missing = [];
    static SceneTree? _tree;
    static ulong _nextCheck;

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
        ctx.Log(ModKeybinds.Summary(actions));
        Missing.AddRange(actions.Select(a => a.Id));
        Tick();
        if (Missing.Count > 0)
            _tree!.ProcessFrame += Tick;
    }

    static void Tick()
    {
        // Twice a second is enough for an action a mod adds later; one that never comes costs next to nothing.
        if (Time.GetTicksMsec() < _nextCheck)
            return;
        _nextCheck = Time.GetTicksMsec() + 500;
        for (int i = Missing.Count - 1; i >= 0; i--)
        {
            string id = Missing[i];
            if (!InputMap.HasAction(id))
                continue;
            Missing.RemoveAt(i);
            if (InputMapBridge.Snapshot(id))
                CustomKeyBindingsMod.Activate(id);
        }
        if (Missing.Count == 0)
            _tree!.ProcessFrame -= Tick;
    }
}
