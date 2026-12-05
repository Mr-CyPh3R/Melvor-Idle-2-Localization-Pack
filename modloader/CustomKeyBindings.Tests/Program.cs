// Assert-based tests for the Godot-free core. Exit code 1 when a check fails.
using System.Text.RegularExpressions;
using CustomKeyBindings.Core;

// --pot: print the translation template (Languages/CustomKeyBindings.pot) instead of testing.
if (args is ["--pot"])
{
    Console.Write(Texts.Pot());
    return 0;
}

int failures = 0;
void Check(bool ok, string name)
{
    if (!ok) { failures++; Console.WriteLine("FAIL " + name); }
}
// The repository root: the first folder above the test binary that holds "modloader".
string RepoDir()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modloader")))
        dir = dir.Parent;
    return dir?.FullName ?? throw new DirectoryNotFoundException("modloader");
}

// Chord
var c = new Chord(InputKind.Key, 83, Ctrl: true, Shift: true);
Check(Chord.Parse(c.ToString()) == c, "Chord_RoundTrip");
Check(Chord.Parse("Mouse:2") == new Chord(InputKind.Mouse, 2), "Chord_ParseMouse");
Check(Chord.Parse("garbage") == null, "Chord_ParseBad");
Check(Chord.Parse("Key:") == null && Chord.Parse("Hyper+Key:80") == null, "Chord_ParseBadParts");

var holdM = new Chord(InputKind.Key, 77, Alt: true, Hold: true);
Check(holdM.ToString() == "Hold+Alt+Key:77" && Chord.Parse(holdM.ToString()) == holdM, "Chord_HoldRoundTrip");
Check(Chord.Parse("Key:77")?.Hold == false, "Chord_TapByDefault");

// Slots
var space = new Chord(InputKind.Key, 32);
var r = Slots.Assign(new Chord?[] { space, null }, 1, space);
Check(r[0] == null && r[1] == space, "Assign_DuplicateInRow_ClearsOther");
r = Slots.Assign(new Chord?[] { space, null }, 1, space with { Hold = true });
Check(r[0] == null && r[1] == space with { Hold = true }, "Assign_HoldOfSameKeyInRow_ClearsOther");
var p = new Chord(InputKind.Key, 80);
r = Slots.Assign(new Chord?[] { space, p }, 0, null);
Check(r[0] == null && r[1] == p, "Assign_Clear");

// Catalog
Check(Catalog.Actions.Count == 22, "Catalog_Count");   // 18 active + 4 unused
Check(Catalog.Actions.Count(a => a.Unused) == 4, "Catalog_Unused");
Check(Catalog.Actions.All(a => Catalog.Groups.Contains(a.Group)), "Catalog_Groups");
Check(Catalog.Groups.SequenceEqual(["General", "Navigation", "Combat", "Mouse & selection", "Number input"]), "Catalog_GroupOrder");
Check(!Catalog.Actions.Any(a => a.Id is "open_debug_menu" or "open_woodcutting" or "open_smithing"), "Catalog_NoDevActions");
Check(Catalog.Actions.All(a => !a.Name.Contains('–') && !a.Name.Contains('—') && !a.Name.Contains(" - ")), "Catalog_NoDashes");
Check(Catalog.Actions[0].Id == "save_data" && Catalog.Actions[0].Unused, "Catalog_SaveFirst");
// The bank checks the physical Shift key for ranges (ItemStackGridScroller), whatever Select range is bound to.
Check(Catalog.Find("select_range_modifier")?.Note == "The bank always uses Shift for this", "Catalog_SelectRangeNote");
Check(Catalog.Actions.Count(a => a.Note != null) == 1, "Catalog_OneNote");
// Every used action explains itself in one line; unused rows only say "Not used by the game yet".
Check(Catalog.Actions.All(a => a.Unused == string.IsNullOrEmpty(a.Description)), "Catalog_Descriptions");
Check(Catalog.Actions.All(a => a.Description is not string d || !d.Contains('–') && !d.Contains('—') && !d.Contains(" - ")), "Catalog_DescriptionsNoDashes");
// The game reads these while the key is down (Tooltip, ItemInfoTooltip, ItemStackGridScroller): no timed Hold.
Check(Catalog.Actions.Where(a => a.Held).Select(a => a.Id).SequenceEqual(
    ["show_equipment_stats_tooltip", "interact_with_tooltip", "select_multiple_modifier", "select_range_modifier"]), "Catalog_HeldActions");

