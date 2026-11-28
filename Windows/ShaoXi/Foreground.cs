using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace ShaoXi;

internal static class Foreground
{
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder title, int count);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetLastInputInfo(ref LastInputInfo info);
    [StructLayout(LayoutKind.Sequential)] private struct LastInputInfo { public uint Size; public uint Time; }

    private static readonly HashSet<string> Browsers = new(StringComparer.OrdinalIgnoreCase) { "chrome", "msedge", "firefox", "brave", "Arc", "Vivaldi" };
    private static readonly string[] AIWords = ["ChatGPT", "Claude", "DeepSeek", "Perplexity", "Gemini", "豆包", "通义千问", "Kimi", "腾讯元宝"];

    public static (bool Active, string Name) Read(Settings settings)
    {
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info)) return (false, "无法读取空闲状态");
        if (unchecked((uint)Environment.TickCount - info.Time) >= 60_000) return (false, "暂时离开电脑");
        var window = GetForegroundWindow();
        if (window == IntPtr.Zero) return (false, "等待 AI 工具");
        GetWindowThreadProcessId(window, out uint id);
        try
        {
            using var process = Process.GetProcessById((int)id);
            var name = process.ProcessName;
            if (settings.Enabled.Contains(name)) return (true, settings.Apps.GetValueOrDefault(name, name));
            if (settings.BrowserEnabled && Browsers.Contains(name))
            {
                var title = new StringBuilder(2048);
                GetWindowText(window, title, title.Capacity);
                if (AIWords.Any(word => title.ToString().Contains(word, StringComparison.OrdinalIgnoreCase))) return (true, "浏览器中的 AI 页面");
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        return (false, "当前未使用 AI 工具");
    }
}
