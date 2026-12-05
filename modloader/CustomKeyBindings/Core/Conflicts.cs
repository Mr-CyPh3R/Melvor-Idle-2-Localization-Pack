using System.Collections.Generic;
using System.Linq;

namespace CustomKeyBindings.Core;

/// <summary>
/// The row shares a key with OtherName. Soft: the game itself gives both actions this key (shown as a quiet
/// hint). IsMod: OtherName is a Mod Loader window, always a real conflict.
/// </summary>
public record Conflict(string OtherName, bool Soft, bool IsMod);

public static class ConflictFinder
{
    /// <summary>
    /// Conflicts per action id between the visible columns of all used actions and the mod keys.
    /// Only actions with at least one conflict are in the result.
    /// </summary>
    public static Dictionary<string, List<Conflict>> Find(
        IReadOnlyDictionary<string, Chord?[]> visible,
        IReadOnlyDictionary<string, IReadOnlyList<Chord>> defaults,
        IReadOnlyList<(string Title, Chord Chord)> modKeys)
    {
        var result = new Dictionary<string, List<Conflict>>();
        void Add(string id, Conflict conflict)
        {
            if (!result.TryGetValue(id, out var list))
                result[id] = list = [];
            if (!list.Contains(conflict))
                list.Add(conflict);
        }
        // A Hold of a default key is the player's change, not the game's own double.
        bool HasDefault(string id, Chord chord) => defaults.TryGetValue(id, out var keys) && keys.Contains(chord)
                                                   && !visible[id].Contains(chord with { Hold = true });

        // Catalog order keeps the result stable; unused and unknown actions take no part. A mod action never
        // shares a key softly: only the game gives two of its own actions the same key on purpose.
        var rows = Catalog.All
            .Where(a => !a.Unused && visible.ContainsKey(a.Id))
            .Select(a => (a.Id, Name: a.DisplayName, IsMod: a.Mod != null, Keys: visible[a.Id].OfType<Chord>().Select(c => c.Key).Distinct().ToList()))
            .ToList();
        for (int i = 0; i < rows.Count; i++)
        {
            foreach (Chord chord in rows[i].Keys)
            {
                for (int j = i + 1; j < rows.Count; j++)
                {
                    if (!rows[j].Keys.Contains(chord))
                        continue;
                    bool soft = !rows[i].IsMod && !rows[j].IsMod && HasDefault(rows[i].Id, chord) && HasDefault(rows[j].Id, chord);
                    Add(rows[i].Id, new Conflict(rows[j].Name, soft, false));
                    Add(rows[j].Id, new Conflict(rows[i].Name, soft, false));
                }
                foreach (var (title, modChord) in modKeys)
                {
                    if (modChord == chord)
                        Add(rows[i].Id, new Conflict(title, false, true));
                }
            }
        }
        return result;
    }
}
