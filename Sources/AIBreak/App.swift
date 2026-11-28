import SwiftUI
import AppKit
import ApplicationServices
import ServiceManagement
import BreakCore

@main
struct AIBreakApp: App {
    @NSApplicationDelegateAdaptor(AppDelegate.self) var delegate
    var body: some Scene { Settings { EmptyView() } }
}

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    var status: NSStatusItem!
    var dashboard: NSWindow!
    var reminder: NSWindow?
    let model = Monitor()

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)
        status = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        status.button?.image = NSImage(systemSymbolName: "leaf.fill", accessibilityDescription: "稍息 · AI 使用提醒")
        status.button?.target = self
        status.button?.action = #selector(showDashboard)
        dashboard = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 880, height: 650), styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false)
        dashboard.title = "稍息 · AI 使用提醒器"
        dashboard.titlebarAppearsTransparent = true
        dashboard.isReleasedWhenClosed = false
        dashboard.contentView = NSHostingView(rootView: Dashboard(model: model))
        dashboard.center()
        model.onReminder = { [weak self] kind in self?.showReminder(kind) }
        model.onStatus = { [weak self] text in self?.status.button?.toolTip = text }
        showDashboard()
        model.start()
    }

    @objc func showDashboard() {
        dashboard.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
    }

    func showReminder(_ kind: BreakKind) {
        reminder?.close()
        let panel = NSPanel(contentRect: NSRect(x: 0, y: 0, width: 500, height: 530), styleMask: [.titled, .fullSizeContentView], backing: .buffered, defer: false)
        panel.titlebarAppearsTransparent = true
        panel.titleVisibility = .hidden
        panel.level = .floating
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        panel.isReleasedWhenClosed = false
        panel.contentView = NSHostingView(rootView: ReminderView(model: model, kind: kind, close: { [weak self] in self?.reminder?.close(); self?.reminder = nil }))
        panel.center()
        panel.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
        NSSound(named: "Glass")?.play()
        reminder = panel
    }
}

struct TrackedApp: Identifiable {
    let id: String
    let name: String
}

@MainActor
final class Monitor: ObservableObject {
    static let defaults = [
        TrackedApp(id: "com.openai.chat", name: "ChatGPT"),
        TrackedApp(id: "com.openai.codex", name: "Codex"),
        TrackedApp(id: "ai.perplexity.mac", name: "Perplexity"),
        TrackedApp(id: "com.google.antigravity", name: "Antigravity"),
        TrackedApp(id: "com.anthropic.claudefordesktop", name: "Claude"),
        TrackedApp(id: "com.todesktop.230313mzl4w4u92", name: "Cursor"),
        TrackedApp(id: "com.exafunction.windsurf", name: "Windsurf"),
        TrackedApp(id: "com.microsoft.VSCode", name: "Visual Studio Code")
    ]
    @Published var clock = SessionClock()
    @Published var paused = false
    @Published var active = false
    @Published var currentName = "等待 AI 工具"
    @Published var reminderKind: BreakKind?
    @Published var breakRemaining = 0
    @Published var snoozeUntil: Date?
    @Published var browserEnabled = UserDefaults.standard.bool(forKey: "browserEnabled") {
        didSet { UserDefaults.standard.set(browserEnabled, forKey: "browserEnabled") }
    }
    @Published var enabledIDs: Set<String> = Set(UserDefaults.standard.stringArray(forKey: "enabledIDs") ?? Array(defaults.dropLast().map(\.id))) {
        didSet { UserDefaults.standard.set(Array(enabledIDs), forKey: "enabledIDs") }
    }
    @Published var customIDs: [String] = UserDefaults.standard.stringArray(forKey: "customIDs") ?? [] {
        didSet { UserDefaults.standard.set(customIDs, forKey: "customIDs") }
    }
    @Published var hasAccessibility = AXIsProcessTrusted()
    @Published var launchAtLogin = SMAppService.mainApp.status == .enabled
    @Published var loginError: String?
    var onReminder: ((BreakKind) -> Void)?
    var onStatus: ((String) -> Void)?
    private var timer: Timer?
    private var last = Date()
    private var observers: [NSObjectProtocol] = []
    private var sleeping = false
    private var breakStarted: Date?
    private var breakDuration = 0

