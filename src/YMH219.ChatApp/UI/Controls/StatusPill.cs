using System.ComponentModel;
using System.Drawing.Drawing2D;
using YMH219.ChatApp.UI.Theme;

namespace YMH219.ChatApp.UI.Controls;

/// <summary>
/// Bağlantı veya sunucu durumunu renkli nokta ve metin etiketiyle gösteren modern durum rozeti.
/// </summary>
public sealed class StatusPill : Control
{
    private string _statusText = "Bağlı Değil";
    private Color _dotColor = AppTheme.Danger;
    private Color _pillColor = Color.FromArgb(45, 244, 63, 94);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string StatusText
    {
        get => _statusText;
        set { _statusText = value; Invalidate(); }
    }

    public StatusPill()
    {
        Size = new Size(155, 28);
        Font = AppTheme.SmallBoldFont;
        DoubleBuffered = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void SetState(string text, Color accentColor)
    {
        _statusText = text;
        _dotColor = accentColor;
        _pillColor = Color.FromArgb(38, accentColor.R, accentColor.G, accentColor.B);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent is RoundedPanel rp ? rp.FillColor : (Parent?.BackColor ?? AppTheme.Surface);
        if (parentBg == Color.Transparent) parentBg = AppTheme.Surface;
        g.Clear(parentBg);

        var rect = new Rectangle(1, 1, Width - 2, Height - 2);
        using var path = AppTheme.CreateRoundedPath(rect, Height / 2);

        using var bgBrush = new SolidBrush(_pillColor);
        g.FillPath(bgBrush, path);

        using var borderPen = new Pen(Color.FromArgb(90, _dotColor), 1f);
        g.DrawPath(borderPen, path);

        int dotSize = 8;
        int dotY = (Height - dotSize) / 2;
        using var dotBrush = new SolidBrush(_dotColor);
        g.FillEllipse(dotBrush, 12, dotY, dotSize, dotSize);

        var textRect = new Rectangle(26, 0, Width - 34, Height);
        TextRenderer.DrawText(
            g,
            _statusText,
            Font,
            textRect,
            AppTheme.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}
