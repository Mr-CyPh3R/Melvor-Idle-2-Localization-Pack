using System.Collections.Generic;
using System.Linq;
using Godot;
using MelvorModLoader;
using RebindHotkeys.Core;

namespace RebindHotkeys;

/// <summary>
/// Keeps the game's fixed key texts ("ENTER" on the eat button, the bank's hint bar) in step with the
/// bindings. Rows the player never changed keep the game's own, translated text.
/// </summary>
public static class HintLabels
{
    record Entry(Control Node, Hint Hint, string Original, Node.AutoTranslateModeEnum Mode);
    static readonly List<Entry> Entries = [];

    public static void Start(ModContext ctx)
    {
        ctx.Tree.NodeAdded += node =>
        {
            // A node re-added to the tree already carries our text, so it is matched by reference first.
            if (node is not (Label or RichTextLabel) || Entries.Any(e => e.Node == node) || Hints.Find(TextOf(node)) is not Hint hint)
                return;
            var control = (Control)node;
            var entry = new Entry(control, hint, TextOf(node), control.AutoTranslateMode);
            Entries.Add(entry);
            Update(entry);
        };
        RebindHotkeysMod.Changed += () =>
        {
            Entries.RemoveAll(e => !GodotObject.IsInstanceValid(e.Node));
            foreach (var entry in Entries)
                Update(entry);
        };
    }

    static void Update(Entry e)
    {
        if (!RebindHotkeysMod.Custom.TryGetValue(e.Hint.ActionId, out var slots)
            || Hints.ShowsDefault(slots, InputMapBridge.Defaults.GetValueOrDefault(e.Hint.ActionId) ?? []))
        {
            e.Node.AutoTranslateMode = e.Mode;
            SetText(e.Node, e.Original);
            return;
        }
        string name = KeyNames.Format(slots.FirstOrDefault(s => s != null));
        if (e.Hint.DropClick)
            name = Hints.DropClick(name, KeyNames.Tr("Left Click"));
        string key = string.Format(KeyNames.Tr(e.Hint.Template), name);
        e.Node.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        SetText(e.Node, e.Hint.Whole
            ? key.ToUpperInvariant()
            : Hints.ReplaceKey(TranslationServer.Translate(e.Original).ToString(), key, e.Hint.KeyPattern));
    }

    static string TextOf(Node node) => node switch
    {
        Label l => l.Text,
        RichTextLabel r => r.Text,
        _ => "",
    };

    static void SetText(Control node, string text)
    {
        if (node is Label l)
            l.Text = text;
        else if (node is RichTextLabel r)
            r.Text = text;
    }
}
