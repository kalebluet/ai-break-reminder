import BreakCore

@main
struct ClockChecks {
    static func main() {
        testEyeAndMovementCadence()
        testShortAbsencePausesAndLongAbsenceResets()
        testResumeAndNegativeDelta()
        print("PASS: 3 组计时检查全部通过（20/60 分钟、暂停/重置、恢复/负时间）")
    }
    static func testEyeAndMovementCadence() {
        var clock = SessionClock()
        precondition(clock.advance(seconds: 1199, active: true) == nil)
        precondition(clock.advance(seconds: 1, active: true) == .eyes)
        clock.finish(.eyes)
        precondition(clock.advance(seconds: 1200, active: true) == .eyes)
        clock.finish(.eyes)
        precondition(clock.advance(seconds: 1200, active: true) == .movement)
        clock.finish(.movement)
        precondition(clock.session == 0)
    }
    static func testShortAbsencePausesAndLongAbsenceResets() {
        var clock = SessionClock()
        _ = clock.advance(seconds: 700, active: true)
        _ = clock.advance(seconds: 60, active: false)
        precondition(clock.eyeElapsed == 700)
        _ = clock.advance(seconds: 240, active: false)
        precondition(clock.eyeElapsed == 0)
    }
    static func testResumeAndNegativeDelta() {
        var clock = SessionClock()
        _ = clock.advance(seconds: 500, active: true)
        _ = clock.advance(seconds: 200, active: false)
        _ = clock.advance(seconds: -10, active: true)
        precondition(clock.session == 500)
        precondition(clock.away == 0)
    }
}