// ConflictFinder
var lmb = new Chord(InputKind.Mouse, 1);
var enter = new Chord(InputKind.Key, 4194309);
var f1 = new Chord(InputKind.Key, 4194332);
var defs = new Dictionary<string, IReadOnlyList<Chord>>
{
    ["pause_resume"] = [space],
    ["skip_animation"] = [lmb, space],
    ["manual_eat"] = [enter],
};
var vis = new Dictionary<string, Chord?[]> { ["pause_resume"] = [space, null], ["skip_animation"] = [lmb, space] };
var res = ConflictFinder.Find(vis, defs, []);
Check(res.TryGetValue("pause_resume", out var pr) && pr.Count == 1 && pr[0] == new Conflict("Skip animation", Soft: true, IsMod: false), "Find_DefaultOverlap_IsSoft");
Check(res.TryGetValue("skip_animation", out var sk) && sk.Single().OtherName == "Pause / resume", "Find_DefaultOverlap_BothRows");
vis["manual_eat"] = [space, null];
res = ConflictFinder.Find(vis, defs, []);
Check(res.TryGetValue("manual_eat", out var me) && me.Count == 2 && me.All(x => !x.Soft), "Find_NewOverlap_IsHard");
Check(res["pause_resume"].Any(x => x.OtherName == "Eat food" && !x.Soft), "Find_NewOverlap_OtherRowHard");
var vis2 = new Dictionary<string, Chord?[]> { ["pause_resume"] = [f1, null] };
res = ConflictFinder.Find(vis2, defs, [("Mods", f1)]);
Check(res.TryGetValue("pause_resume", out var pm) && pm.Single() == new Conflict("Mods", Soft: false, IsMod: true), "Find_ModKey_IsHard");
var vis3 = new Dictionary<string, Chord?[]> { ["pause_resume"] = [p, null], ["manual_eat"] = [p with { Ctrl = true }, null] };
Check(ConflictFinder.Find(vis3, defs, []).Count == 0, "Find_ModifiersDiffer_NoConflict");
// Same key as tap on one row and Hold on another: a conflict (no delayed taps).
var vis5 = new Dictionary<string, Chord?[]> { ["pause_resume"] = [p with { Hold = true }, null], ["manual_eat"] = [p, null] };
res = ConflictFinder.Find(vis5, defs, []);
Check(res.TryGetValue("manual_eat", out var hm) && hm.Single() == new Conflict("Pause / resume", Soft: false, IsMod: false), "Find_HoldAndTapSameKey_IsHard");
res = ConflictFinder.Find(new Dictionary<string, Chord?[]> { ["pause_resume"] = [f1 with { Hold = true }, null] }, defs, [("Mods", f1)]);
Check(res.ContainsKey("pause_resume"), "Find_HoldOnModKey_IsHard");
res = ConflictFinder.Find(new Dictionary<string, Chord?[]> { ["pause_resume"] = [space with { Hold = true }, null], ["skip_animation"] = [lmb, space] }, defs, []);
Check(res["skip_animation"].Single() == new Conflict("Pause / resume", Soft: false, IsMod: false), "Find_HoldOfDefaultKey_IsHard");
var vis4 = new Dictionary<string, Chord?[]> { ["open_bank"] = [p, null], ["pause_resume"] = [p, null] };
Check(ConflictFinder.Find(vis4, defs, []).Count == 0, "Find_UnusedIgnored");
Catalog.SetModActions([new ActionInfo("m.full", "mod:M", "Full", Mod: "My Mod")]);
var f11 = new Chord(InputKind.Key, 4194342);   // Key.F11
var visMod = new Dictionary<string, Chord?[]> { ["toggle_fullscreen"] = [f11, null], ["m.full"] = [f11, null] };
var defsMod = new Dictionary<string, IReadOnlyList<Chord>> { ["toggle_fullscreen"] = [f11], ["m.full"] = [f11] };
var rm = ConflictFinder.Find(visMod, defsMod, []);
Check(rm["toggle_fullscreen"].Single() == new Conflict("My Mod: Full", Soft: false, IsMod: false)
      && rm["m.full"].Single() == new Conflict("Toggle fullscreen", Soft: false, IsMod: false), "Find_ModAction_IsHard");
