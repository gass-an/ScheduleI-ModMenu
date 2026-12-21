using Il2CppFishNet;
using Il2CppScheduleOne.GameTime;

namespace ScheduleI.ModMenu.World;

internal static class WorldClock
{
    private static TimeManager? clock;
    private static int? selection, pending, previous;
    private static int previousDay;

    public static int Current { get; private set; } = -1;
    public static int Target => selection ?? Current;
    public static int? Previous => previous;
    public static ClockRate Rate { get; private set; } = new();
    public static bool CanEdit { get; private set; }
    public static bool Active => pending.HasValue || Rate.Active;

    public static void Shift(int minutes) => selection = ClockRules.Shift(Target, minutes);
    public static void UseCurrent() => selection = null;

    public static void RequestTime(int time)
    {
        if (CanEdit && ClockRules.IsValid(time)) pending = time;
    }

    public static void Update(bool authorized)
    {
        var current = TimeManager.InstanceExists ? TimeManager.Instance : null;
        if (current == null || !current.IsClientInitialized)
        {
            if (clock is not null) Reset();
            return;
        }
        int timeNow = current.CurrentTime;
        float multiplier = current.TimeSpeedMultiplier;
        bool writable = authorized && current.IsServerInitialized && InstanceFinder.IsHost
            && ClockRules.IsValid(timeNow) && float.IsFinite(multiplier) && multiplier >= 0;
        if (clock != current || (CanEdit && !writable))
        {
            Reset();
            clock = current;
        }

        Current = timeNow;
        if (previousDay != current.ElapsedDays) previous = null;
        CanEdit = writable;
        if (!CanEdit)
        {
            pending = selection = previous = null;
            return;
        }

        Rate.Observe(multiplier);
        if (Rate.Value != multiplier)
        {
            current.SetTimeSpeedMultiplier(Rate.Value);
            Rate.MarkApplied();
        }

        // Même point d'entrée que la commande native. Un seul envoi par clic,
        // après revalidation de l'autorité dans OnUpdate.
        if (pending is not int time) return;
        pending = selection = null;
        if (time == Current || !TimeManager.IsValid24HourTime(time)) return;
        previous = Current;
        previousDay = current.ElapsedDays;
        current.SetTime_Server(time);
        Current = current.CurrentTime;
    }

    public static void Reset()
    {
        Current = -1;
        CanEdit = false;
        selection = pending = previous = null;
        // Conserver l'instance et la valeur initiale si l'appel IL2CPP échoue.
        // À la reprise, revérifier que le multiplicateur nous appartient encore.
        if (Rate.Active && clock != null && clock.IsServerInitialized && InstanceFinder.IsHost
            && Rate.RestoreValue(clock.TimeSpeedMultiplier) is float value)
            clock.SetTimeSpeedMultiplier(value);
        Forget();
    }

    public static void Forget()
    {
        clock = null;
        Rate = new ClockRate();
    }
}
