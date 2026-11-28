using YMH219.ChatApp.Network;
using YMH219.ChatApp.UI.Controls;
using YMH219.ChatApp.UI.Theme;

namespace YMH219.ChatApp.UI.Forms;

/// <summary>
/// Sunucu, İstemci veya Hızlı Demo modlarını başlatan modern ana başlatıcı ekranı.
/// </summary>
public sealed class LauncherForm : Form
{
    private ServerForm? _serverForm;
    private readonly List<ClientForm> _clientForms = [];

    public LauncherForm()
    {
        Text = "YMH219 ChatApp — Başlatıcı";
        ClientSize = new Size(700, 450);
        MinimumSize = new Size(700, 450);
        MaximumSize = new Size(700, 450);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = AppTheme.Background;
        ForeColor = AppTheme.TextPrimary;
        Font = AppTheme.BodyFont;

        InitializeLayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        AppTheme.ApplyDarkTitleBar(this);
    }

    private void InitializeLayout()
    {
        // Üst başlık alanı
        var lblBadge = new Label
        {
            Text = "YMH 219  •  NESNE TABANLI PROGRAMLAMA",
            Font = AppTheme.SmallBoldFont,
            ForeColor = AppTheme.AccentSecondary,
            AutoSize = true,
            Location = new Point(32, 24)
        };

        var lblTitle = new Label
        {
            Text = "İstemci-Sunucu Chat Uygulaması",
            Font = new Font("Segoe UI", 19f, FontStyle.Bold),
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            Location = new Point(30, 46)
        };

        var lblSubtitle = new Label
        {
            Text = $"Yerel Ağ (LAN) IP: {ChatProtocol.GetLocalIPv4Address()}   •   Varsayılan Port: {ChatProtocol.DefaultPort}",
            Font = AppTheme.BodyFont,
            ForeColor = AppTheme.TextSecondary,
            AutoSize = true,
            Location = new Point(32, 86)
        };

        // Sunucu Kartı
        var serverCard = CreateModeCard(
            new Point(32, 130),
            "TCP Sunucu Paneli",
            "Aynı bilgisayar veya yerel ağdaki istemcileri dinleyin, bağlı kullanıcıları ve zaman damgalı olay kayıtlarını canlı izleyin.",
            "Sunucu Başlatıcıyı Aç",
            AppTheme.Success,
            Color.FromArgb(52, 211, 153),
            () => OpenServerWindow());

        // İstemci Kartı
        var clientCard = CreateModeCard(
            new Point(362, 130),
            "Sohbet İstemcisi",
            "Kullanıcı adınızla sunucuya bağlanın, sohbet odalarına katılın, özel mesaj (DM) gönderin ve sohbet geçmişini kaydedin.",
            "Yeni İstemci Aç",
            AppTheme.AccentPrimary,
            AppTheme.AccentPrimaryHover,
            () => OpenClientWindow());

        // Hızlı Demo çubuğu
        var demoPanel = new RoundedPanel
        {
            Location = new Point(32, 342),
            Size = new Size(636, 62),
            FillColor = AppTheme.Surface,
            BorderColor = AppTheme.Border,
            CornerRadius = 10
        };

        var lblDemoTitle = new Label
        {
            Text = "Hızlı Test / Demo Modu",
            Font = AppTheme.SubheadingFont,
            ForeColor = AppTheme.TextPrimary,
            BackColor = AppTheme.Surface,
            AutoSize = true,
            Location = new Point(16, 11)
        };

        var lblDemoDesc = new Label
        {
            Text = "Tek tıkla 1 Sunucu + 2 İstemci penceresi açarak çoklu sohbeti anında test edin.",
            Font = AppTheme.SmallFont,
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Surface,
            AutoSize = true,
            Location = new Point(16, 33)
        };

        var btnQuickDemo = new ModernButton
        {
            Text = "Demo Başlat",
            Size = new Size(124, 34),
            Location = new Point(496, 14),
            FillColor = AppTheme.AccentSecondary,
            HoverColor = Color.FromArgb(56, 189, 248)
        };
        btnQuickDemo.Click += (_, _) => LaunchQuickDemo();

        demoPanel.Controls.AddRange([lblDemoTitle, lblDemoDesc, btnQuickDemo]);

        // Alt bilgi (Kapsam ve güvenlik notu)
        var lblFooter = new Label
        {
            Text = "Güvenlik Sınırı: Yalnızca yerel bilgisayar / yerel ağ (LAN) üzerinde eğitim amaçlı TCP/IP iletişimi sağlar.",
            Font = AppTheme.SmallFont,
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(34, 418)
        };

        Controls.AddRange([lblBadge, lblTitle, lblSubtitle, serverCard, clientCard, demoPanel, lblFooter]);
    }

    private static RoundedPanel CreateModeCard(
        Point location,
        string title,
        string description,
        string buttonText,
        Color accentColor,
        Color hoverColor,
        Action onClick)
    {
        var card = new RoundedPanel
        {
            Location = location,
            Size = new Size(306, 194),
            FillColor = AppTheme.Surface,
            BorderColor = AppTheme.Border,
            CornerRadius = 12
        };

        var accentBar = new Panel
        {
            BackColor = accentColor,
            Location = new Point(18, 18),
            Size = new Size(36, 4)
        };

        var lblCardTitle = new Label
        {
            Text = title,
            Font = AppTheme.HeadingFont,
            ForeColor = AppTheme.TextPrimary,
            BackColor = AppTheme.Surface,
            AutoSize = true,
            Location = new Point(18, 32)
        };

        var lblCardDesc = new Label
        {
            Text = description,
            Font = AppTheme.BodyFont,
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Surface,
            Location = new Point(18, 62),
            Size = new Size(270, 68)
        };

        var btn = new ModernButton
        {
            Text = buttonText,
            Size = new Size(270, 38),
            Location = new Point(18, 138),
            FillColor = accentColor,
            HoverColor = hoverColor
        };
        btn.Click += (_, _) => onClick();

        card.Controls.AddRange([accentBar, lblCardTitle, lblCardDesc, btn]);
        return card;
    }

    private ServerForm OpenServerWindow()
    {
        if (_serverForm is null || _serverForm.IsDisposed)
        {
            _serverForm = new ServerForm();
            _serverForm.FormClosed += (_, _) => _serverForm = null;
            _serverForm.Show();
        }
        else
        {
            _serverForm.BringToFront();
            _serverForm.Focus();
        }

        return _serverForm;
    }

    private ClientForm OpenClientWindow(string? presetUsername = null)
    {
        var client = new ClientForm(presetUsername);
        _clientForms.Add(client);
        client.FormClosed += (_, _) => _clientForms.Remove(client);
        client.Show();
        return client;
    }

    private void LaunchQuickDemo()
    {
        var server = OpenServerWindow();
        server.StartServerIfStopped();

        var client1 = OpenClientWindow("Emine");
        var client2 = OpenClientWindow("Ahmet");

        client1.Location = new Point(60, 80);
        client2.Location = new Point(180, 140);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        foreach (var client in _clientForms.ToList())
        {
            if (!client.IsDisposed)
                client.Close();
        }

        if (_serverForm is not null && !_serverForm.IsDisposed)
        {
            _serverForm.Close();
        }

        base.OnFormClosing(e);
    }
}
