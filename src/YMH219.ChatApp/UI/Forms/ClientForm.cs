using YMH219.ChatApp.Models;
using YMH219.ChatApp.Network;
using YMH219.ChatApp.Services;
using YMH219.ChatApp.UI.Controls;
using YMH219.ChatApp.UI.Theme;

namespace YMH219.ChatApp.UI.Forms;

/// <summary>
/// Çoklu oda, özel mesaj (DM), zaman damgalı sohbet baloncukları ve .txt geçmiş dışa aktarımı sunan modern sohbet istemcisi.
/// </summary>
public sealed class ClientForm : Form
{
    private const string PublicTargetLabel = "Herkese (Oda)";

    private readonly ChatClient _client = new();
    private readonly List<ChatMessage> _messageHistory = [];
    private string? _privateTargetUser;
    private bool _suppressRoomSelectionEvent;

    private TextBox _txtHost = null!;
    private TextBox _txtPort = null!;
    private TextBox _txtUsername = null!;
    private ModernButton _btnConnect = null!;
    private ModernButton _btnDisconnect = null!;
    private ModernButton _btnExport = null!;
    private StatusPill _statusPill = null!;

    private Panel _bannerPanel = null!;
    private Label _lblBanner = null!;

    private ListBox _lstRooms = null!;
    private TextBox _txtNewRoom = null!;
    private ModernButton _btnAddRoom = null!;
    private ListBox _lstUsers = null!;
    private Label _lblUsersHeader = null!;

    private Label _lblActiveRoom = null!;
    private Label _lblTargetBadge = null!;
    private ChatBubbleFeed _chatFeed = null!;

    private ComboBox _cmbRecipient = null!;
    private TextBox _txtMessage = null!;
    private ModernButton _btnSend = null!;

    public ChatClient ClientEngine => _client;

    public ClientForm(string? presetUsername = null)
    {
        Text = "YMH219 ChatApp — Sohbet İstemcisi";
        ClientSize = new Size(1060, 680);
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = AppTheme.Background;
        ForeColor = AppTheme.TextPrimary;
        Font = AppTheme.BodyFont;

        InitializeLayout();
        BindClientEvents();

        if (!string.IsNullOrWhiteSpace(presetUsername))
        {
            _txtUsername.Text = presetUsername;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        AppTheme.ApplyDarkTitleBar(this);
    }

    private void InitializeLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(14),
            BackColor = AppTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // 1. Üst Bağlantı Çubuğu
        var topBar = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            FillColor = AppTheme.Surface,
            BorderColor = AppTheme.Border,
            CornerRadius = 10,
            Margin = new Padding(0, 0, 0, 10)
        };

