using System.Collections.Generic;
using System.Linq;

namespace CustomKeyBindings.Core;

/// <summary>
/// A game input action shown on the page. Unused: the game never reads it, so the row is grey.
/// Note: an English hint added to the row's tooltip. Held: the game acts while the key is down, so the page
/// shows "(Hold)" and offers no timed Hold. Description: one English line under the name (from where the game
/// reads the action). Mod: the display name of the mod that listed the action in its keybinds.json (null for
/// game actions); such an action has the Group "mod:" + its folder name.
/// </summary>
public record ActionInfo(string Id, string Group, string Name, bool Unused = false, string? Note = null, bool Held = false,
    string? Description = null, string? Mod = null)
{
    /// <summary>The name in conflict hints: "My Mod: Toggle window" for a mod action.</summary>
    public string DisplayName => Mod == null ? Name : Mod + ": " + Name;
}

/// <summary>
/// The game's input actions in page order (spec, "Aktionen und Gruppen"). Developer actions
/// (open_debug_menu, open_woodcutting, open_smithing) are left out on purpose.
/// </summary>
public static class Catalog
{
    public static readonly IReadOnlyList<ActionInfo> Actions =
    [
        new("save_data", "General", "Save game", Unused: true),
        new("toggle_fullscreen", "General", "Toggle fullscreen", Description: "Switches between window and fullscreen"),
        new("pause_resume", "General", "Pause / resume", Description: "Pauses or resumes the fight"),
        new("skip_animation", "General", "Skip animation", Description: "Skips the animation when you are defeated"),
        new("dismiss_queued_notifications", "General", "Dismiss notifications", Description: "Click a Mastery Guild notification with this to dismiss all queued ones (if turned on in Notifications)"),
        new("open_bank", "Navigation", "Open bank", Unused: true),
        new("open_milestones", "Navigation", "Open milestones", Unused: true),
        new("manual_eat", "Combat", "Eat food", Description: "Eats the selected food in combat"),
        new("cycle_loadout_stats", "Combat", "Cycle loadout stats", Description: "In the item stats window, switches which loadout the item is compared with"),
        new("show_equipment_stats_tooltip", "Combat", "Show equipment stats", Held: true, Description: "Hold over an item to show its equipment stats"),
        new("open_context_menu", "Mouse & selection", "Open context menu", Description: "Opens extra options in the bank, Farming and Ranching"),
        new("zoom_in", "Mouse & selection", "Zoom in", Description: "Makes the interface bigger"),
        new("zoom_out", "Mouse & selection", "Zoom out", Description: "Makes the interface smaller"),
        new("delete_bank_tab", "Mouse & selection", "Delete bank tab", Description: "Click a bank tab with this to delete it"),
        new("pin_to_sidebar", "Mouse & selection", "Pin to sidebar", Unused: true),
        new("interact_with_tooltip", "Mouse & selection", "Interact with tooltip", Held: true, Description: "Hold to keep a tooltip open and click inside it"),
        new("select_multiple_modifier", "Mouse & selection", "Select multiple", Held: true, Description: "Hold while clicking bank items to select several"),
        // The bank checks the physical Shift key for ranges (ItemStackGridScroller), not this action.
        new("select_range_modifier", "Mouse & selection", "Select range", Note: "The bank always uses Shift for this", Held: true,
            Description: "Hold while clicking bank items to select all in between"),
        new("format_number_k", "Number input", "Thousands (K)", Description: "In bank and shop amounts, turns the number into thousands"),
        new("format_number_m", "Number input", "Millions (M)", Description: "In bank and shop amounts, turns the number into millions"),
        new("format_number_b", "Number input", "Billions (B)", Description: "In bank and shop amounts, turns the number into billions"),
        new("format_number_t", "Number input", "Trillions (T)", Description: "In shop amounts, turns the number into trillions"),
    ];

    public static readonly IReadOnlyList<string> Groups = Actions.Select(a => a.Group).Distinct().ToList();

    /// <summary>Actions other mods listed in their keybinds.json, ordered by mod name (ModKeybinds.Merge).</summary>
    public static IReadOnlyList<ActionInfo> ModActions { get; private set; } = [];

    public static void SetModActions(IReadOnlyList<ActionInfo> actions) => ModActions = actions;

    public static IEnumerable<ActionInfo> All => Actions.Concat(ModActions);

    public static ActionInfo? Find(string id) => All.FirstOrDefault(a => a.Id == id);

    /// <summary>True for our game actions and the developer actions left out of the page; a mod may not list these.</summary>
    public static bool IsGameAction(string id) =>
        Actions.Any(a => a.Id == id) || id is "open_debug_menu" or "open_woodcutting" or "open_smithing";
}
