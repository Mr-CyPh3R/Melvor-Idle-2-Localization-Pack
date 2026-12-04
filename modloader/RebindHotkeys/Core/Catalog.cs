using System.Collections.Generic;
using System.Linq;

namespace RebindHotkeys.Core;

/// <summary>
/// A game input action shown on the page. Unused: the game never reads it, so the row is grey.
/// Note: an English hint added to the row's tooltip. Held: the game acts while the key is down, so the page
/// shows "(Hold)" and offers no timed Hold.
/// </summary>
public record ActionInfo(string Id, string Group, string Name, bool Unused = false, string? Note = null, bool Held = false);

/// <summary>
/// The game's input actions in page order (spec, "Aktionen und Gruppen"). Developer actions
/// (open_debug_menu, open_woodcutting, open_smithing) are left out on purpose.
/// </summary>
public static class Catalog
{
    public static readonly IReadOnlyList<ActionInfo> Actions =
    [
        new("save_data", "General", "Save game", Unused: true),
        new("toggle_fullscreen", "General", "Toggle fullscreen"),
        new("pause_resume", "General", "Pause / resume"),
        new("skip_animation", "General", "Skip animation"),
        new("dismiss_queued_notifications", "General", "Dismiss notifications"),
        new("open_bank", "Navigation", "Open bank", Unused: true),
        new("open_milestones", "Navigation", "Open milestones", Unused: true),
        new("manual_eat", "Combat", "Eat food"),
        new("cycle_loadout_stats", "Combat", "Cycle loadout stats"),
        new("show_equipment_stats_tooltip", "Combat", "Show equipment stats", Held: true),
        new("open_context_menu", "Mouse & selection", "Open context menu"),
        new("zoom_in", "Mouse & selection", "Zoom in"),
        new("zoom_out", "Mouse & selection", "Zoom out"),
        new("delete_bank_tab", "Mouse & selection", "Delete bank tab"),
        new("pin_to_sidebar", "Mouse & selection", "Pin to sidebar", Unused: true),
        new("interact_with_tooltip", "Mouse & selection", "Interact with tooltip", Held: true),
        new("select_multiple_modifier", "Mouse & selection", "Select multiple", Held: true),
        // The bank checks the physical Shift key for ranges (ItemStackGridScroller), not this action.
        new("select_range_modifier", "Mouse & selection", "Select range", Note: "The bank always uses Shift for this", Held: true),
        new("format_number_k", "Number input", "Thousands (K)"),
        new("format_number_m", "Number input", "Millions (M)"),
        new("format_number_b", "Number input", "Billions (B)"),
        new("format_number_t", "Number input", "Trillions (T)"),
    ];

    public static readonly IReadOnlyList<string> Groups = Actions.Select(a => a.Group).Distinct().ToList();

    public static ActionInfo? Find(string id) => Actions.FirstOrDefault(a => a.Id == id);
}
