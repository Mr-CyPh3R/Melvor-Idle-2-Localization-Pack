using System;
using System.Collections.Generic;
using System.IO;
using MelvorModLoader;
using CustomKeyBindings.Core;

namespace CustomKeyBindings;

/// <summary>
/// Melvor Mod Loader entry point: remembers the game's own bindings, applies the saved changes from
/// bindings.json and adds the Key Bindings page to the settings.
/// </summary>
public class CustomKeyBindingsMod : IMod
{
    /// <summary>Rows the player changed, two columns each. Rows not in here use the game's defaults.</summary>
    public static readonly Dictionary<string, Chord?[]> Custom = [];
    /// <summary>
    /// Saved rows whose action is not in the InputMap (yet): a mod action that comes later, or a mod that is
    /// removed for now. Kept and saved again, so its keys are not lost.
    /// </summary>
    public static readonly Dictionary<string, Chord?[]> Pending = [];
    /// <summary>Raised after every change, so the page can redraw.</summary>
    public static event Action? Changed;

    static string _file = "";
    static ModContext? _ctx;

    public void OnLoad(ModContext ctx)
    {
        _ctx = ctx;
        _file = Path.Combine(ctx.Directory, "bindings.json");
        HoldWatcher.Start(ctx.Tree);
        foreach (string id in InputMapBridge.SnapshotDefaults())
            ctx.Log("Action not in game: " + id);
        HoldWatcher.Seconds = BindingStore.LoadHoldSeconds(_file);
        var saved = BindingStore.Load(_file);
        if (BindingStore.Newer(_file))
            ctx.Log("bindings.json is from a newer Custom Key Bindings, using defaults; the file is not changed");
        else if (saved == null)
            ctx.Log("bindings.json unreadable, using defaults");   // kept as it is until the player changes something
        foreach (var (id, slots) in saved ?? [])
        {
            if (!InputMapBridge.Has(id))
            {
                Pending[id] = slots;
                continue;
            }
            InputMapBridge.Apply(id, slots);
            Custom[id] = slots;
        }
        ctx.Log($"{Custom.Count} key bindings applied");
        Translations.Load(ctx);
        SettingsPage.Start(ctx);
        HintLabels.Start(ctx);
        ModBindings.Start(ctx);
    }

    /// <summary>An action just got its defaults remembered: applies its saved keys, if any, and redraws.</summary>
    public static void Activate(string id)
    {
        if (Pending.Remove(id, out var slots))
        {
            InputMapBridge.Apply(id, slots);
            Custom[id] = slots;
        }
        Changed?.Invoke();
    }

    /// <summary>Sets a row's columns (null: back to the game's defaults), applies and saves at once.</summary>
    public static void Change(string id, Chord?[]? slots)
    {
        if (!InputMapBridge.Has(id))
            return;
        if (slots == null)
        {
            InputMapBridge.Restore(id);
            Custom.Remove(id);
        }
        else
        {
            InputMapBridge.Apply(id, slots);
            Custom[id] = slots;
        }
        Save();
    }

    /// <summary>The time a Hold binding needs; applies at once and is saved.</summary>
    public static void SetHoldSeconds(double seconds)
    {
        HoldWatcher.Seconds = seconds;
        Save();
    }

    public static void ResetAll()
    {
        foreach (string id in new List<string>(Custom.Keys))
            InputMapBridge.Restore(id);
        Custom.Clear();
        Pending.Clear();
        HoldWatcher.Seconds = HoldTime.Default;
        Save();
    }

    static void Save()
    {
        if (BindingStore.Newer(_file))
        {
            // Overwriting would lose the keys saved by the newer release; changes last until the game closes.
            _ctx?.Log("bindings.json is from a newer Custom Key Bindings, changes are not saved");
            Changed?.Invoke();
            return;
        }
        try
        {
            var all = new Dictionary<string, Chord?[]>(Pending);
            foreach (var (id, slots) in Custom)
                all[id] = slots;
            BindingStore.Save(_file, all, HoldWatcher.Seconds);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _ctx?.Log("Could not save bindings.json: " + e.Message);
        }
        Changed?.Invoke();
    }
}
