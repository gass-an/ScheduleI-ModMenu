namespace ScheduleI.ModMenu.World;

internal static class ClockRules
{
    private const int MinutesPerDay = 24 * 60;

    public static bool IsValid(int hhmm) => hhmm is >= 0 and <= 2359 && hhmm % 100 < 60;

    // Plage traitée spécialement par TimeManager.ShouldMinutePass hors tutoriel.
    public static bool IsEndOfNight(int hhmm) => hhmm is >= 400 and <= 600 && IsValid(hhmm);

    public static string Format(int hhmm) =>
        IsValid(hhmm) ? $"{hhmm / 100:00}:{hhmm % 100:00}" : "--:--";

    public static int Shift(int hhmm, int minutes)
    {
        if (!IsValid(hhmm)) throw new ArgumentOutOfRangeException(nameof(hhmm));
        int total = hhmm / 100 * 60 + hhmm % 100;
        total = (total + minutes % MinutesPerDay + MinutesPerDay) % MinutesPerDay;
        return total / 60 * 100 + total % 60;
    }
}
