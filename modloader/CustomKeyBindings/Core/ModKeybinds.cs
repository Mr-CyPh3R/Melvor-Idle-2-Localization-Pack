using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CustomKeyBindings.Core;

/// <summary>
/// keybinds.json in another mod's folder: the hotkeys that mod wants on our page.
/// { "version": 1, "mod": "My Mod", "actions": [ { "id": "mymod.toggle", "name": "Toggle window",
///   "description": "Opens it", "held": false } ] }
/// A foreign file is a trust boundary: anything unreadable is skipped with a log line, never thrown.
/// </summary>
public static class ModKeybinds
{
    /// <summary>A keybinds.json larger than this is skipped unread (it lists a few hotkeys, not megabytes).</summary>
    public const long MaxBytes = 1024 * 1024;

    static readonly JsonDocumentOptions Lenient = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>The file's valid actions; null when the whole file is skipped.</summary>
    public static IReadOnlyList<ActionInfo>? Parse(string json, string folder, Func<string, bool> isGameAction, Action<string> log)
    {
        string where = folder + "/keybinds.json";
        IReadOnlyList<ActionInfo>? Skip(string reason)
        {
            log(where + " skipped: " + reason);
            return null;
        }
        // Everything inside the try: JsonObject reports duplicate keys (ArgumentException) only while enumerating.
        try
        {
            if (JsonNode.Parse(json.TrimStart('\uFEFF'), documentOptions: Lenient) is not JsonObject root)
                return Skip("not a JSON object");
            if (root["version"] is JsonValue v && v.TryGetValue(out double version) && version > 1)
                return Skip("version " + version + " is newer than this Custom Key Bindings");
            if (Text(root["mod"]) is not string mod || mod.Trim().Length == 0)
                return Skip("\"mod\" is missing or empty");
            if (root["actions"] is not JsonArray actions)
                return Skip("\"actions\" is not a list");

            var result = new List<ActionInfo>();
            foreach (var node in actions)
            {
                if (node is not JsonObject action || Text(action["id"]) is not string id || id.Length == 0
                    || Text(action["name"]) is not string name || name.Length == 0)
                {
                    log(where + ": action without \"id\" or \"name\" skipped");
                    continue;
                }
                if (isGameAction(id))
                {
                    log(where + ": \"" + id + "\" is a game action, skipped");
                    continue;
                }
                bool held = action["held"] is JsonValue h && h.TryGetValue(out bool b) && b;
                result.Add(new ActionInfo(id, "mod:" + folder, name, Held: held, Description: Text(action["description"]), Mod: mod.Trim()));
            }
            return result;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or ArgumentException)
        {
            return Skip(e.Message);
        }
    }

    static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue(out string? s) ? s : null;

    /// <summary>
    /// All files together: the first folder (OrdinalIgnoreCase, the loader's order) keeps an id, later ones get a
    /// log line. Ordered by mod name ignoring case, then folder, then file order.
    /// </summary>
    public static IReadOnlyList<ActionInfo> Merge(IEnumerable<(string Folder, IReadOnlyList<ActionInfo> Actions)> files, Action<string> log)
    {
        var taken = new Dictionary<string, string>();
        var kept = new List<(string Folder, int Index, ActionInfo Action)>();
        foreach (var (folder, actions) in files.OrderBy(f => f.Folder, StringComparer.OrdinalIgnoreCase))
            foreach (var action in actions)
            {
                if (taken.TryGetValue(action.Id, out var owner))
                {
                    log(folder + "/keybinds.json: \"" + action.Id + "\" already listed by " + owner + ", skipped");
                    continue;
                }
                taken[action.Id] = folder;
                kept.Add((folder, kept.Count, action));
            }
        return kept.OrderBy(k => k.Action.Mod, StringComparer.OrdinalIgnoreCase)
            .ThenBy(k => k.Folder, StringComparer.OrdinalIgnoreCase).ThenBy(k => k.Index)
            .Select(k => k.Action).ToList();
    }

    /// <summary>The log line after loading: "3 mod key bindings from 2 mods", "1 mod key binding from 1 mod".</summary>
    public static string Summary(IReadOnlyList<ActionInfo> actions)
    {
        int mods = actions.Select(a => a.Group).Distinct().Count();
        return $"{actions.Count} mod key binding{(actions.Count == 1 ? "" : "s")} from {mods} mod{(mods == 1 ? "" : "s")}";
    }

    /// <summary>Reads &lt;modsDir&gt;/*/keybinds.json; a file that cannot be read or is over MaxBytes gets a log line.</summary>
    public static IReadOnlyList<ActionInfo> LoadAll(string modsDir, Func<string, bool> isGameAction, Action<string> log)
    {
        var files = new List<(string, IReadOnlyList<ActionInfo>)>();
        try
        {
            foreach (var dir in Directory.GetDirectories(modsDir))
            {
                string path = Path.Combine(dir, "keybinds.json");
                string folder = Path.GetFileName(dir);
                if (!File.Exists(path))
                    continue;
                try
                {
                    if (new FileInfo(path).Length > MaxBytes)
                    {
                        log(folder + "/keybinds.json skipped: larger than 1 MB");
                        continue;
                    }
                    if (Parse(File.ReadAllText(path), folder, isGameAction, log) is { } actions)
                        files.Add((folder, actions));
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    log(folder + "/keybinds.json skipped: " + e.Message);
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log("Mods folder not readable: " + e.Message);
        }
        return Merge(files, log);
    }
}
