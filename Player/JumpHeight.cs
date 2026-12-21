namespace ScheduleI.ModMenu.Player;

internal sealed class JumpHeight
{
    public const float Min = 0.25f, Max = 5f, Step = 0.25f;
    private float original;
    private float? applied, pending;

    public float Multiplier { get; private set; } = 1f;
    public bool Active => Multiplier != 1f || applied.HasValue || pending.HasValue;

    public void Set(float height) =>
        Multiplier = float.IsFinite(height) ? Math.Clamp(MathF.Round(height / Step) * Step, Min, Max) : 1f;

    public void Apply(float current, Action<float> write)
    {
        if (!Active) return;
        if (!applied.HasValue && !pending.HasValue) original = current;
        else if (current != applied && current != pending)
        {
            // Une commande native a repris la main, même pendant une restauration.
            Forget();
            return;
        }

        // JumpRoutine ajoute 5,25 × JumpMultiplier à la vitesse verticale.
        // À gravité constante et au repos, la hauteur varie comme le carré de cette vitesse.
        float target = original * MathF.Sqrt(Multiplier);
        if (!float.IsFinite(target))
        {
            Forget();
            return;
        }
        if (target != current)
        {
            // Si IL2CPP lève une exception, le champ peut contenir l'une ou l'autre valeur.
            pending = target;
            write(target);
        }
        pending = null;
        applied = Multiplier == 1f ? null : target;
    }

    public void Forget()
    {
        Multiplier = 1f;
        applied = pending = null;
    }
}