Catalog.SetModActions([]);

// Hints: fixed key texts in the game's scenes (en_GB.po msgids)
Check(Hints.Find("ENTER") is { ActionId: "manual_eat", Whole: true }, "Hints_EatBadge");
Check(Hints.Find("SPACEBAR") is { ActionId: "pause_resume", Whole: true }, "Hints_PauseBadge");
Check(Hints.Find("[color=#FFD16D]Middle Mouse Click[/color] [color=light_gray]on Bank Tab[/color]\n[color=#E9DFC1]Delete Bank Tab[color=light_gray]")
      is { ActionId: "delete_bank_tab", Whole: false }, "Hints_DeleteTab");
Check(Hints.Find("[color=#FFD16D]Ctrl + Left Click[/color]\n[color=#E9DFC1]Select additional Item[/color]")?.ActionId == "select_multiple_modifier", "Hints_SelectMultiple");
Check(Hints.Find("[color=#FFD16D]Alt (Hold)[/color]: [color=#E9DFC1]Interact[/color]")?.ActionId == "interact_with_tooltip", "Hints_Interact");
Check(Hints.Find("[color=#FFD16D]Shift + Left Click[/color]\n[color=#E9DFC1]Select bulk Items[/color]") == null, "Hints_ShiftRangeHardcoded");
Check(Hints.Find("ENTER ") == null && Hints.Find("Pause Fight") == null, "Hints_NoMatch");
Check(Hints.ReplaceKey("[color=#FFD16D]Mittlere Maustaste[/color] [color=light_gray]auf Tab[/color]\n[color=#E9DFC1]Tab löschen", "Mouse 8")
      == "[color=#FFD16D]Mouse 8[/color] [color=light_gray]auf Tab[/color]\n[color=#E9DFC1]Tab löschen", "Hints_ReplaceFirstKey");
// The hint shows the first bound key; when that is the game's first default key, the game's own text stays.
Check(Hints.ShowsDefault([space, null], [space]), "Hints_DefaultAgain_KeepsGameText");
Check(Hints.ShowsDefault([null, space], [space, lmb]), "Hints_FirstShownIsDefault");
Check(!Hints.ShowsDefault([p, space], [space]), "Hints_OtherKey_Rewrites");
Check(!Hints.ShowsDefault([null, null], [space]), "Hints_Cleared_Rewrites");
Check(Hints.ReplaceKey("no tags here", "Mouse 8") == "no tags here", "Hints_ReplaceNoTag");
// Whole badges are upper case in the player's language: Turkish i becomes İ.
Check(Hints.Upper("Geri al", "tr") == "GERİ AL" && Hints.Upper("Space", "en") == "SPACE" && Hints.Upper("Space", "") == "SPACE", "Hints_UpperByLanguage");
// The Notifications toggle names its key in plain text: "Ctrl/CMD", "Strg/CMD" in German.
var dismissHint = Hints.Find("Ctrl/CMD + Click to dismiss all guild notifications");
Check(dismissHint is { ActionId: "dismiss_queued_notifications", Whole: false, DropClick: true }, "Hints_DismissToggle");
Check(dismissHint is not null && Hints.ReplaceKey("Strg/CMD + Klick schließt alle Gilden-Benachrichtigungen", "Alt", dismissHint.KeyPattern)
      == "Alt + Klick schließt alle Gilden-Benachrichtigungen", "Hints_DismissToggle_German");
