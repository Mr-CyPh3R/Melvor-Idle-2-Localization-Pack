using Godot;

namespace CustomKeyBindings;

/// <summary>
/// Our own tooltip on the board of the settings window. Godot's TooltipText popup ignores the page theme and
/// the game theme draws it without a background.
/// </summary>
public static class HoverTip
{
    public static void Attach(Control target, Control host, string text)
    {
        PanelContainer? tip = null;
        ulong token = 0;   // a newer enter or exit cancels a pending show
        void Hide()
        {
            token++;
            if (tip != null && GodotObject.IsInstanceValid(tip))
                tip.QueueFree();
            tip = null;
        }
        target.MouseEntered += () =>
        {
            ulong mine = ++token;
            target.GetTree().CreateTimer(0.5).Timeout += () =>
            {
                if (mine == token && GodotObject.IsInstanceValid(target) && target.IsVisibleInTree()
                    && target is not BaseButton { Disabled: true })
                    tip = Show(host, text, target.GetGlobalMousePosition());
            };
        };
        target.MouseExited += Hide;
        target.TreeExiting += Hide;
        target.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) Hide(); };
    }

    static PanelContainer Show(Control host, string text, Vector2 mouse)
    {
        var tip = CaptureDialog.Framed(host);
        tip.TopLevel = true;
        tip.ZIndex = 100;
        tip.MouseFilter = Control.MouseFilterEnum.Ignore;
        if (tip.GetThemeStylebox("panel").Duplicate() is StyleBox style)
        {
            style.SetContentMargin(Side.Left, 10);
            style.SetContentMargin(Side.Right, 10);
            style.SetContentMargin(Side.Top, 6);
            style.SetContentMargin(Side.Bottom, 6);
            tip.AddThemeStyleboxOverride("panel", style);
        }
        tip.AddChild(new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore, AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled });
        host.AddChild(tip);
        KeyNames.Own(tip);
        tip.Size = tip.GetCombinedMinimumSize();
        tip.Position = (mouse + new Vector2(12, 18)).Clamp(Vector2.Zero, tip.GetViewportRect().Size - tip.Size);
        return tip;
    }
}
