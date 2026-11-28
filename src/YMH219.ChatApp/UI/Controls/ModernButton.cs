using System.ComponentModel;
using System.Drawing.Drawing2D;
using YMH219.ChatApp.UI.Theme;

namespace YMH219.ChatApp.UI.Controls;

/// <summary>
/// Yuvarlatılmış köşeli, hover/press geçişli modern buton bileşeni.
/// </summary>
public sealed class ModernButton : Button
{
    private bool _isHovered;
    private bool _isPressed;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 8;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = AppTheme.AccentPrimary;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color HoverColor { get; set; } = AppTheme.AccentPrimaryHover;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = Color.Transparent;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOutline { get; set; }

    public ModernButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = AppTheme.SubheadingFont;
        ForeColor = AppTheme.TextPrimary;
        Cursor = Cursors.Hand;
        Size = new Size(120, 36);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _isHovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _isHovered = false;
        _isPressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        _isPressed = true;
        Invalidate();
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _isPressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent is RoundedPanel rp ? rp.FillColor : (Parent?.BackColor ?? AppTheme.Background);
        if (parentBg == Color.Transparent) parentBg = AppTheme.Surface;
        g.Clear(parentBg);

        var rect = new Rectangle(1, 1, Width - 2, Height - 2);
        using var path = AppTheme.CreateRoundedPath(rect, CornerRadius);

        Color bgColor;
        if (!Enabled)
        {
            bgColor = Color.FromArgb(40, 50, 68);
        }
        else if (IsOutline)
        {
            bgColor = _isPressed ? AppTheme.SurfaceElevated : (_isHovered ? AppTheme.SurfaceHover : Color.Transparent);
        }
        else
        {
            bgColor = _isPressed
                ? ControlPaint.Dark(FillColor, 0.12f)
                : (_isHovered ? HoverColor : FillColor);
        }

        if (bgColor != Color.Transparent)
        {
            using var brush = new SolidBrush(bgColor);
            g.FillPath(brush, path);
        }

        Color activeBorder = IsOutline
            ? (BorderColor == Color.Transparent ? AppTheme.Border : BorderColor)
            : BorderColor;

        if (activeBorder != Color.Transparent)
        {
            using var pen = new Pen(Enabled ? activeBorder : Color.FromArgb(55, 65, 81), 1.2f);
            g.DrawPath(pen, path);
        }

        Color textColor = Enabled ? ForeColor : AppTheme.TextMuted;
        TextRenderer.DrawText(
            g,
            Text,
            Font,
            rect,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}
