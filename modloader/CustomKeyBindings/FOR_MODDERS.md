# Show your mod's hotkeys in Custom Key Bindings

Custom Key Bindings adds a **Key Bindings** page to the Melvor Idle 2 settings. Your mod can list its own hotkeys
there too. They appear at the bottom of the page under a header with your mod's name, and players can change
them, clear them, reset them and see conflicts with the game's keys, just like the game's own rows.

What you need:

* Your hotkeys are Godot input actions in the `InputMap` instead of fixed keys.
* A small `keybinds.json` file in your mod folder.

There is no code dependency. Your mod does not reference `CustomKeyBindings.dll`, and it runs exactly as before
when Custom Key Bindings is not installed. Players who want to change your keys install both mods.

## Step 1: Create your actions in `OnLoad`

Create each action once, with its default key. Only add the key when the action does not exist yet.

```csharp
using Godot;
using MelvorModLoader;

public class MyMod : IMod
{
    public void OnLoad(ModContext ctx)
    {
        Add("mymod.toggle_window", Key.F7);
        Add("mymod.quick_sell", Key.F8);
    }

    static void Add(string id, Key key)
    {
        if (InputMap.HasAction(id))
            return;
        InputMap.AddAction(id);
        // Device = -1: any keyboard, like the game's own actions.
        InputMap.ActionAddEvent(id, new InputEventKey { Keycode = key, Device = -1 });
    }
}
```

Mouse buttons work the same way with `InputEventMouseButton { ButtonIndex = MouseButton.Middle, Device = -1 }`.
Set `CtrlPressed`, `ShiftPressed`, `AltPressed` or `MetaPressed` on the event for a key combination.

Create your actions in `OnLoad`. Custom Key Bindings reads `keybinds.json` after every mod has loaded, so the load
order does not matter. An action you create later (for example after a timer) still works: its row stays grey
with "Not set up by the mod" until the action exists, then it becomes active.

## Step 2: Ask for the action, not the key

Check the action wherever you checked the key before:

```csharp
ctx.Frame += () =>
{
    if (Input.IsActionJustPressed("mymod.toggle_window"))
        ToggleWindow();
};
```

In a node of your own you can use `_Input` instead:

```csharp
public override void _Input(InputEvent @event)
{
    if (@event.IsActionPressed("mymod.toggle_window"))
        ToggleWindow();
}
```

Both see the player's new keys at once, including timed Hold bindings that Custom Key Bindings offers.

## Step 3: Add `keybinds.json`

Put `keybinds.json` directly into your mod folder, next to your DLL (`Mods/<your folder>/keybinds.json`).
UTF-8, JSON. Comments and trailing commas are allowed.

```json
{
  "version": 1,
  "mod": "My Mod",
  "actions": [
    { "id": "mymod.toggle_window", "name": "Toggle window", "description": "Opens the My Mod window" },
    { "id": "mymod.quick_sell", "name": "Quick sell", "held": true }
  ]
}
```

| Field | Required | Meaning |
|---|---|---|
| `version` | no | How the file is built, 1 when missing. See [What `version` is for](#what-version-is-for). |
| `mod` | yes | The header above your rows. |
| `actions[].id` | yes | The name of your action in the `InputMap`. |
| `actions[].name` | yes | The row's name. |
| `actions[].description` | no | One line under the name. |
| `actions[].held` | no | `true`: your mod acts while the key is down. The row shows "(Hold)" and offers no timed Hold. |

Rows appear in the order of the list. Names and descriptions are shown as you write them; they are not
translated.

### What `version` is for

`version` describes how this file is built. It is not the version of your mod or of Custom Key Bindings.
Today there is only one layout, version 1, so you can leave the field out.

It is there for later. If a future release of Custom Key Bindings changes the layout of `keybinds.json`,
files in the new layout say `"version": 2`. An older Custom Key Bindings that only knows version 1 skips such
a file and writes a line to `MelvorModLoader.log`, instead of reading it wrong. Write a higher number only
when you use a newer layout; otherwise your file stays at 1.

The player's own `bindings.json` works the same way. Custom Key Bindings writes `"version": 1` into it. A file
written by a newer release is neither read nor overwritten, so going back to an older release loses no keys.

### Rules

* **Ids:** use `<yourmod>.<action>`, for example `mymod.toggle_window`. That keeps them apart from other mods.
* **Game actions are never yours.** An id that is one of the game's actions (including Godot's built in
  `ui_*` actions) is skipped. Your mod cannot take over or change a game key.
* **The same id in two mods:** the mod whose folder comes first alphabetically keeps it, the other one is
  skipped.
* **Mistakes are skipped, never fatal.** An unreadable file, a file over 1 MB, invalid JSON, or a missing or
  empty `mod`: the whole file is skipped. An action without `id` or `name`: only that action is skipped. Unknown fields are
  ignored. Every skip writes one line to `MelvorModLoader.log`, starting with `[CustomKeyBindings]`.

## Who owns the keys

Once you list an action in `keybinds.json`, its keys belong to Custom Key Bindings while it is installed:

* Set your default keys **only when you create the action** (Step 1). Do not write events into it later.
  Whatever is in the `InputMap` when Custom Key Bindings reads your actions is your default, the target of
  "Reset" and "Reset all".
* The player's keys are saved in Custom Key Bindings' own `bindings.json`. If the player removes your mod for a
  while, the keys are kept and come back when your mod does.

If your mod has its own key settings or key file, turn them off when Custom Key Bindings is installed, so the two
do not overwrite each other. Look for its DLL in the folders next to yours (checking for a loaded assembly is
not enough, because your mod may load first):

```csharp
using System.IO;
using System.Linq;

static bool CustomKeyBindingsInstalled(ModContext ctx)
{
    string mods = Path.GetDirectoryName(ctx.Directory.TrimEnd('/', '\\'))!;
    return Directory.GetDirectories(mods).Any(dir => File.Exists(Path.Combine(dir, "CustomKeyBindings.dll")));
}
```

## Showing the current key in your interface

If your interface names a key ("Press F7 to open"), read it from the `InputMap` instead of writing it into the
text. The player can change it at any time while the game runs, so read it again when you show the text.

```csharp
static string KeyText(string id) =>
    InputMap.HasAction(id) && InputMap.ActionGetEvents(id).OfType<InputEventKey>().FirstOrDefault() is { } key
        ? key.AsText()
        : "";
```

## Testing

1. Install your mod and Custom Key Bindings.
2. Start the game. `MelvorModLoader.log` has a line like `[CustomKeyBindings] 2 mod key bindings from 1 mod`,
   and a line for anything that was skipped.
3. Open Settings, Key Bindings and scroll to the bottom: your header and rows are there.
4. Change one of your keys and check that your mod reacts to the new key and no longer to the old one.
5. Restart the game: the new key is still in place.
