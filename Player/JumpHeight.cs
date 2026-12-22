namespace ScheduleI.ModMenu.Player;

internal sealed class JumpHeight
{
    public const float Min = 0.25f, Max = 5f, Step = 0.25f;
    private float original;
    private float? applied, pending;

    public float Multiplier { get; private set; } = 1f;
    public bool Applied => applied.HasValue || pending.HasValue;
    public bool Active => Multiplier != 1f || Applied;

    public void Set(float height) =>
        Multiplier = float.IsFinite(height) ? Math.Clamp(MathF.Round(height / Step) * Step, Min, Max) : 1f;

    public void Apply(float current, Action<float> write, bool suspended = false)
    {
        if (!Applied || (current != applied && current != pending))
        {
            // Le jeu a pu changer la base pendant une interaction. Ne jamais
            // restaurer l'ancienne valeur par-dessus celle du nouveau personnage.
            Forget();
            if (suspended || Multiplier == 1f) return;
            original = current;
        }

        // JumpRoutine ajoute 5,25 × JumpMultiplier à la vitesse verticale.
        // À gravité constante et au repos, la hauteur varie comme le carré de cette vitesse.
        float target = suspended ? original : original * MathF.Sqrt(Multiplier);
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
        applied = target == original ? null : target;
    }

    public void Forget() => applied = pending = null;
}
