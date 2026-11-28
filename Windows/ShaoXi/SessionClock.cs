namespace ShaoXi;

public enum BreakKind { Eyes, Movement }

public sealed class SessionClock
{
    public double Session { get; private set; }
    public double EyeElapsed { get; private set; }
    public double MovementElapsed { get; private set; }
    public double Away { get; private set; }
    public const double EyeInterval = 1200;
    public const double MovementInterval = 3600;

    public BreakKind? Advance(double seconds, bool active)
    {
        var delta = Math.Max(0, seconds);
        if (!active)
        {
            Away += delta;
            if (Away >= 300) Reset();
            return null;
        }
        Away = 0;
        Session += delta;
        EyeElapsed += delta;
        MovementElapsed += delta;
        if (MovementElapsed >= MovementInterval) return BreakKind.Movement;
        return EyeElapsed >= EyeInterval ? BreakKind.Eyes : null;
    }

    public void Finish(BreakKind kind)
    {
        EyeElapsed = 0;
        if (kind == BreakKind.Movement) { MovementElapsed = 0; Session = 0; }
    }

    public void Reset() => Session = EyeElapsed = MovementElapsed = Away = 0;
}
