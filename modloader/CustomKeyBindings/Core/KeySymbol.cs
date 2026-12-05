namespace CustomKeyBindings.Core;

/// <summary>Punctuation keys shown as their character ("Ctrl+=" like many programs), so no language sees "Equal".</summary>
public static class KeySymbol
{
    /// <summary>The character for a printable punctuation keycode, null for letters, digits, space and named keys.</summary>
    public static string? Of(long code) =>
        code is > 32 and < 127 and not (>= '0' and <= '9') and not (>= 'A' and <= 'Z') and not (>= 'a' and <= 'z')
            ? ((char)code).ToString()
            : null;
}
