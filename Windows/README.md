# 稍息 · Windows 版

原生 Windows Forms 桌面程序，无网页或 WebView。与 macOS 版放在同一个项目中。

## 使用

解压发布包后双击 `ShaoXi.exe`。程序自带 .NET 运行时，不需要另装 .NET，也不需要管理员权限。关闭主窗口后继续在系统托盘运行；双击托盘图标可打开，托盘右键可退出。

适用于 Windows 10/11 的 x64 电脑；ARM64 电脑可构建 ARM64 版。本程序尚未进行代码签名。

在“识别与设置”选择 AI 应用，也可以选择其他 `.exe` 添加进程名。选择主应用程序，避免选择更新器或启动器。默认识别 ChatGPT、Codex、Claude、Cursor、Windsurf、Perplexity、Antigravity；如果软件更新改变了进程名，请重新添加。选择编辑器后，其全部前台使用均计入。

## 计时与提醒

- AI 工具处于前台且键鼠未闲置时计时。
- 20 分钟提醒望向窗外远处 20 秒；每 60 分钟提醒起身做 2 分钟轻量活动。
- 远眺结束重置远眺进度，保留运动进度；运动结束重置本轮。重合时优先运动提醒。
- 切换到其他工具暂停；键鼠闲置 1 分钟后暂停；非活动满 5 分钟重置。锁屏不计时，休眠恢复后重置。
- “5 分钟后提醒”期间继续计时；关闭提醒也按稍后处理。休息倒计时期间暂停计时，结束后恢复。
- 手动暂停保留进度。退出不保存本轮时间。
- 提醒为置顶原生窗口和声音，同时发送托盘气泡（气泡能否显示受系统通知设置影响）。
- “预览提醒”不会修改已有计时进度。

可选浏览器标题识别，支持 Chrome、Edge、Firefox、Brave、Arc、Vivaldi。仅匹配标题中已知 AI 名称，标题不含名称可能漏计，其他页面含相同名称可能误计。不读取 URL 或聊天内容，不保存窗口标题。

设置保存在 `%LOCALAPPDATA%\ShaoXi\settings.json`。登录启动开关只写入当前用户的 Run 项，不需要管理员权限；启用后请保持程序路径不变。移除应用前关闭登录启动。

## 从源码构建

安装 .NET 10 SDK，然后在 PowerShell 执行：

```powershell
./Windows/build.ps1
# ARM64：
./Windows/build.ps1 -Runtime win-arm64
```

输出在 `dist/windows-win-x64/ShaoXi.exe`。也可直接用 `dotnet publish`：

```powershell
dotnet publish Windows/ShaoXi/ShaoXi.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist/windows-win-x64
```

计时核心检查可跨平台运行：

```sh
dotnet run --project Windows/ClockChecks/ClockChecks.csproj
```

Windows 界面、托盘、锁屏与开机启动需要在 Windows 机器上验证；macOS 交叉编译不等于完成这些实机验证。