        var flowTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = AppTheme.Surface,
            Padding = new Padding(12, 10, 12, 0)
        };

        flowTop.Controls.Add(CreateInlineLabel("Sunucu IP:"));
        _txtHost = CreateInlineTextBox("127.0.0.1", 118);
        flowTop.Controls.Add(_txtHost);

        flowTop.Controls.Add(CreateInlineLabel("Port:"));
        _txtPort = CreateInlineTextBox(ChatProtocol.DefaultPort.ToString(), 62);
        _txtPort.TextAlign = HorizontalAlignment.Center;
        flowTop.Controls.Add(_txtPort);

        flowTop.Controls.Add(CreateInlineLabel("Kullanıcı Adı:"));
        _txtUsername = CreateInlineTextBox(string.Empty, 136);
        _txtUsername.PlaceholderText = "Örn: Emine";
        flowTop.Controls.Add(_txtUsername);

        _btnConnect = new ModernButton
        {
            Text = "Bağlan",
            Size = new Size(92, 32),
            FillColor = AppTheme.AccentPrimary,
            HoverColor = AppTheme.AccentPrimaryHover,
            Margin = new Padding(8, 0, 6, 0)
        };
        _btnConnect.Click += async (_, _) => await ConnectToServerAsync();
        flowTop.Controls.Add(_btnConnect);

        _btnDisconnect = new ModernButton
        {
            Text = "Bağlantıyı Kes",
            Size = new Size(118, 32),
            FillColor = AppTheme.Danger,
            HoverColor = Color.FromArgb(251, 113, 133),
            Enabled = false,
            Margin = new Padding(0, 0, 6, 0)
        };
        _btnDisconnect.Click += async (_, _) => await _client.DisconnectAsync();
        flowTop.Controls.Add(_btnDisconnect);

        _btnExport = new ModernButton
        {
            Text = "Kaydet (.txt)",
            Size = new Size(104, 32),
            IsOutline = true,
            BorderColor = AppTheme.Border,
            Margin = new Padding(0, 0, 8, 0)
        };
        _btnExport.Click += async (_, _) => await ExportHistoryAsync();
        flowTop.Controls.Add(_btnExport);

        _statusPill = new StatusPill
        {
            Size = new Size(132, 28),
            Margin = new Padding(4, 2, 0, 0)
        };
        _statusPill.SetState("Bağlı Değil", AppTheme.Danger);
        flowTop.Controls.Add(_statusPill);

        topBar.Controls.Add(flowTop);

        // 2. Hata / Bilgilendirme Banner Çubuğu (Çökmeden kullanıcı bildirimi)
        _bannerPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Height = 36,
            BackColor = Color.FromArgb(65, 244, 63, 94),
            Visible = false,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(12, 6, 12, 6)
        };

        _lblBanner = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(254, 205, 211),
            Font = AppTheme.SmallBoldFont,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var btnCloseBanner = new Button
        {
            Text = "✕",
            Dock = DockStyle.Right,
            Width = 28,
            FlatStyle = FlatStyle.Flat,
            ForeColor = AppTheme.TextPrimary,
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };
        btnCloseBanner.FlatAppearance.BorderSize = 0;
        btnCloseBanner.Click += (_, _) => _bannerPanel.Visible = false;

        _bannerPanel.Controls.Add(_lblBanner);
        _bannerPanel.Controls.Add(btnCloseBanner);

        // 3. Ana İçerik: Sol Kenar Çubuğu (Odalar + Kullanıcılar) + Sağ Sohbet Alanı
        var bodySplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = AppTheme.Background
        };
        bodySplit.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 236));
        bodySplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // Sol Kenar Çubuğu
        var sidebar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Margin = new Padding(0, 0, 12, 0),
            BackColor = AppTheme.Background
        };
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 52));

        // Odalar Kartı
        var roomsCard = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            FillColor = AppTheme.Surface,
            BorderColor = AppTheme.Border,
            CornerRadius = 10,
            Padding = new Padding(12),
            Margin = new Padding(0, 0, 0, 10)
        };

        var lblRoomsHeader = new Label
        {
            Text = "SOHBET ODALARI",
            Dock = DockStyle.Top,
            Height = 24,
            Font = AppTheme.SmallBoldFont,
            ForeColor = AppTheme.TextSecondary
        };

        _lstRooms = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.TextPrimary,
            BorderStyle = BorderStyle.None,
            Font = AppTheme.BodyFont,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 32
        };
        _lstRooms.DrawItem += DrawRoomListItem;
        _lstRooms.SelectedIndexChanged += async (_, _) => await OnRoomSelectedAsync();

        var newRoomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 34,
            BackColor = AppTheme.Surface,
            Padding = new Padding(0, 4, 0, 0)
        };

        _txtNewRoom = new TextBox
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.InputBackground,
            ForeColor = AppTheme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            PlaceholderText = "Yeni oda adı...",
            Enabled = false
        };
        _txtNewRoom.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await JoinOrCreateRoomAsync();
            }
        };

        _btnAddRoom = new ModernButton
        {
            Text = "+",
            Dock = DockStyle.Right,
            Width = 34,
            FillColor = AppTheme.AccentPrimary,
            HoverColor = AppTheme.AccentPrimaryHover,
            Enabled = false
        };
        _btnAddRoom.Click += async (_, _) => await JoinOrCreateRoomAsync();

        newRoomPanel.Controls.Add(_txtNewRoom);
        newRoomPanel.Controls.Add(_btnAddRoom);

        roomsCard.Controls.Add(_lstRooms);
        roomsCard.Controls.Add(newRoomPanel);
        roomsCard.Controls.Add(lblRoomsHeader);

        // Kullanıcılar Kartı
        var usersCard = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            FillColor = AppTheme.Surface,
            BorderColor = AppTheme.Border,
            CornerRadius = 10,
            Padding = new Padding(12)
        };

        _lblUsersHeader = new Label
        {
            Text = "ODADAKİ KULLANICILAR (0)",
            Dock = DockStyle.Top,
            Height = 24,
            Font = AppTheme.SmallBoldFont,
            ForeColor = AppTheme.TextSecondary
        };

        var lblUsersHint = new Label
        {
            Text = "Özel mesaj için kullanıcıya tıklayın",
            Dock = DockStyle.Bottom,
            Height = 20,
            Font = AppTheme.SmallFont,
            ForeColor = AppTheme.TextMuted
        };

        _lstUsers = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.TextPrimary,
            BorderStyle = BorderStyle.None,
            Font = AppTheme.BodyFont,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 32
        };
        _lstUsers.DrawItem += DrawUserListItem;
        _lstUsers.Click += (_, _) => OnUserListClicked();

        usersCard.Controls.Add(_lstUsers);
        usersCard.Controls.Add(lblUsersHint);
        usersCard.Controls.Add(_lblUsersHeader);

        sidebar.Controls.Add(roomsCard, 0, 0);
        sidebar.Controls.Add(usersCard, 0, 1);

        // Sağ Sohbet Paneli
        var chatContainer = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            FillColor = AppTheme.Surface,
            BorderColor = AppTheme.Border,
            CornerRadius = 10,
            Padding = new Padding(1)
        };

        var chatLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            BackColor = AppTheme.Surface
        };
        chatLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        chatLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        chatLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));

        // Sohbet Başlığı
        var chatHeader = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Surface,
            Padding = new Padding(16, 0, 16, 0)
        };

        _lblActiveRoom = new Label
        {
            Text = "#Genel",
            Font = AppTheme.HeadingFont,
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            Location = new Point(16, 13)
        };

        _lblTargetBadge = new Label
        {
            Text = "Herkese Açık Oda Mesajı",
            Font = AppTheme.SmallBoldFont,
            ForeColor = AppTheme.TextSecondary,
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 14, 16, 0),
            Cursor = Cursors.Hand
        };
        _lblTargetBadge.Click += (_, _) => SetPrivateTarget(null);

        chatHeader.Controls.AddRange([_lblActiveRoom, _lblTargetBadge]);

        // Sohbet Mesaj Akışı
        _chatFeed = new ChatBubbleFeed
        {
            Dock = DockStyle.Fill
        };

        // Mesaj Yazma Çubuğu
        var composerPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Surface,
            Padding = new Padding(12, 12, 12, 12)
        };

        _cmbRecipient = new ComboBox
        {
            Dock = DockStyle.Left,
            Width = 152,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 24,
            BackColor = AppTheme.InputBackground,
            ForeColor = AppTheme.TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = AppTheme.SmallBoldFont,
            Enabled = false
        };
        _cmbRecipient.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using var bg = new SolidBrush(selected ? AppTheme.AccentPrimary : AppTheme.InputBackground);
            e.Graphics.FillRectangle(bg, e.Bounds);
            string text = _cmbRecipient.Items[e.Index]?.ToString() ?? string.Empty;
            TextRenderer.DrawText(e.Graphics, text, AppTheme.SmallBoldFont, e.Bounds, AppTheme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        };
        _cmbRecipient.Items.Add(PublicTargetLabel);
        _cmbRecipient.SelectedIndex = 0;
        _cmbRecipient.SelectedIndexChanged += (_, _) =>
        {
            string selected = _cmbRecipient.SelectedItem?.ToString() ?? PublicTargetLabel;
            SetPrivateTarget(selected == PublicTargetLabel ? null : selected, syncCombo: false);
        };

        var spacerLeft = new Panel { Dock = DockStyle.Left, Width = 8, BackColor = AppTheme.Surface };
        var spacerRight = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = AppTheme.Surface };

        _txtMessage = new TextBox
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.InputBackground,
            ForeColor = AppTheme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10.5f),
            PlaceholderText = "Mesajınızı yazın... (Özel mesaj için: @kullanici mesaj)",
            Enabled = false
        };
        _txtMessage.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                await SendCurrentMessageAsync();
            }
        };

        _btnSend = new ModernButton
        {
            Text = "Gönder",
            Dock = DockStyle.Right,
            Width = 104,
            FillColor = AppTheme.AccentPrimary,
            HoverColor = AppTheme.AccentPrimaryHover,
            Enabled = false
        };
        _btnSend.Click += async (_, _) => await SendCurrentMessageAsync();

        composerPanel.Controls.Add(_txtMessage);
        composerPanel.Controls.Add(spacerLeft);
        composerPanel.Controls.Add(_cmbRecipient);
        composerPanel.Controls.Add(spacerRight);
        composerPanel.Controls.Add(_btnSend);

        chatLayout.Controls.Add(chatHeader, 0, 0);
        chatLayout.Controls.Add(_chatFeed, 0, 1);
        chatLayout.Controls.Add(composerPanel, 0, 2);
        chatContainer.Controls.Add(chatLayout);

        bodySplit.Controls.Add(sidebar, 0, 0);
        bodySplit.Controls.Add(chatContainer, 1, 0);

        root.Controls.Add(topBar, 0, 0);
        root.Controls.Add(_bannerPanel, 0, 1);
        root.Controls.Add(bodySplit, 0, 2);

        Controls.Add(root);
    }

    private static Label CreateInlineLabel(string text) => new()
    {
        Text = text,
        Font = AppTheme.SmallBoldFont,
        ForeColor = AppTheme.TextSecondary,
        BackColor = AppTheme.Surface,
        AutoSize = true,
        Margin = new Padding(4, 8, 4, 0)
    };

    private static TextBox CreateInlineTextBox(string initialText, int width) => new()
    {
        Text = initialText,
        Width = width,
        BackColor = AppTheme.InputBackground,
        ForeColor = AppTheme.TextPrimary,
        BorderStyle = BorderStyle.FixedSingle,
        Font = AppTheme.BodyFont,
        Margin = new Padding(0, 4, 8, 0)
    };

    private void BindClientEvents()
    {
        _client.MessageReceived += msg => SafeInvoke(() =>
        {
            _messageHistory.Add(msg);
            _chatFeed.AddMessage(msg);
        });

        _client.UsersUpdated += users => SafeInvoke(() => UpdateUsersList(users));
        _client.RoomsUpdated += rooms => SafeInvoke(() => UpdateRoomsList(rooms));
        _client.RoomChanged += room => SafeInvoke(() =>
        {
            _lblActiveRoom.Text = $"#{room}";
            HighlightActiveRoomInList(room);
        });

        _client.ConnectionStateChanged += (connected, info) => SafeInvoke(() =>
        {
            UpdateConnectionUi(connected);
            if (!connected && !string.IsNullOrWhiteSpace(info))
            {
                var notice = ChatMessage.CreateSystemNotice(_client.CurrentRoom, $"Bağlantı kesildi: {info}");
                _messageHistory.Add(notice);
                _chatFeed.AddMessage(notice);
            }
        });

        _client.ErrorOccurred += err => SafeInvoke(() => ShowBanner(err, isError: true));
    }

    public async Task ConnectToServerAsync()
    {
        HideBanner();

        if (!int.TryParse(_txtPort.Text.Trim(), out int port) || port < 1024 || port > 65535)
        {
            ShowBanner("Port numarası 1024 ile 65535 arasında geçerli bir sayı olmalıdır.", isError: true);
            return;
        }

        string host = _txtHost.Text.Trim();
        string username = _txtUsername.Text.Trim();

        _btnConnect.Enabled = false;
        _statusPill.SetState("Bağlanıyor...", AppTheme.Warning);

        try
        {
            await _client.ConnectAsync(host, port, username);
            Text = $"YMH219 ChatApp — {username} ({host}:{port})";
        }
        catch (Exception ex)
        {
            _btnConnect.Enabled = true;
            _statusPill.SetState("Bağlı Değil", AppTheme.Danger);
            ShowBanner(ex.Message, isError: true);
        }
    }

    private async Task SendCurrentMessageAsync()
    {
        if (!_client.IsConnected)
            return;

        string raw = _txtMessage.Text.Trim();
        if (string.IsNullOrEmpty(raw))
            return;

        HideBanner();

        try
        {
            // @kullanici mesaj veya /w kullanici mesaj kısayolu desteği
            if ((raw.StartsWith('@') || raw.StartsWith("/w ", StringComparison.OrdinalIgnoreCase)) && raw.Contains(' '))
            {
                string trimmed = raw.StartsWith('@') ? raw[1..] : raw[3..].TrimStart();
                int spaceIdx = trimmed.IndexOf(' ');
                if (spaceIdx > 0)
                {
                    string target = trimmed[..spaceIdx].Trim();
                    string dmBody = trimmed[(spaceIdx + 1)..].Trim();
                    await _client.SendPrivateMessageAsync(target, dmBody);
                    _txtMessage.Clear();
                    return;
                }
            }

            if (!string.IsNullOrWhiteSpace(_privateTargetUser))
            {
                await _client.SendPrivateMessageAsync(_privateTargetUser, raw);
            }
            else
            {
                await _client.SendRoomMessageAsync(raw);
            }

            _txtMessage.Clear();
        }
        catch (Exception ex)
        {
            ShowBanner(ex.Message, isError: true);
        }
    }

    private async Task OnRoomSelectedAsync()
    {
        if (_suppressRoomSelectionEvent || !_client.IsConnected || _lstRooms.SelectedItem is null)
            return;

        string selectedRoom = _lstRooms.SelectedItem.ToString()!.TrimStart('#');
        if (selectedRoom.Equals(_client.CurrentRoom, StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            SetPrivateTarget(null);
            await _client.JoinRoomAsync(selectedRoom);
        }
        catch (Exception ex)
        {
            ShowBanner(ex.Message, isError: true);
        }
    }

    private async Task JoinOrCreateRoomAsync()
    {
        if (!_client.IsConnected)
            return;

        string roomName = _txtNewRoom.Text.Trim();
        var (isValid, normalized, err) = ChatProtocol.ValidateRoomName(roomName);
        if (!isValid)
        {
            ShowBanner(err, isError: true);
            return;
        }

        try
        {
            _txtNewRoom.Clear();
            SetPrivateTarget(null);
            await _client.JoinRoomAsync(normalized);
        }
        catch (Exception ex)
        {
            ShowBanner(ex.Message, isError: true);
        }
    }

    private async Task ExportHistoryAsync()
    {
        if (_messageHistory.Count == 0)
        {
            ShowBanner("Dışa aktarılacak sohbet geçmişi henüz bulunmuyor.", isError: false);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Sohbet Geçmişini Kaydet",
            Filter = "Metin Dosyası (*.txt)|*.txt",
            FileName = $"SohbetGecmisi_{_client.CurrentRoom}_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            string user = string.IsNullOrWhiteSpace(_client.Username) ? "İstemci" : _client.Username;
            await ChatHistoryExporter.ExportChatHistoryAsync(dialog.FileName, user, _client.CurrentRoom, _messageHistory.ToList());
            ShowBanner($"Sohbet geçmişi başarıyla kaydedildi: {Path.GetFileName(dialog.FileName)}", isError: false);
        }
        catch (Exception ex)
        {
            ShowBanner($"Dosya kaydedilirken hata oluştu: {ex.Message}", isError: true);
        }
    }

    private void OnUserListClicked()
    {
        if (!_client.IsConnected || _lstUsers.SelectedItem is null)
            return;

        string clickedUser = _lstUsers.SelectedItem.ToString()!;
        if (clickedUser.Equals(_client.Username, StringComparison.OrdinalIgnoreCase))
        {
            SetPrivateTarget(null);
            return;
        }

        // Aynı kullanıcıya tekrar tıklanırsa özel mesaj modundan çık
        if (clickedUser.Equals(_privateTargetUser, StringComparison.OrdinalIgnoreCase))
            SetPrivateTarget(null);
        else
            SetPrivateTarget(clickedUser);
    }

    private void SetPrivateTarget(string? username, bool syncCombo = true)
    {
        _privateTargetUser = string.IsNullOrWhiteSpace(username) ? null : username;

        if (_privateTargetUser is null)
        {
            _lblTargetBadge.Text = "Herkese Açık Oda Mesajı";
            _lblTargetBadge.ForeColor = AppTheme.TextSecondary;
            _txtMessage.PlaceholderText = "Mesajınızı yazın... (Özel mesaj için: @kullanici mesaj)";
        }
        else
        {
            _lblTargetBadge.Text = $"🔒 Özel Mesaj: {_privateTargetUser}  (iptal için tıkla)";
            _lblTargetBadge.ForeColor = AppTheme.PrivateAccent;
            _txtMessage.PlaceholderText = $"{_privateTargetUser} kullanıcısına özel mesaj yazın...";
        }

        if (syncCombo)
        {
            string comboTarget = _privateTargetUser ?? PublicTargetLabel;
            int idx = _cmbRecipient.Items.IndexOf(comboTarget);
            _cmbRecipient.SelectedIndex = idx >= 0 ? idx : 0;
        }
    }

    private void UpdateConnectionUi(bool connected)
    {
        _txtHost.Enabled = !connected;
        _txtPort.Enabled = !connected;
        _txtUsername.Enabled = !connected;
        _btnConnect.Enabled = !connected;
        _btnDisconnect.Enabled = connected;

        _txtMessage.Enabled = connected;
        _btnSend.Enabled = connected;
        _cmbRecipient.Enabled = connected;
        _txtNewRoom.Enabled = connected;
        _btnAddRoom.Enabled = connected;

        if (connected)
        {
            _statusPill.SetState("Bağlı", AppTheme.Success);
            _txtMessage.Focus();
        }
        else
        {
            _statusPill.SetState("Bağlı Değil", AppTheme.Danger);
            SetPrivateTarget(null);
            _lstRooms.Items.Clear();
            _lstUsers.Items.Clear();
            _lblUsersHeader.Text = "ODADAKİ KULLANICILAR (0)";
            Text = "YMH219 ChatApp — Sohbet İstemcisi";
        }
    }

    private void UpdateRoomsList(IReadOnlyList<string> rooms)
    {
        _suppressRoomSelectionEvent = true;
        try
        {
            _lstRooms.Items.Clear();
            foreach (string room in rooms)
            {
                _lstRooms.Items.Add($"#{room}");
            }

            HighlightActiveRoomInList(_client.CurrentRoom);
        }
        finally
        {
            _suppressRoomSelectionEvent = false;
        }
    }

    private void HighlightActiveRoomInList(string room)
    {
        _suppressRoomSelectionEvent = true;
        try
        {
            string target = $"#{room}";
            for (int i = 0; i < _lstRooms.Items.Count; i++)
            {
                if (_lstRooms.Items[i].ToString()!.Equals(target, StringComparison.OrdinalIgnoreCase))
                {
                    _lstRooms.SelectedIndex = i;
                    break;
                }
            }
        }
        finally
        {
            _suppressRoomSelectionEvent = false;
        }
    }

    private void UpdateUsersList(IReadOnlyList<string> users)
    {
        _lblUsersHeader.Text = $"ODADAKİ KULLANICILAR ({users.Count})";
        _lstUsers.Items.Clear();

        string previousTarget = _privateTargetUser ?? PublicTargetLabel;
        _cmbRecipient.Items.Clear();
        _cmbRecipient.Items.Add(PublicTargetLabel);

        foreach (string user in users)
        {
            _lstUsers.Items.Add(user);
            if (!user.Equals(_client.Username, StringComparison.OrdinalIgnoreCase))
            {
                _cmbRecipient.Items.Add(user);
            }
        }

        int idx = _cmbRecipient.Items.IndexOf(previousTarget);
        if (idx >= 0)
        {
            _cmbRecipient.SelectedIndex = idx;
        }
        else
        {
            SetPrivateTarget(null);
        }
    }

    private void DrawRoomListItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
            return;

        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        Color bg = selected ? Color.FromArgb(49, 46, 129) : AppTheme.Surface;
        Color fg = selected ? AppTheme.TextPrimary : AppTheme.TextSecondary;

        using var bgBrush = new SolidBrush(bg);
        e.Graphics.FillRectangle(bgBrush, e.Bounds);

        if (selected)
        {
            using var barBrush = new SolidBrush(AppTheme.AccentPrimary);
            e.Graphics.FillRectangle(barBrush, e.Bounds.X, e.Bounds.Y + 4, 3, e.Bounds.Height - 8);
        }

        string text = _lstRooms.Items[e.Index].ToString() ?? string.Empty;
        var textRect = new Rectangle(e.Bounds.X + 12, e.Bounds.Y, e.Bounds.Width - 16, e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, text, selected ? AppTheme.SubheadingFont : AppTheme.BodyFont, textRect, fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    private void DrawUserListItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
            return;

        string user = _lstUsers.Items[e.Index].ToString() ?? string.Empty;
        bool isSelf = user.Equals(_client.Username, StringComparison.OrdinalIgnoreCase);
        bool isDmTarget = user.Equals(_privateTargetUser, StringComparison.OrdinalIgnoreCase);

        Color bg = isDmTarget ? AppTheme.PrivateBubble : AppTheme.Surface;
        using var bgBrush = new SolidBrush(bg);
        e.Graphics.FillRectangle(bgBrush, e.Bounds);

        using var dotBrush = new SolidBrush(isDmTarget ? AppTheme.PrivateAccent : AppTheme.Success);
        e.Graphics.FillEllipse(dotBrush, e.Bounds.X + 10, e.Bounds.Y + 12, 8, 8);

        string display = isSelf ? $"{user} (Sen)" : (isDmTarget ? $"{user}  • DM" : user);
        var textRect = new Rectangle(e.Bounds.X + 26, e.Bounds.Y, e.Bounds.Width - 32, e.Bounds.Height);
        TextRenderer.DrawText(
            e.Graphics,
            display,
            isSelf || isDmTarget ? AppTheme.SubheadingFont : AppTheme.BodyFont,
            textRect,
            isDmTarget ? AppTheme.PrivateAccent : AppTheme.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private void ShowBanner(string message, bool isError)
    {
        _bannerPanel.BackColor = isError ? Color.FromArgb(65, 244, 63, 94) : Color.FromArgb(45, 16, 185, 129);
        _lblBanner.ForeColor = isError ? Color.FromArgb(254, 205, 211) : Color.FromArgb(167, 243, 208);
        _lblBanner.Text = message;
        _bannerPanel.Visible = true;
    }

    private void HideBanner()
    {
        _bannerPanel.Visible = false;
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
        if (_client.IsConnected)
        {
            await _client.DisconnectAsync("İstemci penceresi kapatıldı.");
        }
        _client.Dispose();
        base.OnFormClosing(e);
    }
}
