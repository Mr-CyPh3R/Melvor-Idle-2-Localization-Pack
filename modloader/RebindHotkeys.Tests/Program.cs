// Assert-based tests for the Godot-free core. Exit code 1 when a check fails.
using RebindHotkeys.Core;

int failures = 0;
void Check(bool ok, string name)
{
    if (!ok) { failures++; Console.WriteLine("FAIL " + name); }
}

// Chord
var c = new Chord(InputKind.Key, 83, Ctrl: true, Shift: true);
Check(Chord.Parse(c.ToString()) == c, "Chord_RoundTrip");
Check(Chord.Parse("Mouse:2") == new Chord(InputKind.Mouse, 2), "Chord_ParseMouse");
Check(Chord.Parse("garbage") == null, "Chord_ParseBad");
Check(Chord.Parse("Key:") == null && Chord.Parse("Hyper+Key:80") == null, "Chord_ParseBadParts");

// Slots
var space = new Chord(InputKind.Key, 32);
var r = Slots.Assign(new Chord?[] { space, null }, 1, space);
Check(r[0] == null && r[1] == space, "Assign_DuplicateInRow_ClearsOther");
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

Console.WriteLine(failures == 0 ? "ALL PASS" : $"{failures} FAILED");
return failures == 0 ? 0 : 1;
