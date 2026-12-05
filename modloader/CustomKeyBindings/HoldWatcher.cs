using System.Collections.Generic;
using System.Linq;
using Godot;
using CustomKeyBindings.Core;

namespace CustomKeyBindings;

/// <summary>
/// Fires actions bound with Hold. The key must stay down for Seconds; then the action is pressed (as an
/// InputEventAction, so _Input handlers and Input.IsActionPressed both see it) until the key is released.
/// Hold chords never go into the InputMap, so the key does nothing before that.
/// </summary>
public static class HoldWatcher
{
    /// <summary>The player's hold time (HoldTime.Options), set from bindings.json and the page.</summary>
    public static double Seconds = HoldTime.Default;
    /// <summary>Set while a key is captured: nothing fires.</summary>
    public static bool Suspended;
    static bool _waitForRelease;

    /// <summary>After a capture: a key still held from it (the new Hold binding) must be let go first.</summary>
    public static void Resume()
    {
        Suspended = false;
        _waitForRelease = true;
    }

    static readonly Dictionary<string, Chord[]> Bindings = [];
    static readonly Dictionary<(string Id, Chord Chord), (double Since, bool Fired)> Down = [];
    static SceneTree? _tree;

    public static void Start(SceneTree tree)
    {
        _tree = tree;
        tree.ProcessFrame += Tick;
    }

    /// <summary>Replaces the Hold chords of an action; a pressed action is released first.</summary>
    public static void Set(string id, IEnumerable<Chord> holds)
    {
        foreach (var key in Down.Keys.Where(k => k.Id == id).ToList())
        {
            if (Down[key].Fired)
                Send(id, false);
            Down.Remove(key);
        }
        Bindings[id] = holds.ToArray();
    }

    static void Tick()
    {
        double now = Time.GetTicksMsec() / 1000.0;
        // Typing in a text field (bank search) never fires an action.
        bool typing = _tree?.Root.GuiGetFocusOwner() is LineEdit or TextEdit;
        if (_waitForRelease)
        {
            if (Bindings.Values.SelectMany(c => c).Any(IsDown))
                return;
            _waitForRelease = false;
        }
        foreach (var (id, chords) in Bindings)
        {
            foreach (var chord in chords)
            {
                var key = (id, chord);
                if (Suspended || typing || !IsDown(chord))
                {
                    if (Down.Remove(key, out var was) && was.Fired)
                        Send(id, false);
                }
                else if (!Down.TryGetValue(key, out var state))
                    Down[key] = (now, false);
                else if (!state.Fired && now - state.Since >= Seconds)
                {
                    Down[key] = (state.Since, true);
                    Send(id, true);
                }
            }
        }
    }

    static bool IsDown(Chord c)
    {
        bool main = c.Kind == InputKind.Key ? Input.IsKeyPressed((Key)c.Code) : Input.IsMouseButtonPressed((MouseButton)c.Code);
        return main && Modifier(Key.Ctrl, c.Ctrl, c) && Modifier(Key.Shift, c.Shift, c)
               && Modifier(Key.Alt, c.Alt, c) && Modifier(Key.Meta, c.Meta, c);
    }

    // Exact modifiers, like the InputMap: Hold M does not fire while Alt is down. A held modifier is its own key.
    static bool Modifier(Key modifier, bool wanted, Chord c) =>
        (c.Kind == InputKind.Key && c.Code == (long)modifier) || Input.IsKeyPressed(modifier) == wanted;

    static void Send(string id, bool pressed) =>
        Input.ParseInputEvent(new InputEventAction { Action = id, Pressed = pressed, Strength = pressed ? 1f : 0f });
}