    var apps: [TrackedApp] { Self.defaults + customIDs.map { TrackedApp(id: $0, name: appName($0)) } }
    var resting: Bool { breakStarted != nil }
    var statusText: String {
        if reminderKind != nil { return resting ? "休息中" : "该休息一下了" }
        if paused { return "已暂停" }
        if snoozeUntil != nil { return "已稍后提醒 · 仍在计时" }
        return active ? "正在专注" : "计时已暂停"
    }

    func start() {
        let center = NSWorkspace.shared.notificationCenter
        for name in [NSWorkspace.willSleepNotification, NSWorkspace.screensDidSleepNotification] {
            observers.append(center.addObserver(forName: name, object: nil, queue: .main) { [weak self] _ in
                MainActor.assumeIsolated { self?.sleeping = true }
            })
        }
        for name in [NSWorkspace.didWakeNotification, NSWorkspace.screensDidWakeNotification] {
            observers.append(center.addObserver(forName: name, object: nil, queue: .main) { [weak self] _ in
                MainActor.assumeIsolated { self?.sleeping = false; self?.clock.reset(); self?.last = Date() }
            })
        }
        timer = Timer.scheduledTimer(withTimeInterval: 1, repeats: true) { [weak self] _ in
            MainActor.assumeIsolated { self?.tick() }
        }
    }

    private func tick() {
        let now = Date()
        let delta = now.timeIntervalSince(last)
        last = now
        hasAccessibility = AXIsProcessTrusted()
        if let start = breakStarted {
            breakRemaining = max(0, breakDuration - Int(now.timeIntervalSince(start)))
            if breakRemaining == 0, let kind = reminderKind { clock.finish(kind); breakStarted = nil; reminderKind = nil }
            return
        }
        if reminderKind != nil { return }
        if delta > 10 { clock.reset(); return }
        let app = NSWorkspace.shared.frontmostApplication
        let idle = CGEventSource.secondsSinceLastEventType(.combinedSessionState, eventType: CGEventType(rawValue: UInt32.max)!)
        let id = app?.bundleIdentifier ?? ""
        let matched = enabledIDs.contains(id) || (browserEnabled && hasAccessibility && browserIsAI(app))
        active = !paused && !sleeping && idle < 60 && matched
        if paused { currentName = "随时可以继续"; return }
        currentName = sleeping ? "电脑正在休眠" : idle >= 60 ? "暂时离开电脑" : matched ? (app?.localizedName ?? "AI 工具") : "当前未使用 AI 工具"
        let due = clock.advance(seconds: delta, active: active)
        if let until = snoozeUntil, now < until { return }
        snoozeUntil = nil
        onStatus?("稍息 · \(statusText) · 已使用 \(Int(clock.session / 60)) 分钟")
        if let due { reminderKind = due; onReminder?(due) }
    }

    func requestAccessibility() {
        let options = ["AXTrustedCheckOptionPrompt": true] as CFDictionary
        hasAccessibility = AXIsProcessTrustedWithOptions(options)
    }

    private func browserIsAI(_ app: NSRunningApplication?) -> Bool {
        guard let app, ["com.apple.Safari", "com.google.Chrome", "com.microsoft.edgemac", "company.thebrowser.Browser", "org.mozilla.firefox", "com.brave.Browser"].contains(app.bundleIdentifier ?? "") else { return false }
        let element = AXUIElementCreateApplication(app.processIdentifier)
        var value: CFTypeRef?
        guard AXUIElementCopyAttributeValue(element, kAXFocusedWindowAttribute as CFString, &value) == .success, let value else { return false }
        let window = unsafeDowncast(value, to: AXUIElement.self)
        var title: CFTypeRef?
        guard AXUIElementCopyAttributeValue(window, kAXTitleAttribute as CFString, &title) == .success, let text = title as? String else { return false }
        return ["chatgpt", "claude", "deepseek", "perplexity", "gemini", "豆包", "通义千问", "kimi", "腾讯元宝"].contains { text.localizedCaseInsensitiveContains($0) }
    }

