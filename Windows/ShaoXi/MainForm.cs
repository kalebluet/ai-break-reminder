using System.Diagnostics;
using Microsoft.Win32;

namespace ShaoXi;

internal sealed class MainForm : Form
{
    private readonly Settings settings = Settings.Load();
    private readonly SessionClock clock = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    private readonly NotifyIcon tray;
    private readonly FocusCanvas canvas;
    private readonly Panel content;
    private readonly Button pauseButton;
    private readonly Stopwatch elapsed = Stopwatch.StartNew();
    private bool paused, locked, exiting;
    private readonly bool startHidden;
    private double previous;
    private double snoozeUntil;
    private ReminderForm? reminder;

    public MainForm(bool startHidden)
    {
        this.startHidden = startHidden;
        Text = "稍息 · AI 使用提醒器";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        ClientSize = new Size(920, 680);
        MinimumSize = new Size(900, 710);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.Ink;
        Font = Theme.Font(10);
        AutoScaleMode = AutoScaleMode.Dpi;

        var sidebar = new Panel { Dock = DockStyle.Left, Width = 207, BackColor = Color.FromArgb(16, 23, 19), Padding = new Padding(24) };
        var brand = Theme.Label("稍 息", 25, Theme.Accent); brand.Location = new Point(27, 40);
        var focusNav = Theme.Button("◌  专注与休息", ShowOverview); focusNav.Location = new Point(25, 143);
        var settingsNav = Theme.Button("⚙  识别与设置", ShowSettings); settingsNav.Location = new Point(25, 199);
        var footer = Theme.Label("让思绪走远\n让身体回来。", 13, Theme.Muted); footer.Location = new Point(27, 475); footer.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
        var quit = Theme.Button("退出稍息", ExitApp); quit.Location = new Point(25, 596); quit.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
        sidebar.Controls.AddRange([brand, focusNav, settingsNav, footer, quit]);
        content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(32), AutoScroll = true };
        Controls.Add(content); Controls.Add(sidebar);
        canvas = new FocusCanvas { Clock = clock };
        pauseButton = Theme.Button("暂停计时", TogglePause, 135);

