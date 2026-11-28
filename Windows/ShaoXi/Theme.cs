using System.Drawing.Drawing2D;
using System.ComponentModel;

namespace ShaoXi;

internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(19, 27, 23);
    public static readonly Color Card = Color.FromArgb(29, 39, 33);
    public static readonly Color Accent = Color.FromArgb(194, 225, 148);
    public static readonly Color Ink = Color.FromArgb(225, 232, 217);
    public static readonly Color Muted = Color.FromArgb(148, 161, 148);
    public static Font Font(float size, FontStyle style = FontStyle.Regular) => new("Microsoft YaHei UI", size, style);

    public static Button Button(string text, Action action, int width = 150)
    {
        var button = new Button
        {
            Text = text, Width = width, Height = 38, FlatStyle = FlatStyle.Flat,
            BackColor = Card, ForeColor = Accent, Font = Font(10), Cursor = Cursors.Hand,
            Margin = new Padding(0, 5, 10, 5), AccessibleName = text
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(65, 82, 60);
        button.Click += (_, _) => action();
        return button;
    }

    public static Label Label(string text, float size = 10, Color? color = null) => new()
    {
        Text = text, AutoSize = true, ForeColor = color ?? Ink, Font = Font(size),
        Margin = new Padding(0, 0, 0, 14), MaximumSize = new Size(570, 0)
    };

    public static GraphicsPath Round(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

internal sealed class FocusCanvas : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SessionClock Clock { get; set; } = null!;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Status { get; set; } = "等待 AI 工具";
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Current { get; set; } = "";
    public FocusCanvas() { DoubleBuffered = true; Height = 375; Dock = DockStyle.Top; BackColor = Theme.Background; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float width = ClientSize.Width;
        using var fill = new SolidBrush(Theme.Card);
        using var mainCard = Theme.Round(new RectangleF(0, 0, width - 1, 192), 18);
        g.FillPath(fill, mainCard);
        using var basePen = new Pen(Color.FromArgb(50, 64, 48), 6);
        using var progressPen = new Pen(Theme.Accent, 6) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawEllipse(basePen, 28, 24, 142, 142);
        if (Clock.EyeElapsed > 0) g.DrawArc(progressPen, 28, 24, 142, 142, -90, (float)Math.Min(Clock.EyeElapsed / 1200 * 360, 360));
        Draw(g, $"{(int)Clock.Session / 60:00}:{(int)Clock.Session % 60:00}", 28, Theme.Ink, new RectangleF(29, 61, 141, 45), true);
        Draw(g, "本轮 AI 使用", 9, Theme.Muted, new RectangleF(29, 112, 141, 24), true);
        Draw(g, Status, 15, Theme.Accent, new RectangleF(207, 50, width - 230, 32));
        Draw(g, Current, 10, Theme.Muted, new RectangleF(207, 99, width - 230, 50));
        var half = (width - 15) / 2;
        DrawReminder(g, new RectangleF(0, 208, half, 155), "望向窗外", "每 20 分钟 · 远眺 20 秒", Clock.EyeElapsed, 1200);
        DrawReminder(g, new RectangleF(half + 15, 208, half, 155), "起来动一动", "每 60 分钟 · 活动 2 分钟", Clock.MovementElapsed, 3600);
    }
    private static void DrawReminder(Graphics g, RectangleF rect, string title, string subtitle, double elapsed, double interval)
    {
        using var fill = new SolidBrush(Theme.Card);
        using var path = Theme.Round(rect, 16);
        g.FillPath(fill, path);
        Draw(g, title, 15, Theme.Ink, new RectangleF(rect.X + 22, rect.Y + 21, rect.Width - 44, 30));
        Draw(g, subtitle, 9, Theme.Muted, new RectangleF(rect.X + 22, rect.Y + 62, rect.Width - 44, 24));
        using var track = new Pen(Color.FromArgb(50, 64, 48), 3);
        using var progress = new Pen(Theme.Accent, 3);
        g.DrawLine(track, rect.X + 22, rect.Y + 103, rect.Right - 22, rect.Y + 103);
        g.DrawLine(progress, rect.X + 22, rect.Y + 103, rect.X + 22 + (rect.Width - 44) * (float)Math.Min(elapsed / interval, 1), rect.Y + 103);
        Draw(g, $"还有 {Math.Max(0, (int)Math.Ceiling((interval - elapsed) / 60))} 分钟", 9, Theme.Muted, new RectangleF(rect.X + 22, rect.Y + 119, rect.Width - 44, 24));
    }
    private static void Draw(Graphics g, string text, float size, Color color, RectangleF rect, bool centered = false)
    {
        using var font = Theme.Font(size);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat { Alignment = centered ? StringAlignment.Center : StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter };
        g.DrawString(text, font, brush, rect, format);
    }
}
