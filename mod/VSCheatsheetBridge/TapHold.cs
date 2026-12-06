namespace VSCheatsheetBridge;

/// <summary>
/// Tells a tap from a hold on one key, so a single key (e.g. on a Steam Deck back button) can both
/// step through a menu and press a button. Feed it the key's state every few milliseconds.
/// </summary>
internal sealed class TapHold
{
    public enum Action { None, Tap, Hold }

    private readonly double _holdMs;
    private bool _down, _held;
    private double _pressedAt;

    public TapHold(double holdMs) => _holdMs = holdMs;

    /// <summary>
    /// Tap: the key went up before the hold time. Hold: the key has been down for the hold time
    /// (once per press, only if `holdAllowed`; the release after it is no tap).
    /// </summary>
    public Action Step(bool down, double now, bool holdAllowed)
    {
        Action action = Action.None;
        if (down && !_down)
        {
            _pressedAt = now;
            _held = false;
        }
        else if (down && holdAllowed && !_held && now - _pressedAt >= _holdMs)
        {
            _held = true;
            action = Action.Hold;
        }
        else if (!down && _down && !_held)
        {
            action = Action.Tap;
        }
        _down = down;
        return action;
    }
}
