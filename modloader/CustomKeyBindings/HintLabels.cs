using System.Collections.Generic;
using System.Linq;
using Godot;
using MelvorModLoader;
using CustomKeyBindings.Core;

namespace CustomKeyBindings;

/// <summary>
/// Keeps the game's fixed key texts ("ENTER" on the eat button, the bank's hint bar) in step with the
/// bindings. Rows the player never changed keep the game's own, translated text.
/// </summary>
public static class HintLabels
{
    record Entry(Control Node, Hint Hint, string Original, Node.AutoTranslateModeEnum Mode);
    static readonly List<Entry> Entries = [];

    /// <summary>A label the game writes from code (Hint.Owner): Game is its last own text, Written ours.</summary>
    sealed class Watched(Node owner, Hint hint)
    {
        public readonly Node Owner = owner;
        public readonly Hint Hint = hint;
        public Control? Label;
        public string? Game, Written;
    }
    static readonly List<Watched> Watch = [];
    static bool _dirty;
    static string _locale = "";

    public static void Start(ModContext ctx)
    {
        ctx.Tree.NodeAdded += node =>
        {
            if (node is Control && !Watch.Any(w => w.Owner == node))
                foreach (var watched in WatchedHints(node))
                    Watch.Add(new Watched(node, watched));
            // A node re-added to the tree already carries our text, so it is matched by reference first.
            if (node is not (Label or RichTextLabel) || Entries.Any(e => e.Node == node) || Hints.Find(TextOf(node)) is not Hint hint)
                return;
            var control = (Control)node;
            var entry = new Entry(control, hint, TextOf(node), control.AutoTranslateMode);
            Entries.Add(entry);
            Update(entry);
        };
        CustomKeyBindingsMod.Changed += RewriteAll;
        // The game writes these labels on _Ready, on a language change and when other guild notifications
        // arrive, so they are checked every frame and rewritten after the game.
        ctx.Tree.ProcessFrame += Tick;
    }

    /// <summary>Writes every hint again: after a key change and after a language change.</summary>
    static void RewriteAll()
    {
        Entries.RemoveAll(e => !GodotObject.IsInstanceValid(e.Node));
        foreach (var entry in Entries)
            Update(entry);
        _dirty = true;
    }

    static IEnumerable<Hint> WatchedHints(Node node)
    {
        for (var t = node.GetType(); t != null && t.Assembly != typeof(Node).Assembly; t = t.BaseType)
            foreach (var hint in Hints.WatchedBy(t.Name))
                yield return hint;
    }

    static void Tick()
    {
        // Our rewritten texts have auto translation off, so a language change must rewrite them here.
        if (TranslationServer.GetLocale() != _locale)
        {
            _locale = TranslationServer.GetLocale();
            RewriteAll();
        }
        if (Watch.Count == 0)
            return;
        Watch.RemoveAll(w => !GodotObject.IsInstanceValid(w.Owner));
        foreach (var w in Watch)
        {
            w.Label ??= w.Owner.Get(w.Hint.Property!).AsGodotObject() as Control;
            if (w.Label == null || !GodotObject.IsInstanceValid(w.Label))
                continue;
            string text = TextOf(w.Label);
            bool fresh = text != w.Written;
            if (!fresh && !_dirty)
                continue;
            if (fresh)
                w.Game = text;
            string wanted = Rewrite(w.Hint, w.Game!) ?? w.Game!;
            if (wanted != text)
                SetText(w.Label, wanted);
            w.Written = wanted;
        }
        _dirty = false;
    }

    static void Update(Entry e)
    {
        if (Rewrite(e.Hint, TranslationServer.Translate(e.Original).ToString()) is not string text)
        {
            e.Node.AutoTranslateMode = e.Mode;
            SetText(e.Node, e.Original);
            return;
        }
        e.Node.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        SetText(e.Node, text);
    }

    /// <summary>The translated hint with the bound key in it; null while the game's own key applies.</summary>
    static string? Rewrite(Hint hint, string translated)
    {
        if (!CustomKeyBindingsMod.Custom.TryGetValue(hint.ActionId, out var slots)
            || Hints.ShowsDefault(slots, InputMapBridge.Defaults.GetValueOrDefault(hint.ActionId) ?? []))
            return null;
        string name = KeyNames.Format(slots.FirstOrDefault(s => s != null));
        if (hint.DropClick)
            name = Hints.DropClick(name, KeyNames.Tr("Left Click"));
        string key = string.Format(KeyNames.Tr(hint.Template), name);
        return hint.Whole ? Hints.Upper(key, TranslationServer.GetLocale()) : Hints.ReplaceKey(translated, key, hint.KeyPattern);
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
