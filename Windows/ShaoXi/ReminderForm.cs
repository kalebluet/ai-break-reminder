using System.Diagnostics;

namespace ShaoXi;

internal sealed class ReminderForm : Form
{
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 200 };
    private readonly Stopwatch elapsed = new();
    private readonly int duration;
    private readonly Label remaining;
    private readonly Button start;
    private readonly Button later;
    public bool Completed { get; private set; }

    public ReminderForm(BreakKind kind, bool preview)
    {
        duration = kind == BreakKind.Eyes ? 20 : 120;
        Text = preview ? "稍息 · 提醒预览" : "稍息 · 该休息一下了";
        ClientSize = new Size(530, 500);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.Ink;
        AutoScaleMode = AutoScaleMode.Dpi;
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(35), FlowDirection = FlowDirection.TopDown, WrapContents = false };
        flow.Controls.Add(CenterLabel(preview ? "稍息 / PREVIEW" : "稍息 / TAKE A BREATH", 10, Theme.Muted, 40));
        flow.Controls.Add(CenterLabel(kind == BreakKind.Eyes ? "◉" : "↟", 52, Theme.Accent, 105));
        flow.Controls.Add(CenterLabel(kind == BreakKind.Eyes ? "让目光，走远一点。" : "站起来，让身体醒一醒。", 22, Theme.Ink, 60));
        flow.Controls.Add(CenterLabel(kind == BreakKind.Eyes ? "移开目光，望向窗外远处。\n放松 20 秒，再回到你的思绪。" : "起身走走，或做几次舒适的浅蹲与伸展。\n轻轻活动 2 分钟。", 11, Theme.Muted, 70));
        remaining = CenterLabel("", 24, Theme.Accent, 50); remaining.Visible = false;
        flow.Controls.Add(remaining);
        start = Theme.Button(kind == BreakKind.Eyes ? "开始远眺 · 20 秒" : "开始活动 · 2 分钟", BeginBreak, 460);
        later = Theme.Button(preview ? "关闭预览" : "5 分钟后提醒", Close, 460);
        flow.Controls.Add(start); flow.Controls.Add(later);
        Controls.Add(flow);
        timer.Tick += (_, _) =>
        {
            int seconds = Math.Max(0, duration - (int)elapsed.Elapsed.TotalSeconds);
            remaining.Text = $"{seconds} 秒";
            if (seconds == 0) { Completed = true; Close(); }
        };
    }

    private static Label CenterLabel(string text, float size, Color color, int height) => new()
    {
        Text = text, Width = 460, Height = height, Font = Theme.Font(size), ForeColor = color,
        TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(0)
    };
    private void BeginBreak()
    {
        start.Visible = false;
        later.Text = "中断休息 · 稍后提醒";
        remaining.Text = $"{duration} 秒";
        remaining.Visible = true;
        elapsed.Restart(); timer.Start();
    }
    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
}
