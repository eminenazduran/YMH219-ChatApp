using YMH219.ChatApp.Models;
using YMH219.ChatApp.Network;
using YMH219.ChatApp.Services;
using YMH219.ChatApp.UI.Controls;
using YMH219.ChatApp.UI.Theme;

namespace YMH219.ChatApp.UI.Forms;

/// <summary>
/// TCP sohbet sunucusunu yöneten, bağlı istemcileri ve olay günlüklerini canlı izleyen yönetim paneli.
/// </summary>
public sealed class ServerForm : Form
{
    private readonly ChatServer _server = new();
    private readonly List<ServerLogEntry> _logHistory = [];

    private StatusPill _statusPill = null!;
    private TextBox _txtPort = null!;
    private ModernButton _btnStart = null!;
    private ModernButton _btnStop = null!;
    private ModernButton _btnKick = null!;
    private ModernButton _btnExportLogs = null!;
    private ModernButton _btnClearLogs = null!;

    private Label _lblStatClients = null!;
    private Label _lblStatRooms = null!;
    private Label _lblStatMessages = null!;
    private Label _lblStatEndpoint = null!;

    private DataGridView _dgvClients = null!;
    private RichTextBox _rtbLogs = null!;

    public ChatServer ServerEngine => _server;

    public ServerForm()
    {
        Text = "YMH219 ChatApp — Sunucu Yönetim Paneli";
        ClientSize = new Size(980, 660);
        MinimumSize = new Size(860, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = AppTheme.Background;
        ForeColor = AppTheme.TextPrimary;
        Font = AppTheme.BodyFont;

        InitializeLayout();
        BindServerEvents();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        AppTheme.ApplyDarkTitleBar(this);
    }

    public void StartServerIfStopped()
    {
        if (!_server.IsRunning)
        {
            StartServer();
        }
    }

    private void InitializeLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 4,
            ColumnCount = 1,
            Padding = new Padding(16),
            BackColor = AppTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 52));

        // 1. Üst Kontrol Çubuğu
        var headerPanel = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            FillColor = AppTheme.Surface,
            BorderColor = AppTheme.Border,
            CornerRadius = 10,
            Margin = new Padding(0, 0, 0, 10)
        };

        var lblTitle = new Label
        {
            Text = "TCP Sunucu Paneli",
            Font = AppTheme.HeadingFont,
            ForeColor = AppTheme.TextPrimary,
            BackColor = AppTheme.Surface,
            AutoSize = true,
            Location = new Point(16, 17)
        };

        _statusPill = new StatusPill
        {
            Location = new Point(185, 14),
            Size = new Size(135, 28)
        };
        _statusPill.SetState("Durduruldu", AppTheme.Danger);

        var lblPort = new Label
        {
            Text = "Port:",
            Font = AppTheme.SubheadingFont,
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Surface,
            AutoSize = true,
            Location = new Point(350, 19)
        };

        _txtPort = new TextBox
        {
            Text = ChatProtocol.DefaultPort.ToString(),
            Location = new Point(394, 15),
            Size = new Size(76, 28),
            BackColor = AppTheme.InputBackground,
            ForeColor = AppTheme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = AppTheme.BodyFont,
            TextAlign = HorizontalAlignment.Center
        };

        _btnStart = new ModernButton
        {
            Text = "Sunucuyu Başlat",
            Location = new Point(484, 11),
            Size = new Size(140, 34),
            FillColor = AppTheme.Success,
            HoverColor = Color.FromArgb(52, 211, 153)
        };
        _btnStart.Click += (_, _) => StartServer();

        _btnStop = new ModernButton
        {
            Text = "Durdur",
            Location = new Point(632, 11),
            Size = new Size(96, 34),
            FillColor = AppTheme.Danger,
            HoverColor = Color.FromArgb(251, 113, 133),
            Enabled = false
        };
        _btnStop.Click += async (_, _) => await StopServerAsync();

        var lblLanInfo = new Label
        {
            Text = $"LAN IP: {ChatProtocol.GetLocalIPv4Address()}",
            Font = AppTheme.SmallBoldFont,
            ForeColor = AppTheme.AccentSecondary,
            BackColor = AppTheme.Surface,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(765, 20)
        };

        headerPanel.Controls.AddRange([lblTitle, _statusPill, lblPort, _txtPort, _btnStart, _btnStop, lblLanInfo]);

        // 2. İstatistik Kartları
        var statsGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 10),
            BackColor = AppTheme.Background
        };
        for (int i = 0; i < 4; i++)
            statsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        statsGrid.Controls.Add(CreateStatCard("BAĞLI İSTEMCİ", "0", AppTheme.Success, out _lblStatClients, new Padding(0, 0, 8, 0)), 0, 0);
        statsGrid.Controls.Add(CreateStatCard("AKTİF ODA", ChatProtocol.DefaultRooms.Length.ToString(), AppTheme.AccentPrimary, out _lblStatRooms, new Padding(4, 0, 4, 0)), 1, 0);
        statsGrid.Controls.Add(CreateStatCard("TOPLAM MESAJ", "0", AppTheme.AccentSecondary, out _lblStatMessages, new Padding(4, 0, 4, 0)), 2, 0);
        statsGrid.Controls.Add(CreateStatCard("DİNLENEN ADRES", $"127.0.0.1:{ChatProtocol.DefaultPort}", AppTheme.Warning, out _lblStatEndpoint, new Padding(8, 0, 0, 0)), 3, 0);

        // 3. Bağlı İstemciler Tablosu
        var clientsPanel = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            FillColor = AppTheme.Surface,
            BorderColor = AppTheme.Border,
            CornerRadius = 10,
            Padding = new Padding(12),
            Margin = new Padding(0, 0, 0, 10)
        };

        var clientsHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = AppTheme.Surface
        };

        var lblClientsTitle = new Label
        {
            Text = "Bağlı İstemciler",
            Font = AppTheme.SubheadingFont,
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            Location = new Point(2, 8)
        };

        _btnKick = new ModernButton
        {
            Text = "Seçili İstemciyi Ayır",
            Size = new Size(156, 28),
            Dock = DockStyle.Right,
            FillColor = AppTheme.SurfaceElevated,
            HoverColor = AppTheme.Danger,
            IsOutline = true,
            BorderColor = AppTheme.Border,
            Enabled = false
        };
        _btnKick.Click += async (_, _) => await KickSelectedClientAsync();

        clientsHeader.Controls.AddRange([lblClientsTitle, _btnKick]);

        _dgvClients = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = AppTheme.InputBackground,
            BorderStyle = BorderStyle.None,
            GridColor = AppTheme.Border,
            EnableHeadersVisualStyles = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeight = 34
        };
        _dgvClients.ColumnHeadersDefaultCellStyle.BackColor = AppTheme.SurfaceElevated;
        _dgvClients.ColumnHeadersDefaultCellStyle.ForeColor = AppTheme.TextSecondary;
        _dgvClients.ColumnHeadersDefaultCellStyle.Font = AppTheme.SmallBoldFont;
        _dgvClients.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppTheme.SurfaceElevated;

        _dgvClients.DefaultCellStyle.BackColor = AppTheme.InputBackground;
        _dgvClients.DefaultCellStyle.ForeColor = AppTheme.TextPrimary;
        _dgvClients.DefaultCellStyle.SelectionBackColor = Color.FromArgb(49, 46, 129);
        _dgvClients.DefaultCellStyle.SelectionForeColor = AppTheme.TextPrimary;
        _dgvClients.DefaultCellStyle.Font = AppTheme.BodyFont;
        _dgvClients.RowTemplate.Height = 30;

        _dgvClients.Columns.Add("ClientId", "ID");
        _dgvClients.Columns.Add("Username", "Kullanıcı Adı");
        _dgvClients.Columns.Add("IpAddress", "IP Adresi");
        _dgvClients.Columns.Add("Port", "Port");
        _dgvClients.Columns.Add("Room", "Aktif Oda");
        _dgvClients.Columns.Add("ConnectedAt", "Bağlantı Zamanı");
        _dgvClients.Columns.Add("Messages", "Mesaj Sayısı");
        _dgvClients.Columns["ClientId"]!.Visible = false;

        _dgvClients.SelectionChanged += (_, _) =>
        {
            _btnKick.Enabled = _server.IsRunning && _dgvClients.SelectedRows.Count > 0;
        };

        clientsPanel.Controls.Add(_dgvClients);
        clientsPanel.Controls.Add(clientsHeader);

        // 4. Sunucu Olay Günlüğü
        var logsPanel = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            FillColor = AppTheme.Surface,
            BorderColor = AppTheme.Border,
            CornerRadius = 10,
            Padding = new Padding(12)
        };

        var logsHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = AppTheme.Surface
        };

        var lblLogsTitle = new Label
        {
            Text = "Canlı Sunucu Olay Günlüğü",
            Font = AppTheme.SubheadingFont,
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            Location = new Point(2, 8)
        };

        var logButtonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 258,
            WrapContents = false,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = AppTheme.Surface,
            Padding = new Padding(0, 2, 0, 0)
        };

        _btnClearLogs = new ModernButton
        {
            Text = "Temizle",
            Size = new Size(84, 28),
            IsOutline = true,
            BorderColor = AppTheme.Border,
            Margin = new Padding(8, 0, 0, 0)
        };
        _btnClearLogs.Click += (_, _) =>
        {
            _logHistory.Clear();
            _rtbLogs.Clear();
        };

        _btnExportLogs = new ModernButton
        {
            Text = "Günlüğü Kaydet (.txt)",
            Size = new Size(156, 28),
            IsOutline = true,
            BorderColor = AppTheme.Border,
            Margin = new Padding(0)
        };
        _btnExportLogs.Click += async (_, _) => await ExportLogsAsync();

        logButtonsPanel.Controls.AddRange([_btnClearLogs, _btnExportLogs]);
        logsHeader.Controls.AddRange([lblLogsTitle, logButtonsPanel]);

        _rtbLogs = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.InputBackground,
            ForeColor = AppTheme.TextPrimary,
            BorderStyle = BorderStyle.None,
            ReadOnly = true,
            Font = AppTheme.MonoFont,
            WordWrap = true
        };

        logsPanel.Controls.Add(_rtbLogs);
        logsPanel.Controls.Add(logsHeader);

        root.Controls.Add(headerPanel, 0, 0);
        root.Controls.Add(statsGrid, 0, 1);
        root.Controls.Add(clientsPanel, 0, 2);
        root.Controls.Add(logsPanel, 0, 3);

        Controls.Add(root);
    }

    private static RoundedPanel CreateStatCard(string title, string value, Color accentColor, out Label valueLabel, Padding margin)
    {
        var card = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            FillColor = AppTheme.Surface,
            BorderColor = AppTheme.Border,
            CornerRadius = 10,
            Margin = margin
        };

        var indicator = new Panel
        {
            BackColor = accentColor,
            Location = new Point(14, 14),
            Size = new Size(4, 46)
        };

        var lblTitle = new Label
        {
            Text = title,
            Font = AppTheme.SmallBoldFont,
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Surface,
            AutoSize = true,
            Location = new Point(26, 13)
        };

        valueLabel = new Label
        {
            Text = value,
            Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
            ForeColor = AppTheme.TextPrimary,
            BackColor = AppTheme.Surface,
            AutoSize = true,
            Location = new Point(25, 34)
        };

        card.Controls.AddRange([indicator, lblTitle, valueLabel]);
        return card;
    }

    private void BindServerEvents()
    {
        _server.LogAdded += entry => SafeInvoke(() => AppendLog(entry));
        _server.ClientsChanged += clients => SafeInvoke(() => UpdateClientsGrid(clients));
        _server.RoomsChanged += rooms => SafeInvoke(() => _lblStatRooms.Text = rooms.Count.ToString());
        _server.MessageCountChanged += count => SafeInvoke(() => _lblStatMessages.Text = count.ToString());
        _server.ServerStateChanged += isRunning => SafeInvoke(() => UpdateServerStateUi(isRunning));
    }

    private void StartServer()
    {
        if (!int.TryParse(_txtPort.Text.Trim(), out int port) || port < 1024 || port > 65535)
        {
            MessageBox.Show(this, "Lütfen 1024 ile 65535 arasında geçerli bir port numarası girin.", "Geçersiz Port", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _server.Start(port);
            _lblStatEndpoint.Text = $"{ChatProtocol.GetLocalIPv4Address()}:{port}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Sunucu Başlatma Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task StopServerAsync()
    {
        _btnStop.Enabled = false;
        await _server.StopAsync();
    }

    private async Task KickSelectedClientAsync()
    {
        if (_dgvClients.SelectedRows.Count == 0)
            return;

        string? clientId = _dgvClients.SelectedRows[0].Cells["ClientId"].Value?.ToString();
        if (!string.IsNullOrWhiteSpace(clientId))
        {
            await _server.DisconnectClientAsync(clientId);
        }
    }

    private async Task ExportLogsAsync()
    {
        if (_logHistory.Count == 0)
        {
            MessageBox.Show(this, "Kaydedilecek sunucu günlüğü bulunmuyor.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Sunucu Olay Günlüğünü Kaydet",
            Filter = "Metin Dosyası (*.txt)|*.txt",
            FileName = $"SunucuGunlugu_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            await ChatHistoryExporter.ExportServerLogsAsync(dialog.FileName, _logHistory.ToList());
            MessageBox.Show(this, "Sunucu günlüğü başarıyla kaydedildi.", "Dışa Aktarım Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Günlük kaydedilirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void UpdateServerStateUi(bool isRunning)
    {
        _btnStart.Enabled = !isRunning;
        _btnStop.Enabled = isRunning;
        _txtPort.Enabled = !isRunning;
        _btnKick.Enabled = isRunning && _dgvClients.SelectedRows.Count > 0;

        if (isRunning)
            _statusPill.SetState("Çalışıyor", AppTheme.Success);
        else
            _statusPill.SetState("Durduruldu", AppTheme.Danger);
    }

    private void UpdateClientsGrid(IReadOnlyList<ClientInfo> clients)
    {
        _lblStatClients.Text = clients.Count.ToString();
        _dgvClients.Rows.Clear();

        foreach (var c in clients)
        {
            _dgvClients.Rows.Add(
                c.ClientId,
                c.Username,
                c.IpAddress,
                c.Port,
                $"#{c.CurrentRoom}",
                c.ConnectedAtDisplay,
                c.MessageCount);
        }

        _btnKick.Enabled = _server.IsRunning && _dgvClients.SelectedRows.Count > 0;
    }

    private void AppendLog(ServerLogEntry entry)
    {
        _logHistory.Add(entry);

        Color levelColor = entry.Level switch
        {
            LogLevel.Connect => AppTheme.Success,
            LogLevel.Disconnect => AppTheme.Warning,
            LogLevel.Message => AppTheme.AccentSecondary,
            LogLevel.Warning => AppTheme.Warning,
            LogLevel.Error => AppTheme.Danger,
            _ => AppTheme.TextSecondary
        };

        _rtbLogs.SelectionStart = _rtbLogs.TextLength;
        _rtbLogs.SelectionColor = AppTheme.TextMuted;
        _rtbLogs.AppendText($"[{entry.Timestamp:HH:mm:ss}] ");

        _rtbLogs.SelectionColor = levelColor;
        _rtbLogs.AppendText($"[{entry.Level.ToString().ToUpperInvariant()}] ");

        _rtbLogs.SelectionColor = AppTheme.TextPrimary;
        _rtbLogs.AppendText($"[{entry.Source}] {entry.Message}{Environment.NewLine}");
        _rtbLogs.ScrollToCaret();
    }

    private void SafeInvoke(Action action)
    {
        if (IsDisposed || !IsHandleCreated)
            return;

        if (InvokeRequired)
            BeginInvoke(action);
        else
            action();
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        if (_server.IsRunning)
        {
            await _server.StopAsync();
        }
        _server.Dispose();
        base.OnFormClosing(e);
    }
}
