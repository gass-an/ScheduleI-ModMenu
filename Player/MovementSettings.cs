namespace ScheduleI.ModMenu.Player;

internal enum MovementMode { Walk, Fly, Noclip }

internal sealed class MovementSettings
{
    public const float MinWalk = 0.25f, MaxWalk = 5f, WalkStep = 0.25f;
    public const float MinFlight = 1f, MaxFlight = 30f, DefaultFlight = 8f, FlightStepSize = 1f;
    public MovementMode Mode { get; set; }
    public float WalkMultiplier { get; private set; } = 1f;
    public float FlightSpeed { get; private set; } = DefaultFlight;
    public JumpHeight Jump { get; } = new();
    public bool Modified => Mode != MovementMode.Walk || WalkMultiplier != 1f
        || FlightSpeed != DefaultFlight || Jump.Multiplier != 1f;

    public void SetWalk(float value) =>
        WalkMultiplier = float.IsFinite(value) ? Math.Clamp(value, MinWalk, MaxWalk) : 1f;

    public void SetFlight(float value) =>
        FlightSpeed = float.IsFinite(value) ? Math.Clamp(value, MinFlight, MaxFlight) : DefaultFlight;

    public void Reset()
    {
        Mode = MovementMode.Walk;
        WalkMultiplier = 1f;
        FlightSpeed = DefaultFlight;
        Jump.Set(1f);
    }

    // Préserve l'amplitude du stick et limite la vitesse sur les diagonales, montée comprise.
    public (float right, float up, float forward) FlightStep(float x, float y, bool jump, bool crouch, float seconds)
    {
        if (Mode == MovementMode.Walk || !float.IsFinite(x) || !float.IsFinite(y)
            || !float.IsFinite(seconds) || seconds <= 0) return default;
        int vertical = (jump ? 1 : 0) - (crouch ? 1 : 0);
        float length = MathF.Sqrt(x * x + y * y + vertical * vertical);
        float scale = FlightSpeed * seconds / Math.Max(1f, length);
        return (x * scale, vertical * scale, y * scale);
    }
}
