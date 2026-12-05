using System.Collections.Generic;
using System.Linq;
using Godot;
using MelvorModLoader;
using CustomKeyBindings.Core;

namespace CustomKeyBindings;

/// <summary>
/// Adds "Key Bindings" under "Accessibility" in every settings panel the game creates. The sidebar button
/// and the page frame are copies of the Accessibility ones; rows use the game's own label styles.
/// </summary>
public sealed class SettingsPage
{
    const string RowsPath = "PanelContainer/MarginContainer/ScrollContainer/MarginContainer/VBoxContainer";
    static readonly Color Orange = new(1f, 0.6f, 0.2f);   // like the Mod Loader's F1 menu
    static LabelSettings? _title, _info, _titleOrange, _infoOrange, _titleGrey;
    static ModContext? _ctx;
    static Control? _headerTemplate;
    System.Action<int>? _selectHold;   // shows the hold time after Reset all
    int _shownHold = -1;               // index the dropdown shows; Select may raise ItemSelected again

    readonly Control _panel;
    readonly Button _button;
    readonly Control _page;
    readonly VBoxContainer _rows;
    readonly Label? _pageTitle;
    readonly SceneTree _tree;
    Button? _resetAll;
    string _locale = "";   // the language the texts were made in; the game can switch it while the panel is open
    readonly Dictionary<string, Row> _rowsById = [];

    record Row(ActionInfo Action, Label Name, Label Info, Label Conflicts, Button[] Slots);

    public static void Start(ModContext ctx)
    {
        _ctx = ctx;
        ctx.Tree.NodeAdded += node =>
        {
            if (node is GamesByMalcs.Melvor2.GameMenus.PauseOverlay.SettingsPanel panel)
                Callable.From(() => Attach(panel)).CallDeferred();
        };
    }

    static void Attach(Control panel)
    {
        if (!GodotObject.IsInstanceValid(panel) || panel.FindChild("KeyBindingsSettingsButton", true, false) != null)
            return;
        var sourceButton = panel.FindChild("AccessibilitySettingsButton", true, false) as Button;
        var sourceView = panel.FindChild("AccessibilitySettingsView", true, false) as Control;
        var frame = sourceView?.GetChildOrNull<Control>(0);
        if (sourceButton == null || sourceView == null || frame?.GetNodeOrNull<VBoxContainer>(RowsPath) == null || !LoadStyles())
        {
            _ctx?.Log("Settings panel layout not recognised, page not added");
            return;
        }
        _ = new SettingsPage(panel, sourceButton, sourceView, frame);
    }

    static bool LoadStyles()
    {
        _title ??= GD.Load<LabelSettings>("res://Assets/Styles/LabelSettings/fs16_bold.tres");
        _info ??= GD.Load<LabelSettings>("res://Assets/Styles/LabelSettings/fs14_regular_grey.tres");
        if (_title == null || _info == null)
            return false;
        _titleOrange ??= Tinted(_title, Orange);
        _infoOrange ??= Tinted(_info, Orange);
        _titleGrey ??= Tinted(_title, new Color(0.5f, 0.5f, 0.5f));
        return true;
    }

    static LabelSettings Tinted(LabelSettings source, Color color)
    {
        var copy = (LabelSettings)source.Duplicate();
        copy.FontColor = color;
        return copy;
    }

    SettingsPage(Control panel, Button sourceButton, Control sourceView, Control frame)
    {
        _panel = panel;
        // Scripts: keeps the click sound child; no Signals, so the game's own handlers are not copied.
        _button = (Button)sourceButton.Duplicate((int)(Node.DuplicateFlags.Groups | Node.DuplicateFlags.Scripts));
        _button.Name = "KeyBindingsSettingsButton";
        _button.Text = KeyNames.Tr("Key Bindings");
        _button.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        _button.ButtonPressed = false;
        sourceButton.AddSibling(_button);

        var copy = (Control)frame.Duplicate((int)Node.DuplicateFlags.Groups);   // no script: nothing binds to settings
        _page = new VBoxContainer
        {
            Name = "KeyBindingsSettingsView",
            Visible = false,
            SizeFlagsHorizontal = sourceView.SizeFlagsHorizontal,
            SizeFlagsVertical = sourceView.SizeFlagsVertical,
        };
        _page.AddChild(copy);
        sourceView.AddSibling(_page);
        if (copy.FindChild("Title", true, false) is Label title)
        {
            _pageTitle = title;
            title.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        }
        _rows = copy.GetNode<VBoxContainer>(RowsPath);   // Relabel empties it
        _headerTemplate = FindHeader(panel);
        PinResetAll(_rows.GetParent().GetParent<ScrollContainer>());
        Relabel();
        KeyNames.Own(_button);
        _tree = panel.GetTree();
        _tree.ProcessFrame += WatchLocale;

        _button.Pressed += Open;
        if (_button.ButtonGroup is ButtonGroup group)
            group.Pressed += pressed => { if (pressed != _button) _page.Visible = false; };
        panel.VisibilityChanged += () => { if (panel.Visible && !_button.ButtonPressed) _page.Visible = false; };
        CustomKeyBindingsMod.Changed += Refresh;
    }

