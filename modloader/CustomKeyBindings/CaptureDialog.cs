using System;
using Godot;
using CustomKeyBindings.Core;

namespace CustomKeyBindings;

/// <summary>Small windows over the settings panel: key capture, the right click menu and the Reset all question.</summary>
public static class CaptureDialog
{
    /// <summary>
    /// Waits for one key, combination or mouse button. Esc cancels. No game action fires meanwhile.
    /// allowHold: a key or button kept down for HoldWatcher.Seconds becomes a Hold binding, shown with a bar.
    /// </summary>
    public static void Capture(Control host, bool allowHold, Action<Chord> done)
    {
        var overlay = Overlay(host, dim: true);
        var box = Window(overlay);
        box.AddChild(CenteredLabel(KeyNames.Tr("Press a key or a combination like Alt+M")));
        if (allowHold)
            box.AddChild(CenteredLabel(KeyNames.Tr("Keep it held for a Hold binding")));
        var held = CenteredLabel("");   // what is down so far: "Alt+..." or the key being held
        box.AddChild(held);
        var bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(240, 8), Visible = false };
        box.AddChild(bar);
        box.AddChild(CenteredLabel(KeyNames.Tr("Esc to cancel")));
        IgnoreMouse(overlay);   // every click goes to the overlay and becomes the binding
        KeyNames.Own(overlay);
        overlay.MouseFilter = Control.MouseFilterEnum.Stop;

