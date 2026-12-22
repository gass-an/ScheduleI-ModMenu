using System.Globalization;
using ScheduleI.ModMenu.Player;

namespace ScheduleI.ModMenu.Configuration;

internal static class MovementPreferences
{
    public static void Initialize(string path, MovementSettings settings, Action<string> warn)
    {
        try
        {
            if (File.Exists(path))
            {
                foreach (string line in File.ReadAllLines(path))
                {
                    var pair = line.Split('=', 2);
                    if (pair.Length != 2 || !float.TryParse(pair[1], NumberStyles.Float,
                        CultureInfo.InvariantCulture, out float value) || !float.IsFinite(value)) continue;
                    switch (pair[0])
                    {
                        case "WalkMultiplier": settings.SetWalk(value); break;
                        case "FlightSpeed": settings.SetFlight(value); break;
                        case "JumpMultiplier": settings.SetJump(value); break;
                    }
                }
            }
        }
        catch (Exception ex) { warn("Lecture des préférences de déplacement impossible. " + ex.Message); }

        // S'abonner après la lecture pour éviter de réécrire un fichier partiellement chargé.
        settings.PreferencesChanged += () =>
        {
            try
            {
                string temp = path + ".tmp";
                File.WriteAllLines(temp, new[]
                {
                    FormattableString.Invariant($"WalkMultiplier={settings.WalkMultiplier}"),
                    FormattableString.Invariant($"FlightSpeed={settings.FlightSpeed}"),
                    FormattableString.Invariant($"JumpMultiplier={settings.Jump.Multiplier}")
                });
                File.Move(temp, path, overwrite: true);
            }
            catch (Exception ex) { warn("Préférences de déplacement conservées en mémoire uniquement. " + ex.Message); }
        };
    }
}
