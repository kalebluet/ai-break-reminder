using ShaoXi;

static void Check(bool condition, string name) { if (!condition) throw new Exception("FAIL: " + name); }
var clock = new SessionClock();
Check(clock.Advance(1199, true) == null, "阈值前不提醒");
Check(clock.Advance(1, true) == BreakKind.Eyes, "20 分钟远眺");
clock.Finish(BreakKind.Eyes);
Check(clock.Session == 1200 && clock.EyeElapsed == 0 && clock.MovementElapsed == 1200, "远眺保留运动进度");
Check(clock.Advance(1200, true) == BreakKind.Eyes, "40 分钟再次远眺");
clock.Finish(BreakKind.Eyes);
Check(clock.Advance(1200, true) == BreakKind.Movement, "60 分钟运动优先");
clock.Finish(BreakKind.Movement);
Check(clock.Session == 0 && clock.EyeElapsed == 0 && clock.MovementElapsed == 0, "运动结束重置");
clock.Advance(700, true);
clock.Advance(60, false);
Check(clock.EyeElapsed == 700, "短暂离开暂停");
clock.Advance(240, false);
Check(clock.Session == 0, "离开5分钟清零");
clock.Advance(500, true);
clock.Advance(200, false);
clock.Advance(-10, true);
Check(clock.Session == 500 && clock.Away == 0, "恢复计时、负时间防护");
clock.Advance(700, true);
Check(clock.Advance(300, true) == BreakKind.Eyes, "稍后提醒期间保留逾期提醒");
Console.WriteLine("PASS: Windows 计时核心 11 项检查通过。");
