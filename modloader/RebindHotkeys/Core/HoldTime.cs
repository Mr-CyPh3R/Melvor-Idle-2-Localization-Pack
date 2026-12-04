using System.Collections.Generic;
using System.Globalization;

namespace RebindHotkeys.Core;

/// <summary>How long a key is held for a Hold binding: the choices on the page and in bindings.json.</summary>
public static class HoldTime
{
    public const double Default = 0.5;
    public static readonly IReadOnlyList<double> Options = [0.3, 0.5, 0.75, 1, 1.5, 2];

    /// <summary>"0.75 s", "1 s".</summary>
    public static string Label(double seconds) => seconds.ToString(CultureInfo.InvariantCulture) + " s";
}