    void WatchLocale()
    {
        if (!GodotObject.IsInstanceValid(_page))
            _tree.ProcessFrame -= WatchLocale;   // the game freed this settings panel
        else if (TranslationServer.GetLocale() != _locale)
            Relabel();
    }

    /// <summary>Makes every text again in the current language: the sidebar button, the title and all rows.</summary>
    void Relabel()
    {
        _locale = TranslationServer.GetLocale();
        _button.Text = KeyNames.Tr("Key Bindings");
        if (_pageTitle != null)
            _pageTitle.Text = KeyNames.Tr("Key Bindings");
        if (_resetAll != null)
            _resetAll.Text = KeyNames.Tr("Reset all");
        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }
        _rowsById.Clear();
        _shownHold = -1;
        BuildRows();
        KeyNames.Own(_page);
        Refresh();
    }

    void Open()
    {
        foreach (Node view in _page.GetParent().GetChildren())
        {
            if (view is Control control)
                control.Visible = control == _page;
        }
        Refresh();   // mod keys can change in the F1 menu meanwhile
    }

    void BuildRows()
    {
        _rows.AddChild(Header("Hold"));
        _rows.AddChild(HoldTimeRow());
        foreach (string group in Catalog.Groups)
        {
            var actions = Catalog.Actions.Where(a => a.Group == group && InputMapBridge.Has(a.Id)).ToList();
            if (actions.Count == 0)
                continue;
            _rows.AddChild(Header(group));
            foreach (var action in actions)
                _rows.AddChild(MakeRow(action));
        }
        // Other mods' actions at the bottom, one group per mod folder, already sorted by mod name. A row whose
        // action is not in the InputMap yet stays grey until its mod adds it (Refresh).
        foreach (var group in Catalog.ModActions.GroupBy(a => a.Group))
        {
            _rows.AddChild(Header(group.First().Mod!, translate: false));
            foreach (var action in group)
                _rows.AddChild(MakeRow(action));
        }
    }

    /// <summary>"Hold time" with a dropdown in the look of the game's own (copied from another settings page).</summary>
    Control HoldTimeRow()
    {
        var row = new HBoxContainer();
        var texts = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        texts.AddChild(new Label { Text = KeyNames.Tr("Hold time"), LabelSettings = _title, AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled });
        texts.AddChild(new Label
        {
            Text = KeyNames.Tr("How long a key is held for a Hold binding"),
            LabelSettings = _info,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
        });
        row.AddChild(texts);
        int current = _shownHold = HoldTime.Options.ToList().IndexOf(HoldWatcher.Seconds);
        // A copy of the game's own dropdown (Display page) with its script and look, but not its handlers. It is
        // filled after Ready, as the Display page does in Bind; before that its own entries would come back.
        var source = (_panel.FindChild("DisplaySettingsView", true, false) ?? _panel)
            .FindChildren("*", "", true, false).OfType<GamesByMalcs.Melvor2.CustomControls.CustomDropdown>().FirstOrDefault();
        if (source?.Duplicate((int)(Node.DuplicateFlags.Groups | Node.DuplicateFlags.Scripts)) is GamesByMalcs.Melvor2.CustomControls.CustomDropdown dropdown)
        {
            dropdown.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
            dropdown.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            dropdown.Ready += () =>
            {
                dropdown.ClearItems();
                foreach (double seconds in HoldTime.Options)
                    dropdown.AddItem(HoldTime.Label(seconds, KeyNames.Tr, _locale));
                KeyNames.Own(dropdown);   // the list items are made only now
                // The dropdown picks its first entry itself (deferred, raising ItemSelected): select and listen after that.
                Callable.From(() =>
                {
                    dropdown.SelectedIndex = _shownHold;
                    dropdown.ItemSelected += (_, e) => PickHold(e.Index);
                }).CallDeferred();
            };
            row.AddChild(dropdown);
            _selectHold = index => dropdown.SelectedIndex = index;
            return row;
        }
        _ctx?.Log("Game dropdown not found, using a plain one");
        var choice = new OptionButton
        {
            AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        foreach (double seconds in HoldTime.Options)
            choice.AddItem(HoldTime.Label(seconds, KeyNames.Tr, _locale));
        choice.Selected = current;
        choice.ItemSelected += index => PickHold((int)index);
        row.AddChild(choice);
        _selectHold = index => choice.Selected = index;
        return row;
    }

    void PickHold(int index)
    {
        if (index < 0 || index >= HoldTime.Options.Count || index == _shownHold)
            return;
        _shownHold = index;
        CustomKeyBindingsMod.SetHoldSeconds(HoldTime.Options[index]);
    }

    /// <summary>Puts the scroll area in a column with "Reset all" under it, so the button stays in view.</summary>
    void PinResetAll(ScrollContainer scroll)
    {
        var holder = scroll.GetParent();
        int index = scroll.GetIndex();
        var column = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        holder.RemoveChild(scroll);
        holder.AddChild(column);
        holder.MoveChild(column, index);
        scroll.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        column.AddChild(scroll);
        var reset = _resetAll = MakeButton("Reset all");
        reset.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        reset.Pressed += () => CaptureDialog.ConfirmResetAll(_panel, CustomKeyBindingsMod.ResetAll);
        column.AddChild(new HSeparator());
        column.AddChild(reset);
    }

    /// <summary>The game's "Tooltips" header on the Interface page (line, title, line), copied for our groups.</summary>
    static Control? FindHeader(Control panel)
    {
        foreach (Node node in panel.FindChildren("*", "Label", true, false))
        {
            if (node is Label { Text: "Tooltips" } label && label.GetIndex() == 1 && label.GetParent() is Control box && box.GetChildCount() == 3)
                return box;
        }
        _ctx?.Log("Game header not found, using a plain one");
        return null;
    }

    /// <summary>
    /// Centred title between two lines, a copy of the game's own header when it was found. translate: text is
    /// an English msgid; a mod name is shown as given.
    /// </summary>
    static Control Header(string text, bool translate = true)
    {
        if (translate)
            text = KeyNames.Tr(text);
        if (_headerTemplate != null && GodotObject.IsInstanceValid(_headerTemplate))
        {
            var copy = (Control)_headerTemplate.Duplicate((int)Node.DuplicateFlags.Groups);   // no script, no signals
            copy.Visible = true;
            var title = copy.GetChild<Label>(1);
            title.Text = text;
            title.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
            return copy;
        }
        var box = new HBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        box.AddChild(new HSeparator { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        box.AddChild(new Label { Text = text, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled });
        box.AddChild(new HSeparator { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        return box;
    }

    Control MakeRow(ActionInfo action)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        var texts = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        // Texts from another mod's keybinds.json are shown as its author wrote them.
        string Shown(string english) => action.Mod == null ? KeyNames.Tr(english) : english;
        var name = new Label { Text = Shown(action.Name), LabelSettings = action.Unused ? _titleGrey : _title, AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled };
        var info = new Label
        {
            LabelSettings = _info,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
            Visible = false,
        };
        texts.AddChild(name);
        if (!action.Unused && action.Description is string description)
        {
            texts.AddChild(new Label
            {
                Text = Shown(description),
                LabelSettings = _info,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
            });
        }
        texts.AddChild(info);
        row.AddChild(texts);
        // "Also used by: ..." is about the keys, so it sits under them.
        var keys = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        var conflicts = new Label
        {
            LabelSettings = _info,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Right,
            AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
            Visible = false,
        };
        keys.AddChild(buttons);
        keys.AddChild(conflicts);
        row.AddChild(keys);
        var slots = new Button[2];
        for (int i = 0; i < 2; i++)
        {
            int index = i;
            var button = MakeButton("", translate: false);
            button.CustomMinimumSize = new Vector2(120, 0);
            button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            if (action.Unused)
            {
                button.Disabled = true;
                button.Modulate = new Color(1, 1, 1, 0.5f);
            }
            else
            {
                HoverTip.Attach(button, _panel, KeyNames.Tr("Left click to assign, right click for options")
                    + (action.Note is string note ? "\n" + KeyNames.Tr(note) : ""));
                button.Pressed += () => CaptureDialog.Capture(_panel, allowHold: !action.Held,
                    chord => CustomKeyBindingsMod.Change(action.Id, Slots.Assign(Current(action.Id), index, chord)));
                button.GuiInput += e =>
                {
                    if (button.Disabled || e is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
                        return;
                    button.AcceptEvent();
                    CaptureDialog.Options(_panel, button,
                        clear: () => CustomKeyBindingsMod.Change(action.Id, Slots.Assign(Current(action.Id), index, null)),
                        reset: () => CustomKeyBindingsMod.Change(action.Id, null));
                };
            }
            slots[i] = button;
            buttons.AddChild(button);
        }
        _rowsById[action.Id] = new Row(action, name, info, conflicts, slots);
        return row;
    }

    /// <summary>A button in the look of the settings sidebar buttons. translate: text is an English msgid.</summary>
    public static Button MakeButton(string text, bool translate = true) => new()
    {
        Text = translate ? KeyNames.Tr(text) : text,
        ThemeTypeVariation = "TexturedButton8x",
        AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,   // our texts go through KeyNames.Tr
    };

    // A mod action that is not set up yet shows its saved keys (Pending), so the player sees they are kept.
    static Chord?[] Current(string id) =>
        CustomKeyBindingsMod.Custom.TryGetValue(id, out var slots) ? slots
        : CustomKeyBindingsMod.Pending.TryGetValue(id, out var saved) ? saved
        : InputMapBridge.VisibleDefault(id);

    void Refresh()
    {
        if (!GodotObject.IsInstanceValid(_page))
        {
            CustomKeyBindingsMod.Changed -= Refresh;   // the game freed this settings panel
            return;
        }
        int hold = HoldTime.Options.ToList().IndexOf(HoldWatcher.Seconds);
        if (hold != _shownHold)
        {
            _shownHold = hold;
            _selectHold?.Invoke(hold);
        }
        var visible = _rowsById.Keys.ToDictionary(id => id, Current);
        // Grey mod rows do nothing yet, so their saved keys conflict with nothing.
        var active = visible.Where(v => InputMapBridge.Has(v.Key)).ToDictionary(v => v.Key, v => v.Value);
        var conflicts = ConflictFinder.Find(active, InputMapBridge.Defaults, InputMapBridge.ModKeys());
        foreach (var (id, row) in _rowsById)
        {
            for (int i = 0; i < 2; i++)
            {
                // The game acts while these are down, as its own hints say ("Alt (Hold)").
                row.Slots[i].Text = KeyNames.Format(visible[id][i])
                    + (row.Action.Held && visible[id][i] != null ? " " + KeyNames.Tr("(Hold)") : "");
            }
            if (row.Action.Unused)
            {
                row.Info.Text = KeyNames.Tr("Not used by the game yet");
                row.Info.Visible = true;
                continue;
            }
            if (row.Action.Mod != null)
            {
                bool ready = InputMapBridge.Has(id);
                foreach (var button in row.Slots)
                {
                    button.Disabled = !ready;
                    button.Modulate = new Color(1, 1, 1, ready ? 1f : 0.5f);
                }
                row.Info.Text = KeyNames.Tr("Not set up by the mod");
                row.Info.Visible = !ready;
                if (!ready)
                {
                    row.Name.LabelSettings = _titleGrey;
                    row.Conflicts.Visible = false;
                    continue;
                }
            }
            var list = conflicts.GetValueOrDefault(id) ?? [];
            var hard = list.Where(c => !c.Soft).Select(Describe).ToList();
            var soft = list.Where(c => c.Soft).Select(Describe).ToList();
            var parts = new List<string>();
            if (hard.Count > 0)
                parts.Add(string.Format(KeyNames.Tr("Also used by: {0}"), string.Join(", ", hard)));
            if (soft.Count > 0)
                parts.Add(string.Format(KeyNames.Tr("Also: {0}"), string.Join(", ", soft)));
            row.Name.LabelSettings = hard.Count > 0 ? _titleOrange : _title;
            row.Conflicts.LabelSettings = hard.Count > 0 ? _infoOrange : _info;
            row.Conflicts.Text = string.Join("\n", parts);
            row.Conflicts.Visible = parts.Count > 0;
        }
    }

    // Names from another mod's keybinds.json ("My Mod: Full") are shown as written, never translated.
    static string Describe(Conflict c) =>
        c.IsMod ? string.Format(KeyNames.Tr("{0} (mod)"), c.OtherName)
        : Catalog.Actions.Any(a => a.Name == c.OtherName) ? KeyNames.Tr(c.OtherName) : c.OtherName;
}
