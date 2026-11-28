using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace YMH219.ChatApp.UI.Theme;

/// <summary>
/// Uygulama genelinde kullanılan modern koyu tema renk paleti, tipografi ve çizim yardımcıları.
/// </summary>
public static class AppTheme
{
    public static readonly Color Background = Color.FromArgb(11, 17, 32);         // #0B1120
    public static readonly Color Surface = Color.FromArgb(17, 24, 39);            // #111827
    public static readonly Color SurfaceElevated = Color.FromArgb(30, 41, 59);    // #1E293B
    public static readonly Color SurfaceHover = Color.FromArgb(42, 56, 78);       // #2A384E
    public static readonly Color InputBackground = Color.FromArgb(15, 23, 42);    // #0F172A
    public static readonly Color Border = Color.FromArgb(51, 65, 85);             // #334155

    public static readonly Color AccentPrimary = Color.FromArgb(99, 102, 241);    // #6366F1
    public static readonly Color AccentPrimaryHover = Color.FromArgb(129, 140, 248);
    public static readonly Color AccentOwnBubble = Color.FromArgb(79, 70, 229);   // #4F46E5
    public static readonly Color AccentSecondary = Color.FromArgb(14, 165, 233);  // #0EA5E9

    public static readonly Color Success = Color.FromArgb(16, 185, 129);          // #10B981
    public static readonly Color SuccessDark = Color.FromArgb(6, 78, 59);
    public static readonly Color Danger = Color.FromArgb(244, 63, 94);            // #F43F5E
    public static readonly Color DangerDark = Color.FromArgb(136, 19, 55);
    public static readonly Color Warning = Color.FromArgb(245, 158, 11);          // #F59E0B

    public static readonly Color PrivateBubble = Color.FromArgb(59, 29, 122);     // #3B1D7A
    public static readonly Color PrivateAccent = Color.FromArgb(167, 139, 250);   // #A78BFA

    public static readonly Color TextPrimary = Color.FromArgb(248, 250, 252);     // #F8FAFC
    public static readonly Color TextSecondary = Color.FromArgb(148, 163, 184);   // #94A3B8
    public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);       // #64748B

    public static readonly Font TitleFont = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font HeadingFont = new("Segoe UI", 11.5f, FontStyle.Bold);
    public static readonly Font SubheadingFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font SmallFont = new("Segoe UI", 8.2f, FontStyle.Regular);
    public static readonly Font SmallBoldFont = new("Segoe UI", 8.2f, FontStyle.Bold);
    public static readonly Font MonoFont = new("Consolas", 9f, FontStyle.Regular);

    private static readonly Color[] AvatarPalette =
    [
        Color.FromArgb(99, 102, 241),
        Color.FromArgb(14, 165, 233),
        Color.FromArgb(16, 185, 129),
        Color.FromArgb(245, 158, 11),
        Color.FromArgb(236, 72, 153),
        Color.FromArgb(139, 92, 246),
        Color.FromArgb(20, 184, 166)
    ];

    public static Color GetAvatarColor(string name)
    {
        if (string.IsNullOrEmpty(name))
            return AccentPrimary;

        int hash = 0;
        foreach (char c in name)
        {
            hash = (hash * 31) + char.ToUpperInvariant(c);
        }

        return AvatarPalette[Math.Abs(hash) % AvatarPalette.Length];
    }

    public static string GetInitials(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "?";

        string trimmed = name.Trim();
        return trimmed.Length == 1
            ? trimmed.ToUpperInvariant()
            : trimmed[..2].ToUpperInvariant();
    }

    public static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(1, radius * 2);
        if (d > rect.Width) d = rect.Width;
        if (d > rect.Height) d = rect.Height;

        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    /// <summary>
    /// Windows 10/11 pencere başlık çubuğuna koyu tema uygular.
    /// </summary>
    public static void ApplyDarkTitleBar(Form form)
    {
        try
        {
            int useImmersiveDarkMode = 1;
            _ = DwmSetWindowAttribute(form.Handle, 20, ref useImmersiveDarkMode, sizeof(int));
        }
        catch
        {
            // Desteklemeyen sistemlerde sessizce atlanır.
        }
    }
}
