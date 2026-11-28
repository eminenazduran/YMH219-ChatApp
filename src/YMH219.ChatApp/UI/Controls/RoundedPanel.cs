using System.ComponentModel;
using System.Drawing.Drawing2D;
using YMH219.ChatApp.UI.Theme;

namespace YMH219.ChatApp.UI.Controls;

/// <summary>
/// Kart ve konteynerler için yuvarlatılmış köşeli, ince kenarlıklı panel.
/// </summary>
public sealed class RoundedPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 12;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = AppTheme.Surface;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = AppTheme.Border;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int BorderThickness { get; set; } = 1;

    public RoundedPanel()
    {
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Şeffaf köşelerin düzgün görünmesi için üst bileşen arka planı temizlenir.
        if (Parent is not null)
        {
            using var brush = new SolidBrush(Parent.BackColor);
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = AppTheme.CreateRoundedPath(rect, CornerRadius);
        using var fill = new SolidBrush(FillColor);
        g.FillPath(fill, path);

        if (BorderThickness > 0 && BorderColor != Color.Transparent)
        {
            using var pen = new Pen(BorderColor, BorderThickness);
            g.DrawPath(pen, path);
        }
    }
}
