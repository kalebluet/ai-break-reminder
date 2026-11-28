namespace ShaoXi;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var mutex = new Mutex(true, "Local\\ShaoXi.AIBreak.1", out bool first);
        ApplicationConfiguration.Initialize();
        if (!first) { MessageBox.Show("稍息已经在运行，请从系统托盘打开。", "稍息"); return; }
        Application.Run(new MainForm(args.Contains("--background")));
    }
}
