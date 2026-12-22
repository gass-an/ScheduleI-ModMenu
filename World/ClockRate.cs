namespace ScheduleI.ModMenu.World;

internal sealed class ClockRate
{
    public const float Min = 0.25f, Max = 4f, Step = 0.25f;
    private float original = 1f, applied = 1f;

    public float Speed { get; private set; } = 1f;
    public bool Frozen { get; private set; }
    public float Value => Frozen ? 0f : Speed;
    public bool Active => applied != original || Value != applied;

    public void SetSpeed(float value)
    {
        if (float.IsFinite(value)) Speed = Math.Clamp(value, Min, Max);
    }

    public void ToggleFreeze() => Frozen = !Frozen;

    public void Reset()
    {
        Speed = original > 0 ? original : 1f;
        Frozen = original == 0;
    }

    // Une modification extérieure devient la nouvelle référence. Ne pas lutter
    // contre le jeu en réécrivant le multiplicateur à chaque frame.
    public void Observe(float current)
    {
        if (current == applied) return;
        original = applied = current;
        Reset();
    }

    public void MarkApplied() => applied = Value;

    public float? RestoreValue(float current) =>
        current == applied && applied != original ? original : null;
}
