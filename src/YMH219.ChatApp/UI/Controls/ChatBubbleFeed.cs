using System.Drawing.Drawing2D;
using YMH219.ChatApp.Models;
using YMH219.ChatApp.UI.Theme;

namespace YMH219.ChatApp.UI.Controls;

/// <summary>
/// Mesajları modern sohbet baloncukları, avatarlar, zaman damgaları ve özel mesaj vurgularıyla gösteren kaydırılabilir akış bileşeni.
/// </summary>
public sealed class ChatBubbleFeed : Panel
{
    private readonly List<ChatBubbleRow> _rows = [];
    private int _nextY = 12;

    public ChatBubbleFeed()
    {
        AutoScroll = true;
        BackColor = AppTheme.Background;
        DoubleBuffered = true;
        Padding = new Padding(0);
    }

    public void AddMessage(ChatMessage message)
    {
        SuspendLayout();
        try
        {
            int contentWidth = Math.Max(260, ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8);
            var row = new ChatBubbleRow(message, contentWidth)
            {
                Location = new Point(0, _nextY - VerticalScroll.Value)
            };

            _rows.Add(row);
            Controls.Add(row);
            _nextY += row.Height + 6;
        }
        finally
        {
            ResumeLayout(true);
            ScrollToBottom();
        }
    }

    public void ClearMessages()
    {
        SuspendLayout();
        try
        {
            foreach (var row in _rows)
            {
                row.Dispose();
            }

            _rows.Clear();
            Controls.Clear();
            _nextY = 12;
            AutoScrollPosition = new Point(0, 0);
        }
        finally
        {
            ResumeLayout(true);
        }
    }

    public void ScrollToBottom()
    {
        if (Controls.Count > 0)
        {
            ScrollControlIntoView(Controls[^1]);
        }
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        ReflowRows();
    }

    private void ReflowRows()
    {
        if (_rows.Count == 0)
            return;

        SuspendLayout();
        try
        {
            int scrollOffset = AutoScrollPosition.Y;
            int contentWidth = Math.Max(260, ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8);
            int y = 12;

            foreach (var row in _rows)
            {
                row.RecalculateLayout(contentWidth);
                row.Location = new Point(0, y + scrollOffset);
                y += row.Height + 6;
            }

            _nextY = y;
        }
        finally
        {
            ResumeLayout(true);
        }
    }

    private sealed class ChatBubbleRow : Control
    {
        private readonly ChatMessage _message;
        private Rectangle _bubbleRect;
        private Rectangle _avatarRect;
        private string _headerText = string.Empty;

        public ChatBubbleRow(ChatMessage message, int availableWidth)
        {
            _message = message;
            DoubleBuffered = true;
            BackColor = AppTheme.Background;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            RecalculateLayout(availableWidth);
        }