    func beginBreak(_ kind: BreakKind) {
        breakDuration = kind == .eyes ? 20 : 120
        breakRemaining = breakDuration
        breakStarted = Date()
    }
    func snooze() {
        snoozeUntil = Date().addingTimeInterval(300)
        reminderKind = nil; breakStarted = nil
    }
    func preview(_ kind: BreakKind) {
        guard reminderKind == nil else { return }
        reminderKind = kind; onReminder?(kind)
    }
    func addApplication() {
        let panel = NSOpenPanel()
        panel.title = "选择要计时的 AI 应用"
        panel.directoryURL = URL(fileURLWithPath: "/Applications")
        panel.allowedContentTypes = [.application]
        panel.allowsMultipleSelection = false
        if panel.runModal() == .OK, let url = panel.url, let id = Bundle(url: url)?.bundleIdentifier {
            if !apps.contains(where: { $0.id == id }) { customIDs.append(id) }
            enabledIDs.insert(id)
        }
    }
    func appName(_ id: String) -> String {
        guard let url = NSWorkspace.shared.urlForApplication(withBundleIdentifier: id) else { return id }
        return url.deletingPathExtension().lastPathComponent
    }
    func setLogin(_ enabled: Bool) {
        do {
            if enabled { try SMAppService.mainApp.register() } else { try SMAppService.mainApp.unregister() }
            launchAtLogin = SMAppService.mainApp.status == .enabled
        } catch { loginError = error.localizedDescription; launchAtLogin = SMAppService.mainApp.status == .enabled }
    }
}

let ink = Color(red: 0.88, green: 0.91, blue: 0.85)
let muted = Color(red: 0.55, green: 0.61, blue: 0.56)
let accent = Color(red: 0.76, green: 0.88, blue: 0.58)
let appBackground = Color(red: 0.075, green: 0.105, blue: 0.09)
let card = Color(red: 0.115, green: 0.15, blue: 0.128)