Check(dismissHint is not null && Hints.ReplaceKey("Tüm lonca bildirimlerini kapatmak için Ctrl/CMD + Tıkla", "Alt", dismissHint.KeyPattern)
      == "Tüm lonca bildirimlerini kapatmak için Alt + Tıkla", "Hints_DismissToggle_KeyInMiddle");
// "+ Click" is already in that text: Ctrl+Alt+Left Click shows as "Ctrl+Alt", a key without the click stays whole.
Check(Hints.DropClick("Ctrl+Alt+Left Click", "Left Click") == "Ctrl+Alt", "Hints_DropClick_Modifiers");
Check(Hints.DropClick("Q", "Left Click") == "Q", "Hints_DropClick_Key");
Check(Hints.DropClick("Left Click", "Left Click") == "Left Click", "Hints_DropClick_PlainClick");
// Interface setting: "Shift", in German "Umschalttaste (Shift)", in French "Maj (Shift)".
var statsSetting = Hints.Find("Equipment tooltips will always show the Item Stats panel, instead of only while holding Shift.");
Check(statsSetting is { ActionId: "show_equipment_stats_tooltip", Whole: false }, "Hints_StatsSetting");
Check(statsSetting is not null
      && Hints.ReplaceKey("statt nur bei gedrückter Umschalttaste (Shift).", "Alt", statsSetting.KeyPattern) == "statt nur bei gedrückter Alt."
      && Hints.ReplaceKey("et pas seulement en maintenant Maj (Shift).", "Alt", statsSetting.KeyPattern) == "et pas seulement en maintenant Alt."
      && Hints.ReplaceKey("al mantener pulsada la tecla Shift.", "Alt", statsSetting.KeyPattern) == "al mantener pulsada la tecla Alt.",
      "Hints_StatsSetting_Translations");
// Texts the game writes from code into a label of an owner node: found by owner type, never by Find.
Check(Hints.Find("anything") == null, "Hints_Find_SkipsWatched");
var tooltipHint = Hints.WatchedBy("ItemInfoTooltip").SingleOrDefault();
Check(tooltipHint is { ActionId: "show_equipment_stats_tooltip", Property: "ItemStatsHintLabel" }, "Hints_Watched_Tooltip");
Check(tooltipHint is not null
      && Hints.ReplaceKey("[color=#FFD16D]Hold Shift[/color] to show [b]Item Stats[/b]", "Alt", tooltipHint.KeyPattern)
      == "[color=#FFD16D]Hold Alt[/color] to show [b]Item Stats[/b]", "Hints_Watched_Tooltip_KeepsHold");
var cycleHint = Hints.WatchedBy("ItemStatsPanel").SingleOrDefault();
Check(cycleHint is { ActionId: "cycle_loadout_stats", Property: "CycleLoadoutsHintLabel" }
      && Hints.ReplaceKey("(Cycle Loadouts with [color=#FFD16D]Q[/color])", "E", cycleHint.KeyPattern)
      == "(Cycle Loadouts with [color=#FFD16D]E[/color])", "Hints_Watched_Cycle");
var guildHint = Hints.WatchedBy("BaseMasteryGuildTaskNotification`1").SingleOrDefault();
Check(guildHint is { ActionId: "dismiss_queued_notifications", Property: "DismissHintLabel", DropClick: true }
      && Hints.ReplaceKey("Klick zum Schließen | Ctrl + Klick, um alle zu schließen", "Alt", guildHint.KeyPattern)
      == "Klick zum Schließen | Alt + Klick, um alle zu schließen"
      && Hints.ReplaceKey("Click to dismiss | Cmd + Click to dismiss all", "Alt", guildHint.KeyPattern)
      == "Click to dismiss | Alt + Click to dismiss all", "Hints_Watched_GuildNotification");
