using System.Collections.Generic;
using System.Globalization;

namespace CustomKeyBindings.Core;

/// <summary>How long a key is held for a Hold binding: the choices on the page and in bindings.json.</summary>
public static class HoldTime
{
    public const double Default = 0.5;
    public static readonly IReadOnlyList<double> Options = [0.3, 0.5, 0.75, 1, 1.5, 2];

    /// <summary>"0.75 s", "1 s"; tr translates the msgid "{0} s", locale ("de", "pt_BR") picks the decimal mark ("0,75 s").</summary>
    public static string Label(double seconds, System.Func<string, string> tr, string locale = "") =>
        string.Format(tr("{0} s"), seconds.ToString(Culture(locale)));

    /// <summary>The culture of a Godot locale ("pt_BR"); "" or an unknown locale gives the invariant culture.</summary>
    public static CultureInfo Culture(string locale)
    {
        try
        {
            return locale == "" ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(locale.Replace('_', '-'));
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