struct Dashboard: View {
    @ObservedObject var model: Monitor
    @State private var selected = 0
    var body: some View {
        HStack(spacing: 0) {
            VStack(alignment: .leading, spacing: 28) {
                HStack(spacing: 10) { Image(systemName: "leaf.fill").font(.title2).foregroundStyle(accent); Text("稍息").font(.system(size: 25, weight: .semibold)) }
                    .padding(.bottom, 28)
                nav("专注与休息", icon: "circle.dotted.circle", index: 0)
                nav("识别与设置", icon: "slider.horizontal.3", index: 1)
                Spacer()
                Text("让思绪走远\n让身体回来。")
                    .font(.system(size: 16, weight: .medium)).lineSpacing(8).foregroundStyle(muted)
                Text("AI 使用提醒器  /  1.0").font(.system(size: 10)).foregroundStyle(muted)
                Button("退出稍息") { NSApp.terminate(nil) }.buttonStyle(.plain).font(.caption).foregroundStyle(muted)
            }.padding(28).frame(width: 205).frame(maxHeight: .infinity).background(Color.black.opacity(0.15))
            Group { if selected == 0 { overview } else { settings } }.padding(32).frame(maxWidth: .infinity, maxHeight: .infinity)
        }
        .foregroundStyle(ink).background(appBackground).preferredColorScheme(.dark)
        .frame(width: 880, height: 650)
    }
    func nav(_ title: String, icon: String, index: Int) -> some View {
        Button { selected = index } label: {
            HStack(spacing: 10) { Image(systemName: icon); Text(title) }.font(.system(size: 13, weight: .medium)).foregroundStyle(selected == index ? accent : muted)
        }.buttonStyle(.plain)
    }
    var overview: some View {
        VStack(alignment: .leading, spacing: 23) {
            HStack { Text("留一点时间，给自己。").font(.system(size: 25, weight: .medium)); Spacer(); Text("LOCAL ONLY").font(.system(size: 9, design: .monospaced)).foregroundStyle(muted) }
            Text("和 AI 一起高效工作，也记得照顾眼睛与身体。") .font(.system(size: 12)).foregroundStyle(muted)
            HStack(spacing: 27) {
                ZStack {
                    Circle().stroke(accent.opacity(0.1), lineWidth: 7)
                    Circle().trim(from: 0, to: min(model.clock.eyeElapsed / 1200, 1)).stroke(accent, style: StrokeStyle(lineWidth: 7, lineCap: .round)).rotationEffect(.degrees(-90))
                    VStack(spacing: 6) {
                        Text(time(model.clock.session)).font(.system(size: 34, weight: .light, design: .rounded)).monospacedDigit()
                        Text("本轮 AI 使用").font(.system(size: 10)).foregroundStyle(muted)
                    }
                }.frame(width: 154, height: 154)
                VStack(alignment: .leading, spacing: 12) {
                    Label(model.statusText, systemImage: model.active ? "circle.fill" : "pause.circle").foregroundStyle(accent).font(.system(size: 13, weight: .medium))
                    Text(model.currentName).font(.system(size: 12)).foregroundStyle(muted).lineLimit(1)
                    Button(model.paused ? "继续计时" : "暂停计时") { model.paused.toggle() }.buttonStyle(SoftButton())
                }
                Spacer(minLength: 0)
            }.padding(25).frame(maxWidth: .infinity).background(card, in: RoundedRectangle(cornerRadius: 20))
            HStack(spacing: 14) {
                reminderCard("望向窗外", subtitle: "每 20 分钟 · 远眺 20 秒", icon: "eye", elapsed: model.clock.eyeElapsed, interval: 1200)
                reminderCard("起来动一动", subtitle: "每 60 分钟 · 活动 2 分钟", icon: "figure.cooldown", elapsed: model.clock.movementElapsed, interval: 3600)
            }
            HStack(alignment: .top, spacing: 10) {
                Image(systemName: "sparkle").foregroundStyle(accent)
                Text("只在你使用选中的 AI 工具时计时。闲置 1 分钟后暂停，离开或闲置满 5 分钟后，本轮重新开始。")
                    .font(.system(size: 11)).foregroundStyle(muted).lineSpacing(5)
            }
            Spacer(minLength: 0)
            HStack { Text("小小的休息，是下一次专注的开始。").font(.system(size: 10)).foregroundStyle(muted); Spacer(); Button("预览提醒") { model.preview(.eyes) }.buttonStyle(.plain).font(.system(size: 11)).foregroundStyle(accent) }
        }
    }
    func reminderCard(_ title: String, subtitle: String, icon: String, elapsed: Double, interval: Double) -> some View {
        VStack(alignment: .leading, spacing: 13) {
            Image(systemName: icon).font(.system(size: 23, weight: .light)).foregroundStyle(accent)
            Text(title).font(.system(size: 17, weight: .medium))
            Text(subtitle).font(.system(size: 10)).foregroundStyle(muted)
            ProgressView(value: min(elapsed / interval, 1)).tint(accent)
            Text("还有 \(max(0, Int(ceil((interval - elapsed) / 60)))) 分钟").font(.system(size: 10)).foregroundStyle(muted)
        }.padding(20).frame(maxWidth: .infinity, alignment: .leading).background(card, in: RoundedRectangle(cornerRadius: 17))
    }
    var settings: some View {
        VStack(alignment: .leading, spacing: 18) {
            Text("把休息，融入工作。").font(.system(size: 25, weight: .medium))
            Text("选择哪些应用的前台使用时间需要被记录。") .font(.system(size: 12)).foregroundStyle(muted)
            ScrollView {
                VStack(alignment: .leading, spacing: 15) {
                    ForEach(model.apps) { app in
                        Toggle(app.name, isOn: Binding(get: { model.enabledIDs.contains(app.id) }, set: { if $0 { model.enabledIDs.insert(app.id) } else { model.enabledIDs.remove(app.id) } })).toggleStyle(.switch).tint(accent)
                    }
                    Button("＋ 添加 Mac 应用…") { model.addApplication() }.buttonStyle(.plain).foregroundStyle(accent)
                    Text("选择编辑器后，它的全部前台使用时间都会计入。") .font(.system(size: 10)).foregroundStyle(muted)
                    Divider().padding(.vertical, 3)
                    Toggle("识别浏览器里的 AI 页面", isOn: $model.browserEnabled).toggleStyle(.switch).tint(accent)
                    Text("仅在本机匹配当前窗口标题中的 ChatGPT、Claude、DeepSeek 等名称，不读取聊天内容。自定义标题可能无法识别。") .font(.system(size: 11)).foregroundStyle(muted).lineSpacing(4)
                    if model.browserEnabled {
                        HStack {
                            Label(model.hasAccessibility ? "辅助功能权限已开启" : "需要辅助功能权限", systemImage: model.hasAccessibility ? "checkmark.circle" : "lock")
                            Spacer()
                            if !model.hasAccessibility { Button("开启权限") { model.requestAccessibility() } }
                        }.font(.system(size: 11)).foregroundStyle(accent)
                    }
                    Divider().padding(.vertical, 3)
                    Toggle("登录 Mac 时启动", isOn: Binding(get: { model.launchAtLogin }, set: { model.setLogin($0) })).toggleStyle(.switch).tint(accent)
                    if let error = model.loginError { Text(error).font(.caption).foregroundStyle(.orange) }
                    HStack {
                        Button("预览远眺提醒") { model.preview(.eyes) }
                        Button("预览运动提醒") { model.preview(.movement) }
                    }.buttonStyle(SoftButton())
                    Text("提醒以独立浮窗和声音呈现。关闭主窗口后，稍息仍会在菜单栏运行。计时与应用名单只保存在本机，不联网。") .font(.system(size: 11)).foregroundStyle(muted).lineSpacing(4)
                }.padding(22).background(card, in: RoundedRectangle(cornerRadius: 18))
            }
        }
    }
    func time(_ seconds: Double) -> String { String(format: "%02d:%02d", Int(seconds) / 60, Int(seconds) % 60) }
}