        var menu = new ContextMenuStrip();
        menu.Items.Add("打开稍息", null, (_, _) => OpenDashboard());
        menu.Items.Add("暂停 / 继续", null, (_, _) => TogglePause());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ExitApp());
        tray = new NotifyIcon { Icon = Icon, Text = "稍息 · AI 使用提醒器", ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += (_, _) => OpenDashboard();
        tray.BalloonTipClicked += (_, _) => { if (reminder != null) { reminder.Show(); reminder.Activate(); } else OpenDashboard(); };
        timer.Tick += (_, _) => TickClock();
        SystemEvents.PowerModeChanged += PowerChanged;
        SystemEvents.SessionSwitch += SessionChanged;
        ShowOverview();
        timer.Start();
    }

    protected override void OnShown(EventArgs e) { base.OnShown(e); if (startHidden) Hide(); }

    private void ShowOverview()
    {
        // canvas and pauseButton are reused, so remove them before disposing an old page.
        canvas.Parent?.Controls.Remove(canvas);
        pauseButton.Parent?.Controls.Remove(pauseButton);
        ClearContent();
        var flow = Page();
        flow.Controls.Add(Theme.Label("留一点时间，给自己。", 23));
        flow.Controls.Add(Theme.Label("和 AI 一起高效工作，也记得照顾眼睛与身体。", 10, Theme.Muted));
        canvas.Width = 610; canvas.Margin = new Padding(0, 8, 0, 14); canvas.Dock = DockStyle.None;
        flow.Controls.Add(canvas);
        var actions = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0), Width = 610 };
        actions.Controls.Add(pauseButton);
        actions.Controls.Add(Theme.Button("预览远眺提醒", () => Preview(BreakKind.Eyes), 135));
        actions.Controls.Add(Theme.Button("预览运动提醒", () => Preview(BreakKind.Movement), 135));
        flow.Controls.Add(actions);
        flow.Controls.Add(Theme.Label("只记录 AI 工具的前台使用。闲置 1 分钟后暂停；\n离开或闲置满 5 分钟后重新开始。关闭窗口后在托盘继续运行。", 9, Theme.Muted));
        flow.Controls.Add(Theme.Label("小小的休息，是下一次专注的开始。", 9, Theme.Muted));
        content.Controls.Add(flow);
    }

    private void ShowSettings()
    {
        canvas.Parent?.Controls.Remove(canvas);
        pauseButton.Parent?.Controls.Remove(pauseButton);
        ClearContent();
        var flow = Page();
        flow.Controls.Add(Theme.Label("把休息，融入工作。", 23));
        flow.Controls.Add(Theme.Label("选择哪些应用的前台使用时间需要计入。", 10, Theme.Muted));
        var list = new CheckedListBox
        {
            Width = 580, Height = 198, BackColor = Theme.Card, ForeColor = Theme.Ink,
            BorderStyle = BorderStyle.None, CheckOnClick = true, Font = Theme.Font(11), IntegralHeight = false,
            AccessibleName = "需要计时的 AI 应用"
        };
        var entries = settings.Apps.ToList();
        foreach (var entry in entries) list.Items.Add(entry.Value + "  ·  " + entry.Key, settings.Enabled.Contains(entry.Key));
        list.ItemCheck += (_, e) =>
        {
            string id = entries[e.Index].Key;
            if (e.NewValue == CheckState.Checked) settings.Enabled.Add(id); else settings.Enabled.Remove(id);
            settings.Save();
        };
        flow.Controls.Add(list);
        flow.Controls.Add(Theme.Button("＋ 添加 Windows 应用…", AddApp, 235));
        flow.Controls.Add(Theme.Label("编辑器的全部前台使用都会计入，无法区分其中的 AI 功能。", 9, Theme.Muted));
        var browser = new CheckBox { Text = "识别浏览器中的 AI 页面", Checked = settings.BrowserEnabled, AutoSize = true, Margin = new Padding(0, 8, 0, 12), ForeColor = Theme.Accent };
        browser.CheckedChanged += (_, _) => { settings.BrowserEnabled = browser.Checked; settings.Save(); };
        flow.Controls.Add(browser);
        flow.Controls.Add(Theme.Label("仅在本机匹配当前浏览器窗口标题中的 AI 名称。自定义标题可能漏计；\n其他标题包含 AI 名称可能误计。不读取 URL、聊天内容，不保存标题。", 9, Theme.Muted));
        var startup = new CheckBox { Text = "登录 Windows 时启动", Checked = StartupEnabled(), AutoSize = true, Margin = new Padding(0, 8, 0, 12), ForeColor = Theme.Accent };
        startup.CheckedChanged += (_, _) =>
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
                if (startup.Checked) key.SetValue("ShaoXi", $"\"{Application.ExecutablePath}\" --background");
                else key.DeleteValue("ShaoXi", false);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
            { MessageBox.Show("无法修改登录启动设置。\n" + ex.Message, "稍息"); }
            bool actual = StartupEnabled();
            if (startup.Checked != actual) BeginInvoke(() => startup.Checked = actual);
        };
        flow.Controls.Add(startup);
        flow.Controls.Add(Theme.Label("全部在本机运行 · 不联网 · 不需要管理员权限\n应用设置保存在 %LOCALAPPDATA%\\ShaoXi\\settings.json。", 9, Theme.Muted));
        content.Controls.Add(flow);
    }

    private static bool StartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        return key?.GetValue("ShaoXi") is string;
    }
    private FlowLayoutPanel Page() => new() { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Background };
    private void ClearContent() { while (content.Controls.Count > 0) { var control = content.Controls[0]; content.Controls.Remove(control); control.Dispose(); } }

    private void AddApp()
    {
        using var dialog = new OpenFileDialog { Title = "选择 AI 应用的主程序", Filter = "Windows 应用 (*.exe)|*.exe", CheckFileExists = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        string id = Path.GetFileNameWithoutExtension(dialog.FileName);
        settings.Apps[id] = id;
        settings.Enabled.Add(id);
        settings.Save();
        ShowSettings();
    }

    private void TickClock()
    {
        var now = elapsed.Elapsed.TotalSeconds;
        var delta = now - previous;
        previous = now;
        if (reminder != null || paused) return;
        if (delta > 10) { clock.Reset(); UpdateCanvas(false, "休眠或计时中断，已重新开始"); return; }
        var state = locked ? (Active: false, Name: "Windows 已锁定") : Foreground.Read(settings);
        var due = clock.Advance(delta, state.Active);
        UpdateCanvas(state.Active, state.Name);
        if (due != null && now >= snoozeUntil) ShowReminder(due.Value, preview: false);
    }

    private void UpdateCanvas(bool active, string current)
    {
        canvas.Status = paused ? "已暂停" : reminder != null ? "休息中" : elapsed.Elapsed.TotalSeconds < snoozeUntil ? "已稍后提醒 · 仍在计时" : active ? "正在专注" : "计时已暂停";
        canvas.Current = current;
        canvas.Invalidate();
        tray.Text = $"稍息 · {canvas.Status} · {(int)clock.Session / 60} 分钟";
        pauseButton.Text = paused ? "继续计时" : "暂停计时";
    }
    private void TogglePause() { paused = !paused; previous = elapsed.Elapsed.TotalSeconds; UpdateCanvas(false, paused ? "随时可以继续" : "正在识别当前应用"); }
    private void Preview(BreakKind kind) { if (reminder != null) { reminder.Activate(); return; } ShowReminder(kind, preview: true); }

    private void ShowReminder(BreakKind kind, bool preview)
    {
        reminder = new ReminderForm(kind, preview);
        reminder.FormClosed += (_, _) =>
        {
            if (!preview)
            {
                if (reminder.Completed) clock.Finish(kind);
                else snoozeUntil = elapsed.Elapsed.TotalSeconds + 300;
            }
            reminder.Dispose(); reminder = null;
            previous = elapsed.Elapsed.TotalSeconds;
            UpdateCanvas(false, "正在识别当前应用");
        };
        UpdateCanvas(false, preview ? "提醒预览" : "给自己一个小小的休息");
        reminder.Show();
        reminder.Activate();
        if (!preview)
        {
            tray.ShowBalloonTip(5000, "稍息 · 该休息了", kind == BreakKind.Eyes ? "移开目光，望向窗外远处 20 秒。" : "站起来走走，做些轻量活动。", ToolTipIcon.Info);
            System.Media.SystemSounds.Asterisk.Play();
        }
    }

    private void PowerChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(() => { if (e.Mode == PowerModes.Resume) { clock.Reset(); previous = elapsed.Elapsed.TotalSeconds; } });
    }
    private void SessionChanged(object sender, SessionSwitchEventArgs e)
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(() =>
        {
            if (e.Reason == SessionSwitchReason.SessionLock) locked = true;
            if (e.Reason == SessionSwitchReason.SessionUnlock) locked = false;
        });
    }
    private void OpenDashboard() { Show(); WindowState = FormWindowState.Normal; Activate(); }
    private void ExitApp() { exiting = true; Close(); }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
        timer.Stop();
        SystemEvents.PowerModeChanged -= PowerChanged;
        SystemEvents.SessionSwitch -= SessionChanged;
        reminder?.Close();
        tray.Visible = false; tray.Dispose(); timer.Dispose();
        canvas.Dispose(); pauseButton.Dispose();
        base.OnFormClosing(e);
    }
}
