public enum BreakKind: String, Sendable { case eyes, movement }

/// Counts only foreground, non-idle AI use. A real five-minute absence ends a session.
public struct SessionClock: Sendable {
    public private(set) var session: Double = 0
    public private(set) var eyeElapsed: Double = 0
    public private(set) var movementElapsed: Double = 0
    public private(set) var away: Double = 0
    public var eyeInterval: Double = 20 * 60
    public var movementInterval: Double = 60 * 60
    public init() {}

    public mutating func advance(seconds: Double, active: Bool) -> BreakKind? {
        let delta = max(0, seconds)
        guard active else {
            away += delta
            if away >= 300 { reset() }
            return nil
        }
        away = 0
        session += delta
        eyeElapsed += delta
        movementElapsed += delta
        // A movement reminder also gives the eyes a break; do not show two windows.
        if movementElapsed >= movementInterval { return .movement }
        if eyeElapsed >= eyeInterval { return .eyes }
        return nil
    }

    public mutating func finish(_ kind: BreakKind) {
        eyeElapsed = 0
        if kind == .movement { movementElapsed = 0; session = 0 }
    }

    public mutating func reset() {
        session = 0; eyeElapsed = 0; movementElapsed = 0; away = 0
    }
}