struct SoftButton: ButtonStyle {
    func makeBody(configuration: Configuration) -> some View {
        configuration.label.font(.system(size: 12, weight: .medium)).padding(.horizontal, 17).padding(.vertical, 9)
            .foregroundStyle(accent).background(accent.opacity(configuration.isPressed ? 0.22 : 0.10), in: Capsule())
    }
}

struct ReminderView: View {
    @ObservedObject var model: Monitor
    let kind: BreakKind
    let close: () -> Void
    var body: some View {
        VStack(spacing: 22) {
            Text("稍 息  /  TAKE A BREATH").font(.system(size: 10, design: .monospaced)).tracking(3).foregroundStyle(muted)
            ZStack {
                Circle().fill(accent.opacity(0.07)).frame(width: 120, height: 120)
                Image(systemName: kind == .eyes ? "sun.horizon" : "figure.cooldown").font(.system(size: 53, weight: .ultraLight)).foregroundStyle(accent)
            }
            Text(kind == .eyes ? "让目光，走远一点。" : "站起来，让身体醒一醒。") .font(.system(size: 25, weight: .medium))
            Text(kind == .eyes ? "你已经和 AI 专注了 20 分钟。\n移开目光，望向窗外远处，放松 20 秒。" : "你已经和 AI 专注了 1 小时。\n起身走走，或做几次舒适的浅蹲与伸展。")
                .font(.system(size: 13)).foregroundStyle(muted).multilineTextAlignment(.center).lineSpacing(7)
            if model.resting {
                Text("\(model.breakRemaining) 秒").font(.system(size: 32, weight: .light, design: .rounded)).monospacedDigit().foregroundStyle(accent)
                Text("放松一下，倒计时结束后会自动继续计时。") .font(.system(size: 11)).foregroundStyle(muted)
            } else {
                Button(kind == .eyes ? "开始远眺 · 20 秒" : "开始活动 · 2 分钟") { model.beginBreak(kind) }.buttonStyle(SoftButton())
                Button("5 分钟后提醒") { model.snooze(); close() }.buttonStyle(.plain).font(.system(size: 11)).foregroundStyle(muted)
            }
        }.padding(38).frame(width: 500, height: 530).foregroundStyle(ink).background(appBackground).preferredColorScheme(.dark)
            .onChange(of: model.reminderKind) { _, new in if new == nil { close() } }
    }
}
