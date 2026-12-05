using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CustomKeyBindings.Core;

/// <summary>
/// bindings.json: only the rows the player changed, two columns each.
/// { "version": 1, "actions": { "pause_resume": ["Key:80", null] }, "holdSeconds": 0.5 }
/// </summary>
public static class BindingStore
{
    /// <summary>The file format this version writes and reads. A file with a higher version is left alone.</summary>
    public const int Version = 1;

    /// <summary>
    /// True when the file says it has a newer format ("version" above Version): written by a newer release of the
    /// mod. Missing file, missing version or an unreadable file: false.
    /// </summary>
    public static bool Newer(string path) => Safe(() =>
        File.Exists(path) && JsonNode.Parse(File.ReadAllText(path))?["version"] is JsonValue v
        && v.TryGetValue(out double version) && version > Version, false);

    /// <summary>
    /// The changed rows. Missing file: empty. Unreadable file or a newer format: null, so the caller keeps the defaults and does
    /// not overwrite the file. Game actions marked Unused and unreadable chords are dropped; unknown actions are
    /// kept, so a mod that is removed for a while keeps its keys.
    /// </summary>
    public static Dictionary<string, Chord?[]>? Load(string path)
    {
        if (!File.Exists(path))
            return [];
        if (Newer(path))
            return null;
        // Everything inside Safe: JsonObject reports duplicate keys (ArgumentException) only while enumerating.
        return Safe(() =>
        {
            if (JsonNode.Parse(File.ReadAllText(path))?["actions"] is not JsonObject actions)
                return null;
            var result = new Dictionary<string, Chord?[]>();
            foreach (var (id, value) in actions)
            {
                if (Catalog.Find(id) is { Unused: true } || value is not JsonArray columns)
                    continue;
                var slots = new Chord?[2];
                for (int i = 0; i < 2 && i < columns.Count; i++)
                    slots[i] = columns[i] is JsonValue v && v.TryGetValue(out string? s) ? Chord.Parse(s) : null;
                result[id] = slots;
            }
            return result;
        }, null);
    }

    /// <summary>The saved hold time; missing, unreadable, newer format or not one of HoldTime.Options: HoldTime.Default.</summary>
    public static double LoadHoldSeconds(string path) => Safe(() =>
        File.Exists(path) && !Newer(path) && JsonNode.Parse(File.ReadAllText(path))?["holdSeconds"] is JsonValue v
        && v.TryGetValue(out double seconds) && HoldTime.Options.Contains(seconds) ? seconds : HoldTime.Default, HoldTime.Default);

    /// <summary>Runs read; a broken or unreadable file gives fallback instead of an exception.</summary>
    static T Safe<T>(System.Func<T> read, T fallback)
    {
        try
        {
            return read();
        }
        catch (System.Exception e) when (e is JsonException or IOException or System.InvalidOperationException
                                             or System.ArgumentException or System.UnauthorizedAccessException)
        {
            return fallback;
        }
    }

    /// <summary>Writes through a temporary file so a crash never leaves half a file behind.</summary>
    public static void Save(string path, IReadOnlyDictionary<string, Chord?[]> custom, double holdSeconds = HoldTime.Default)
    {
        var actions = new JsonObject();
        foreach (var (id, slots) in custom)
            actions[id] = new JsonArray(slots[0]?.ToString(), slots[1]?.ToString());
        var root = new JsonObject { ["version"] = Version, ["actions"] = actions, ["holdSeconds"] = holdSeconds };
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, path, overwrite: true);
    }
}