        public void RecalculateLayout(int availableWidth)
        {
            Width = availableWidth;

            if (_message.Type is MessageType.SystemNotice or MessageType.Error)
            {
                string display = $"[{_message.TimeDisplay}] {_message.Content}";
                Size textSize = TextRenderer.MeasureText(
                    display,
                    AppTheme.SmallFont,
                    new Size(Math.Max(180, availableWidth - 80), int.MaxValue),
                    TextFormatFlags.WordBreak);

                int pillW = Math.Min(availableWidth - 36, textSize.Width + 28);
                int pillH = textSize.Height + 12;
                _bubbleRect = new Rectangle((availableWidth - pillW) / 2, 2, pillW, pillH);
                Height = pillH + 6;
                Invalidate();
                return;
            }

            bool isMine = _message.IsOwnMessage;
            bool isPrivate = _message.Type == MessageType.PrivateMessage;

            _headerText = isPrivate
                ? $"ÖZEL  •  {_message.Sender} → {_message.Recipient}   {_message.TimeDisplay}"
                : $"{_message.Sender}   {_message.TimeDisplay}";

            int maxBubbleWidth = Math.Min(500, (int)(availableWidth * 0.72));
            int innerMaxWidth = Math.Max(140, maxBubbleWidth - 28);

            Size headerSize = TextRenderer.MeasureText(_headerText, AppTheme.SmallBoldFont);
            Size bodySize = TextRenderer.MeasureText(
                _message.Content,
                AppTheme.BodyFont,
                new Size(innerMaxWidth, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);

            int bubbleW = Math.Clamp(Math.Max(headerSize.Width, bodySize.Width) + 28, 150, maxBubbleWidth);
            int bubbleH = headerSize.Height + bodySize.Height + 24;

            if (isMine)
            {
                _avatarRect = Rectangle.Empty;
                _bubbleRect = new Rectangle(availableWidth - bubbleW - 16, 2, bubbleW, bubbleH);
            }
            else
            {
                _avatarRect = new Rectangle(14, 4, 34, 34);
                _bubbleRect = new Rectangle(56, 2, bubbleW, bubbleH);
            }

            Height = Math.Max(bubbleH + 6, 44);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(AppTheme.Background);

            if (_message.Type is MessageType.SystemNotice or MessageType.Error)
            {
                PaintSystemPill(g);
                return;
            }

            bool isMine = _message.IsOwnMessage;
            bool isPrivate = _message.Type == MessageType.PrivateMessage;

            if (!isMine && !_avatarRect.IsEmpty)
            {
                Color avatarBg = isPrivate ? AppTheme.PrivateAccent : AppTheme.GetAvatarColor(_message.Sender);
                using var avatarBrush = new SolidBrush(avatarBg);
                g.FillEllipse(avatarBrush, _avatarRect);

                TextRenderer.DrawText(
                    g,
                    AppTheme.GetInitials(_message.Sender),
                    AppTheme.SmallBoldFont,
                    _avatarRect,
                    AppTheme.TextPrimary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            Color bubbleBg = isPrivate
                ? AppTheme.PrivateBubble
                : (isMine ? AppTheme.AccentOwnBubble : AppTheme.SurfaceElevated);

            Color borderCol = isPrivate
                ? AppTheme.PrivateAccent
                : (isMine ? Color.FromArgb(120, 129, 140, 248) : AppTheme.Border);

            using var path = AppTheme.CreateRoundedPath(_bubbleRect, 12);
            using var fillBrush = new SolidBrush(bubbleBg);
            g.FillPath(fillBrush, path);

            using var borderPen = new Pen(borderCol, isPrivate ? 1.4f : 1f);
            g.DrawPath(borderPen, path);

            Color headerColor = isPrivate
                ? AppTheme.PrivateAccent
                : (isMine ? Color.FromArgb(224, 231, 255) : AppTheme.AccentSecondary);

            var headerRect = new Rectangle(_bubbleRect.X + 14, _bubbleRect.Y + 8, _bubbleRect.Width - 28, 18);
            TextRenderer.DrawText(
                g,
                _headerText,
                AppTheme.SmallBoldFont,
                headerRect,
                headerColor,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);

            var bodyRect = new Rectangle(_bubbleRect.X + 14, _bubbleRect.Y + 28, _bubbleRect.Width - 28, _bubbleRect.Height - 36);
            TextRenderer.DrawText(
                g,
                _message.Content,
                AppTheme.BodyFont,
                bodyRect,
                AppTheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
        }

        private void PaintSystemPill(Graphics g)
        {
            bool isError = _message.Type == MessageType.Error;
            Color bg = isError ? Color.FromArgb(50, 244, 63, 94) : Color.FromArgb(28, 40, 58);
            Color border = isError ? AppTheme.Danger : AppTheme.Border;
            Color fg = isError ? Color.FromArgb(254, 205, 211) : AppTheme.TextSecondary;

            using var path = AppTheme.CreateRoundedPath(_bubbleRect, _bubbleRect.Height / 2);
            using var fill = new SolidBrush(bg);
            g.FillPath(fill, path);

            using var pen = new Pen(border, 1f);
            g.DrawPath(pen, path);

            string display = $"[{_message.TimeDisplay}] {_message.Content}";
            TextRenderer.DrawText(
                g,
                display,
                AppTheme.SmallFont,
                _bubbleRect,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }
    }
}