Check(!Hints.WatchedBy("Label").Any(), "Hints_Watched_OtherType");

// Mod keybinds
bool Game(string id) => Catalog.IsGameAction(id);
var log = new List<string>();
var mk = ModKeybinds.Parse("""
    { "version": 1, "mod": "My Mod", "actions": [
      { "id": "mymod.toggle", "name": "Toggle window", "description": "Opens it" },
      { "id": "mymod.sell", "name": "Quick sell", "held": true } ] }
    """, "MyMod", Game, log.Add);
Check(mk is { Count: 2 } && mk[0] == new ActionInfo("mymod.toggle", "mod:MyMod", "Toggle window", Description: "Opens it", Mod: "My Mod")
      && mk[1].Held && mk[1].DisplayName == "My Mod: Quick sell", "ModKeybinds_Parse");
Check(ModKeybinds.Parse("\uFEFF{ // note\n \"mod\": \"M\", \"actions\": [ { \"id\": \"m.a\", \"name\": \"A\" }, ] }", "M", Game, log.Add) is { Count: 1 },
      "ModKeybinds_Lenient");
Check(ModKeybinds.Parse("""
      { "mod": "M", "actions": [ { "id": "pause_resume", "name": "X" }, { "id": "open_smithing", "name": "Y" },
      { "name": "no id" }, { "id": "m.ok", "name": "Ok" } ] }
      """, "M", Game, log.Add) is [{ Id: "m.ok" }], "ModKeybinds_SkipsGameAndBad");
Check(ModKeybinds.Parse("""{ "mod": "   ", "actions": [] }""", "M", Game, log.Add) == null
      && ModKeybinds.Parse("""{ "mod": "M", "actions": {} }""", "M", Game, log.Add) == null
      && ModKeybinds.Parse("""{ "mod": "M", "actions": [ { "id": 5, "name": "A" } ] }""", "M", Game, log.Add) is { Count: 0 }
      && ModKeybinds.Parse("{ not json", "M", Game, log.Add) == null
      && ModKeybinds.Parse("""{ "version": 2, "mod": "M", "actions": [] }""", "M", Game, log.Add) == null, "ModKeybinds_BadShapes");
var merged = ModKeybinds.Merge([
    ("b", [new ActionInfo("x.a", "mod:b", "A", Mod: "Zed")]),
    ("A", [new ActionInfo("x.a", "mod:A", "A2", Mod: "Zed"), new ActionInfo("x.b", "mod:A", "B", Mod: "Zed")]),
    ("c", [new ActionInfo("c.a", "mod:c", "C", Mod: "alpha")])], log.Add);
Check(merged.Select(a => a.Group + "/" + a.Id).SequenceEqual(["mod:c/c.a", "mod:A/x.a", "mod:A/x.b"]), "ModKeybinds_SameNameTwoFolders");
Catalog.SetModActions(merged);
Check(Catalog.Find("x.b")?.Mod == "Zed" && Catalog.All.Count() == Catalog.Actions.Count + 3 && !Catalog.IsGameAction("x.b"), "Catalog_ModActions");
Catalog.SetModActions([]);
Check(ModKeybinds.Summary([new ActionInfo("a.a", "mod:A", "A", Mod: "A")]) == "1 mod key binding from 1 mod"
      && ModKeybinds.Summary(merged) == "3 mod key bindings from 2 mods" && ModKeybinds.Summary([]) == "0 mod key bindings from 0 mods",
      "ModKeybinds_Summary");
