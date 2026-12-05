using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace CustomKeyBindings.Core;

/// <summary>Reads the gettext files in Languages/ for the tests (the game loads them with Godot's own reader).</summary>
public static class PoFile
{
    /// <summary>File name without ".po" to the locale in its "Language:" header, the same as the Localization Pack.</summary>
    public static readonly IReadOnlyDictionary<string, string> Locales = new Dictionary<string, string>
    {
        ["de_DE"] = "de", ["fr_FR"] = "fr", ["es_ES"] = "es", ["pt_BR"] = "pt_BR", ["pt_PT"] = "pt_PT", ["ja_JP"] = "ja",
        ["pl_PL"] = "pl", ["ru_RU"] = "ru", ["zh_CN"] = "zh_CN", ["zh_TW"] = "zh_TW", ["vi_VN"] = "vi", ["tr_TR"] = "tr",
    };

    static readonly Regex Quoted = new(@"^""((?:[^""\\]|\\.)*)""$");
    static readonly Regex HeaderLanguage = new(@"^Language:\s*(\S+)\s*$", RegexOptions.Multiline);

    /// <summary>The "Language:" of the header (the entry with the empty msgid) and every other entry.</summary>
    public static (string? Language, Dictionary<string, string> Entries) Parse(string text)
    {
        var entries = new Dictionary<string, string>();
        string? language = null;
        StringBuilder? current = null, msgid = null, msgstr = null;
        void Flush()
        {
            if (msgid == null || msgstr == null)
                return;
            if (msgid.Length == 0)
                language = HeaderLanguage.Match(msgstr.ToString()) is { Success: true } m ? m.Groups[1].Value : null;
            else
                entries[msgid.ToString()] = msgstr.ToString();
            msgid = msgstr = current = null;
        }
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd('\r').Trim();
            if (line.StartsWith("msgid "))
            {
                Flush();
                current = msgid = new StringBuilder();
                line = line[6..].Trim();
            }
            else if (line.StartsWith("msgstr "))
            {
                current = msgstr = new StringBuilder();
                line = line[7..].Trim();
            }
            else if (line.Length == 0 || line.StartsWith('#'))
                continue;
            if (current != null && Quoted.Match(line) is { Success: true } q)
                current.Append(Unescape(q.Groups[1].Value));
        }
        Flush();
        return (language, entries);
    }

    static string Unescape(string s) => Regex.Replace(s, @"\\(.)", m => m.Groups[1].Value switch
    {
        "n" => "\n",
        "t" => "\t",
        var c => c,
    });
}