        var stash = InputMapBridge.Suspend();
        bool modifierOnly = false;   // only modifiers pressed so far: releasing one binds what is held
        Chord? pending = null;       // key or button held while the Hold bar fills
        bool closed = false;
        void Close(Chord? chord)
        {
            if (closed)
                return;
            closed = true;
            InputMapBridge.Resume(stash);
            overlay.QueueFree();   // also stops the bar's tween
            if (chord is Chord c)
                done(c);
        }
        void Begin(Chord? chord)
        {
            modifierOnly = false;
            if (chord is not Chord c)
                return;
            if (!allowHold || c.Kind == InputKind.Mouse && c.Code is >= 4 and <= 7)   // wheel steps cannot be held
            {
                Close(c);
                return;
            }
            pending = c;
            held.Text = KeyNames.Format(c);
            bar.Visible = true;
            var tween = overlay.CreateTween();
            tween.TweenProperty(bar, "value", bar.MaxValue, HoldWatcher.Seconds);
            tween.TweenCallback(Callable.From(() => Close(c with { Hold = true })));
        }
        overlay.GuiInput += e =>
        {
            overlay.AcceptEvent();
            switch (e)
            {
                case InputEventKey { Echo: true }:
                    return;
                case InputEventKey { Pressed: true, Keycode: Key.Escape }:
                    Close(null);
                    return;
                // Let go before the bar is full: a normal binding.
                case InputEventKey { Pressed: false } k when pending is Chord p && p.Kind == InputKind.Key && InputMapBridge.ToChord(k)?.Code == p.Code:
                    Close(p);
                    return;
                case InputEventMouseButton { Pressed: false } m when pending is Chord p && p.Kind == InputKind.Mouse && (long)m.ButtonIndex == p.Code:
                    Close(p);
                    return;
                case InputEvent when pending != null:   // anything else while a key is held is ignored
                    return;
                case InputEventKey k when IsModifier(k.Keycode):
                    if (k.Pressed)
                        modifierOnly = true;
                    else if (modifierOnly)
                    {
                        Close(InputMapBridge.ToChord(k));   // Ctrl held, Shift released: Ctrl+Shift
                        return;
                    }
                    held.Text = Held(k);
                    return;
                case InputEventKey { Pressed: true } k:
                    Begin(InputMapBridge.ToChord(k));
                    return;
                case InputEventMouseButton { Pressed: true } m:
                    Begin(InputMapBridge.ToChord(m));
                    return;
            }
        };
        overlay.TreeExiting += () => Close(null);   // panel closed while waiting: put the game's keys back
        Callable.From(overlay.GrabFocus).CallDeferred();
    }

    /// <summary>Right click menu at the mouse: Clear and Reset.</summary>
    public static void Options(Control host, Control at, Action clear, Action reset)
    {
        var overlay = Overlay(host, dim: false);
        var panel = Framed(host);
        overlay.AddChild(panel);
        var box = new VBoxContainer();
        Padded(panel, 8).AddChild(box);
        box.AddChild(Choice("Clear", overlay, clear));
        box.AddChild(Choice("Reset", overlay, reset));
        KeyNames.Own(overlay);
        overlay.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true } || e is InputEventKey { Pressed: true, Keycode: Key.Escape })
            {
                overlay.AcceptEvent();
                overlay.QueueFree();
            }
        };
        Vector2 mouse = at.GetGlobalMousePosition();
        Callable.From(() =>
        {
            panel.Position = mouse.Clamp(Vector2.Zero, overlay.Size - panel.Size);
            overlay.GrabFocus();
        }).CallDeferred();
    }

    /// <summary>"Reset all key bindings to their defaults?" with Cancel and Reset all.</summary>
    public static void ConfirmResetAll(Control host, Action confirmed)
    {
        var overlay = Overlay(host, dim: true);
        var box = Window(overlay);
        box.AddChild(new Label
        {
            Text = KeyNames.Tr("Reset all key bindings and the hold time to their defaults?"),
            AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(320, 0),
        });
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 16);
        buttons.AddChild(Choice("Cancel", overlay, () => { }));
        buttons.AddChild(Choice("Reset all", overlay, confirmed));
        box.AddChild(buttons);
        KeyNames.Own(overlay);
        overlay.GuiInput += e =>
        {
            if (e is InputEventKey { Pressed: true, Keycode: Key.Escape })
            {
                overlay.AcceptEvent();
                overlay.QueueFree();
            }
        };
        Callable.From(overlay.GrabFocus).CallDeferred();
    }

    /// <summary>A screen-sized layer above the settings panel that takes all input.</summary>
    static Control Overlay(Control host, bool dim)
    {
        var overlay = new Control
        {
            TopLevel = true,
            ZIndex = 100,
            MouseFilter = Control.MouseFilterEnum.Stop,
            FocusMode = Control.FocusModeEnum.All,
        };
        host.AddChild(overlay);
        // The game hides the panel instead of freeing it; a hidden dialog must not wait (capture keeps every key off).
        overlay.VisibilityChanged += () => { if (!overlay.IsVisibleInTree()) overlay.QueueFree(); };
        overlay.Position = Vector2.Zero;
        overlay.Size = overlay.GetViewportRect().Size;
        if (dim)
        {
            var shade = new ColorRect { Color = new Color(0, 0, 0, 0.5f), MouseFilter = Control.MouseFilterEnum.Ignore };
            overlay.AddChild(shade);
            shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        return overlay;
    }

    /// <summary>A centred game panel; returns the box to put its content in.</summary>
    static VBoxContainer Window(Control overlay)
    {
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        overlay.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var panel = Framed(overlay.GetParent<Control>());
        center.AddChild(panel);
        var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        box.AddThemeConstantOverride("separation", 16);
        Padded(panel, 24).AddChild(box);
        return box;
    }

    /// <summary>A panel with the board of the settings window (host is that window).</summary>
    internal static PanelContainer Framed(Control host)
    {
        var panel = new PanelContainer();
        if (host.GetNodeOrNull<PanelContainer>("MarginContainer/PanelContainer")?.GetThemeStylebox("panel") is StyleBox style)
            panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    static MarginContainer Padded(Control parent, int margin)
    {
        var padding = new MarginContainer();
        foreach (string side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
            padding.AddThemeConstantOverride(side, margin);
        parent.AddChild(padding);
        return padding;
    }

    static Button Choice(string text, Control overlay, Action action)
    {
        var button = SettingsPage.MakeButton(text);
        button.CustomMinimumSize = new Vector2(120, 0);
        button.Pressed += () =>
        {
            overlay.QueueFree();
            action();
        };
        return button;
    }

    static void IgnoreMouse(Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is Control control)
                control.MouseFilter = Control.MouseFilterEnum.Ignore;
            IgnoreMouse(child);
        }
    }

    static Label CenteredLabel(string text) => new()
    {
        Text = text,
        HorizontalAlignment = HorizontalAlignment.Center,
        AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
    };

    static string Held(InputEventWithModifiers e)
    {
        var names = new System.Collections.Generic.List<string>();
        if (e.CtrlPressed) names.Add(KeyNames.Modifier(Key.Ctrl));
        if (e.ShiftPressed) names.Add(KeyNames.Modifier(Key.Shift));
        if (e.AltPressed) names.Add(KeyNames.Modifier(Key.Alt));
        if (e.MetaPressed) names.Add(KeyNames.Modifier(Key.Meta));
        return names.Count == 0 ? "" : string.Join("+", names) + "+...";
    }

    static bool IsModifier(Key key) => key is Key.Shift or Key.Ctrl or Key.Alt or Key.Meta;
}