// A keybinds.json over 1 MB is skipped before it is read; a normal one next to it still loads.
string modsTmp = Path.Combine(Path.GetTempPath(), "CustomKeyBindingsMods_" + Guid.NewGuid().ToString("N"));
try
{
    Directory.CreateDirectory(Path.Combine(modsTmp, "Big"));
    Directory.CreateDirectory(Path.Combine(modsTmp, "Small"));
    File.WriteAllText(Path.Combine(modsTmp, "Big", "keybinds.json"),
        "{ \"mod\": \"Big\", \"actions\": [ { \"id\": \"big.a\", \"name\": \"A\" } ], \"pad\": \"" + new string('x', 1_100_000) + "\" }");
    File.WriteAllText(Path.Combine(modsTmp, "Small", "keybinds.json"), """{ "mod": "Small", "actions": [ { "id": "small.a", "name": "A" } ] }""");
    var bigLog = new List<string>();
    var loaded = ModKeybinds.LoadAll(modsTmp, Game, bigLog.Add);
    Check(loaded is [{ Id: "small.a" }] && bigLog.Any(l => l.StartsWith("Big/keybinds.json skipped")), "ModKeybinds_LoadAll_SkipsHuge");
}
finally
{
    Directory.Delete(modsTmp, true);
}

// Translated names keep the "+" joiner, so a translated click is still cut from a hint that says "+ Click".
Check(Hints.DropClick("Strg+Alt+Linksklick", "Linksklick") == "Strg+Alt" && Hints.DropClick("Strg+M", "Linksklick") == "Strg+M",
      "Hints_DropClick_Translated");
// Texts: every English text in one list (source of the .pot and the .po checks)
Check(Texts.All.Distinct().Count() == Texts.All.Count, "Texts_NoDuplicates");
Check(Catalog.Actions.All(a => Texts.All.Contains(a.Name) && (a.Description == null || Texts.All.Contains(a.Description))
      && (a.Note == null || Texts.All.Contains(a.Note))) && Catalog.Groups.All(Texts.All.Contains), "Texts_ContainsCatalog");
Check(new[] { "Ctrl", "Space", "Left Click", "{0} (Hold)", "{0} s", "Cancel" }.All(Texts.All.Contains) && !Texts.All.Contains("{0}"),
      "Texts_KeysAndTemplates");
Check(Texts.Pot().Contains("msgid \"Also used by: {0}\"\nmsgstr \"\"")
      && Texts.Pot().StartsWith("msgid \"\"\nmsgstr \"\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n")
      && Texts.Escape("a\nb") == "a\\nb", "Texts_Pot");
Check(HoldTime.Label(0.5, s => s) == "0.5 s" && HoldTime.Label(1.5, s => s == "{0} s" ? "{0} Sek." : s) == "1.5 Sek.", "HoldTime_LabelTranslated");
Check(HoldTime.Label(0.5, s => s, "de") == "0,5 s" && HoldTime.Label(0.75, s => s, "fr") == "0,75 s"
      && HoldTime.Label(1.5, s => s, "pt_BR") == "1,5 s" && HoldTime.Label(0.5, s => s, "ja") == "0.5 s"
      && HoldTime.Label(0.5, s => s, "en_GB") == "0.5 s" && HoldTime.Label(1, s => s, "de") == "1 s"
      && HoldTime.Label(0.5, s => s, "") == "0.5 s", "HoldTime_LabelDecimalComma");
Check(KeySymbol.Of(61) == "=" && KeySymbol.Of(45) == "-" && KeySymbol.Of(44) == "," && KeySymbol.Of(91) == "["
      && KeySymbol.Of(65) == null && KeySymbol.Of(48) == null && KeySymbol.Of(32) == null && KeySymbol.Of(4194309) == null,
      "KeySymbol_Punctuation");
Check(Texts.KeyName("Clear", s => "Leeren") == "Clear" && Texts.KeyName("Space", s => s == "Space" ? "Leertaste" : s) == "Leertaste"
      && Texts.KeyName("Ctrl", s => s == "Ctrl" ? "Strg" : s) == "Strg" && Texts.KeyName("F5", s => "x") == "F5", "Texts_KeyNameOnlyListed");
