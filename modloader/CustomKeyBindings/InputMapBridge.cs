using System.Collections.Generic;
using System.Linq;
using Godot;
using CustomKeyBindings.Core;

namespace CustomKeyBindings;

/// <summary>Moves chords in and out of the game's InputMap. Controller events of an action are never touched.</summary>
public static class InputMapBridge
{
    /// <summary>Key and mouse defaults per catalog or mod action, read before any change.</summary>
    public static readonly Dictionary<string, IReadOnlyList<Chord>> Defaults = [];
    /// <summary>All default events per catalog action (including controller), for Restore.</summary>
    static readonly Dictionary<string, InputEvent[]> DefaultEvents = [];

    /// <summary>Remembers the game's own bindings. Returns the catalog ids the game does not have.</summary>
    public static List<string> SnapshotDefaults()
    {
        var missing = new List<string>();
        foreach (var action in Catalog.Actions)
        {
            if (!Snapshot(action.Id))
                missing.Add(action.Id);
        }
        return missing;
    }

    /// <summary>
    /// Remembers an action's own bindings the first time it is in the InputMap. False when it is not there
    /// (yet) or was remembered before.
    /// </summary>
    public static bool Snapshot(string id)
    {
        if (Defaults.ContainsKey(id) || !InputMap.HasAction(id))
            return false;
        var events = InputMap.ActionGetEvents(id).Select(e => (InputEvent)e.Duplicate()).ToArray();
        DefaultEvents[id] = events;
        Defaults[id] = events.Select(ToChord).OfType<Chord>().ToList();
        return true;
    }

    public static bool Has(string id) => Defaults.ContainsKey(id);

    /// <summary>The first two default keys: what a row shows until the player changes it.</summary>
    public static Chord?[] VisibleDefault(string id)
    {
        var keys = Defaults.TryGetValue(id, out var list) ? list : [];
        return [keys.Count > 0 ? keys[0] : null, keys.Count > 1 ? keys[1] : null];
    }

    public static Chord? ToChord(InputEvent e)
    {
        switch (e)
        {
            case InputEventKey key:
                Key code = key.Keycode != Key.None ? key.Keycode : key.PhysicalKeycode;
                if (code == Key.None)
                    return null;
                // A modifier pressed on its own reports itself as held; drop that so Shift equals the default Shift.
                return new Chord(InputKind.Key, (long)code,
                    key.CtrlPressed && code != Key.Ctrl, key.ShiftPressed && code != Key.Shift,
                    key.AltPressed && code != Key.Alt, key.MetaPressed && code != Key.Meta);
            case InputEventMouseButton mouse:
                return new Chord(InputKind.Mouse, (long)mouse.ButtonIndex,
                    mouse.CtrlPressed, mouse.ShiftPressed, mouse.AltPressed, mouse.MetaPressed);
            default:
                return null;
        }
    }

    public static InputEvent ToEvent(Chord c)
    {
        InputEventWithModifiers e = c.Kind == InputKind.Key
            ? new InputEventKey { Keycode = (Key)c.Code }
            : new InputEventMouseButton { ButtonIndex = (MouseButton)c.Code };
        e.Device = -1;   // all devices, like the game's own entries
        e.CtrlPressed = c.Ctrl;
        e.ShiftPressed = c.Shift;
        e.AltPressed = c.Alt;
        e.MetaPressed = c.Meta;
        return e;
    }

    /// <summary>Replaces the action's key and mouse events with the given columns.</summary>
    public static void Apply(string id, Chord?[] slots)
    {
        if (!Has(id))
            return;
        foreach (var e in InputMap.ActionGetEvents(id))
        {
            if (e is InputEventKey or InputEventMouseButton)
                InputMap.ActionEraseEvent(id, e);
        }
        foreach (var chord in slots.OfType<Chord>().Where(c => !c.Hold))
            InputMap.ActionAddEvent(id, DefaultEvent(id, chord) ?? ToEvent(chord));
        HoldWatcher.Set(id, slots.OfType<Chord>().Where(c => c.Hold));
    }

    /// <summary>
    /// The game's own event for a column that shows one of its defaults. Most defaults are physical keys (the
    /// position, not the letter), so a new logical event would move the key on AZERTY or QWERTZ ("-" is "ß").
    /// </summary>
    static InputEvent? DefaultEvent(string id, Chord c) =>
        DefaultEvents.GetValueOrDefault(id)?.FirstOrDefault(e => ToChord(e) == c)?.Duplicate() as InputEvent;

    /// <summary>Puts back all of the game's own events for the action.</summary>
    public static void Restore(string id)
    {
        if (!DefaultEvents.TryGetValue(id, out var events))
            return;
        InputMap.ActionEraseEvents(id);
        foreach (var e in events)
            InputMap.ActionAddEvent(id, (InputEvent)e.Duplicate());
        HoldWatcher.Set(id, []);
    }

    /// <summary>Takes every event off the catalog actions (while a key is captured) and returns them.</summary>
    public static Dictionary<string, InputEvent[]> Suspend()
    {
        HoldWatcher.Suspended = true;
        var stash = new Dictionary<string, InputEvent[]>();
        foreach (string id in Defaults.Keys)
        {
            stash[id] = InputMap.ActionGetEvents(id).ToArray();
            InputMap.ActionEraseEvents(id);
        }
        return stash;
    }

    public static void Resume(Dictionary<string, InputEvent[]> stash)
    {
        HoldWatcher.Resume();
        foreach (var (id, events) in stash)
        {
            InputMap.ActionEraseEvents(id);
            foreach (var e in events)
                InputMap.ActionAddEvent(id, e);
        }
    }

    /// <summary>Keys of the Mod Loader menu and mod windows. Empty when the loader does not offer them.</summary>
    public static IReadOnlyList<(string Title, Chord Chord)> ModKeys()
    {
        var result = new List<(string, Chord)>();
        try
        {
            CollectModKeys(result);
        }
        catch (System.Exception)   // older or changed Mod Loader: no mod key conflicts
        {
            result.Clear();
        }
        return result;
    }

    // Own method: a missing Hotkeys member fails when this method is compiled, which happens inside the try above.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void CollectModKeys(List<(string, Chord)> result)
    {
        void Add(MelvorModLoader.ModWindow? w)
        {
            if (w?.Key is { IsNone: false } k)
                result.Add((w.Title, new Chord(InputKind.Key, (long)k.Key, k.Ctrl, k.Shift, k.Alt)));
        }
        Add(MelvorModLoader.Hotkeys.Menu);
        foreach (var w in MelvorModLoader.Hotkeys.Windows)
            Add(w);
    }
}