string NumDe(string s) => s switch { "Numpad {0}" => "Num {0}", "Enter" => "Eingabe", _ => s };
Check(Texts.KeyName("Kp Enter", NumDe) == "Num Eingabe" && Texts.KeyName("Kp 5", NumDe) == "Num 5"
      && Texts.KeyName("Kp Add", NumDe) == "Num +" && Texts.KeyName("Kp Divide", NumDe) == "Num /"
      && Texts.KeyName("Kp Enter", s => s) == "Numpad Enter" && Texts.All.Contains("Numpad {0}"), "Texts_KeyNameNumpad");
// Every literal text the mod sends through Tr, MakeButton, Header or Choice is in the list.
string src = Path.Combine(RepoDir(), "modloader", "CustomKeyBindings");
var literals = Directory.GetFiles(src, "*.cs").SelectMany(f => Regex.Matches(File.ReadAllText(f),
    @"\b(?:Tr|MakeButton|Header|Choice)\(""((?:[^""\\]|\\.)+)""").Select(m => m.Groups[1].Value)).Distinct().ToList();
var missingTexts = literals.Where(l => !Texts.All.Contains(l)).ToList();
Check(literals.Count > 20 && missingTexts.Count == 0, "Texts_CoverSource" + (missingTexts.Count > 0 ? ": " + missingTexts[0] : ""));

// .po files: parser, and every shipped language has every text
var po = PoFile.Parse("msgid \"\"\nmsgstr \"\"\n\"Language: de\\n\"\n\n# c\nmsgid \"A \\\"b\\\"\"\nmsgstr \"\"\n\"X\"\n\"Y\"\n");
Check(po.Language == "de" && po.Entries["A \"b\""] == "XY" && po.Entries.Count == 1, "Po_Parse");
Check(PoFile.Parse("msgid \"\"\r\nmsgstr \"\"\r\n\"Language: fr\\n\"\r\n\r\nmsgid \"A\"\r\nmsgstr \"B\"\r\n") is { Language: "fr" } crlf
      && crlf.Entries["A"] == "B", "Po_ParseCrlf");
// Every shipped language: all texts, nothing empty, same placeholders, no dashes, right locale.
string langDir = Path.Combine(RepoDir(), "modloader", "CustomKeyBindings", "Languages");
foreach (string poPath in Directory.GetFiles(langDir, "*.po"))
{
    string code = Path.GetFileNameWithoutExtension(poPath);
    var (lang, entries) = PoFile.Parse(File.ReadAllText(poPath));
    var bad = Texts.All.Where(t => !entries.TryGetValue(t, out var s) || s.Length == 0
        || !Regex.Matches(s, @"\{\d\}").Select(m => m.Value).Order().SequenceEqual(Regex.Matches(t, @"\{\d\}").Select(m => m.Value).Order())
        || s.Contains('–') || s.Contains('—') || s.Contains(" - ")).ToList();
    Check(PoFile.Locales.TryGetValue(code, out var want) && lang == want && bad.Count == 0,
          "Po_Complete_" + code + (bad.Count > 0 ? ": " + bad[0] : ""));
}
Check(Directory.GetFiles(langDir, "*.po").Length >= 1, "Po_FilesPresent");
// The shipped template matches the texts; after a text change regenerate it with --pot.
Check(File.ReadAllText(Path.Combine(langDir, "CustomKeyBindings.pot")).Replace("\r\n", "\n") == Texts.Pot(), "Pot_UpToDate");

// BindingStore
string tmp = Path.Combine(Path.GetTempPath(), "CustomKeyBindingsTests_" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(tmp);
string file = Path.Combine(tmp, "bindings.json");
try
{
    Check(BindingStore.Load(Path.Combine(tmp, "none.json")) is { Count: 0 }, "Load_Missing_ReturnsEmpty");
    BindingStore.Save(file, new Dictionary<string, Chord?[]> { ["pause_resume"] = [p, null] });
    var back = BindingStore.Load(file);
    Check(back != null && back["pause_resume"][0] == p && back["pause_resume"][1] == null, "Save_Load_RoundTrip");
    Check(!File.Exists(file + ".tmp"), "Save_NoTempLeft");
    File.WriteAllText(file, "{ not json");
    Check(BindingStore.Load(file) == null, "Load_Corrupt_ReturnsNull");
    File.WriteAllText(file, """{"version":1,"actions":{"nope":["Key:80",null],"open_bank":["Key:80",null],"manual_eat":["bad",null]}}""");
    var u = BindingStore.Load(file);
    Check(u != null && u.ContainsKey("nope") && !u.ContainsKey("open_bank") && u["manual_eat"][0] == null, "Load_UnknownAction_Kept");
    File.WriteAllText(file, """{"version":1,"actions":{"manual_eat":"Key:80"}}""");
    Check(BindingStore.Load(file) is { Count: 0 }, "Load_WrongShape_Ignored");
    // Hand-edit mistake: System.Text.Json throws on duplicate keys only while enumerating.
    File.WriteAllText(file, """{"version":1,"actions":{"pause_resume":["Key:80",null],"pause_resume":["Key:79",null]}}""");
    Check(BindingStore.Load(file) == null, "Load_DuplicateAction_ReturnsNull");
    File.WriteAllText(file, """{"version":1,"actions":{},"actions":{}}""");
    Check(BindingStore.Load(file) == null, "Load_DuplicateRoot_ReturnsNull");

    // Hold time: one of HoldTime.Options, anything else is the default.
    Check(HoldTime.Default == 0.5 && HoldTime.Options.Contains(HoldTime.Default), "HoldTime_DefaultIsOption");
    BindingStore.Save(file, new Dictionary<string, Chord?[]> { ["pause_resume"] = [p, null] }, holdSeconds: 1.5);
    Check(BindingStore.LoadHoldSeconds(file) == 1.5 && BindingStore.Load(file)?["pause_resume"][0] == p, "HoldTime_RoundTrip");
    Check(BindingStore.LoadHoldSeconds(Path.Combine(tmp, "none.json")) == HoldTime.Default, "HoldTime_MissingFile");
    File.WriteAllText(file, """{"version":1,"actions":{},"holdSeconds":0.42}""");
    Check(BindingStore.LoadHoldSeconds(file) == HoldTime.Default, "HoldTime_NotAnOption");
    File.WriteAllText(file, """{"version":1,"actions":{},"holdSeconds":"long"}""");
    Check(BindingStore.LoadHoldSeconds(file) == HoldTime.Default, "HoldTime_WrongType");
    File.WriteAllText(file, "{ not json");
    Check(BindingStore.LoadHoldSeconds(file) == HoldTime.Default, "HoldTime_Corrupt");
    // A file from a newer format: not read and not overwritten, so going back to an older version loses nothing.
    File.WriteAllText(file, "{\"version\":2,\"actions\":{\"pause_resume\":[\"Key:80\",null]},\"holdSeconds\":1.5}");
    Check(BindingStore.Newer(file) && BindingStore.Load(file) == null && BindingStore.LoadHoldSeconds(file) == HoldTime.Default,
          "Load_NewerVersion_Skipped");
    File.WriteAllText(file, "{\"actions\":{\"pause_resume\":[\"Key:80\",null]}}");
    Check(!BindingStore.Newer(file) && BindingStore.Load(file)?["pause_resume"][0] == p, "Load_NoVersion_IsVersion1");
    BindingStore.Save(file, new Dictionary<string, Chord?[]>());
    Check(!BindingStore.Newer(file) && !BindingStore.Newer(Path.Combine(tmp, "none.json")), "Newer_OwnFileAndMissing");
    Check(HoldTime.Label(0.75, s => s) == "0.75 s" && HoldTime.Label(1, s => s) == "1 s", "HoldTime_Label");
}
finally
{
    Directory.Delete(tmp, true);
}

Console.WriteLine(failures == 0 ? "ALL PASS" : $"{failures} FAILED");
return failures == 0 ? 0 : 1;
