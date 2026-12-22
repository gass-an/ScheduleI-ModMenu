using Il2CppFishNet;
using Il2CppScheduleOne.GameTime;
using Il2CppScheduleOne.Weather;
using UnityEngine;

namespace ScheduleI.ModMenu.World;

internal static class WorldWeather
{
    private const float RefreshSeconds = 0.5f;
    private static EnvironmentManager? manager;
    private static float nextRead;
    private static bool reported;
    private static bool restoreNatural;
    private static string? pending;

    public static string Current { get; private set; } = "En attente";
    public static WeatherSelection? Selection { get; private set; }
    public static bool CanEdit { get; private set; }
    public static bool CanRestoreNatural { get; private set; }
    public static bool Requested => pending != null || restoreNatural;

    public static void Request(bool natural)
    {
        if (!CanEdit || (natural && !CanRestoreNatural)) return;
        restoreNatural = natural;
        pending = natural ? null : Selection?.Selected;
    }

    public static void Update(bool authorized, Action<string>? warn)
    {
        // Une requête IMGUI est consommée une seule fois, même si l'hôte perd la main.
        string? requestedId = pending;
        bool natural = restoreNatural;
        pending = null;
        restoreNatural = false;
        try
        {
            var current = EnvironmentManager.InstanceExists ? EnvironmentManager.Instance : null;
            if (current == null || !current.IsClientInitialized || !TimeManager.InstanceExists)
            {
                Reset();
                return;
            }
            if (manager != current)
            {
                Reset();
                manager = current;
                requestedId = null;
                natural = false;
            }
            bool writable = authorized && InstanceFinder.IsHost && current.IsServerInitialized;
            if (!writable) CanEdit = CanRestoreNatural = false;
            if (requestedId == null && !natural && Time.unscaledTime < nextRead) return;
            nextRead = Time.unscaledTime + RefreshSeconds;
            CanEdit = CanRestoreNatural = false;
            Current = "En attente des volumes météo";
            if (!Ready(current)) return;

            current.GetCurrentWeather(out string active, out string neighbour, out float blend);
            Current = WeatherSelection.Describe(active, neighbour, blend);
            if (writable)
            {
                bool daily = current._dailyWeatherSequences is { Count: > 0 };
                if (natural || requestedId != null)
                {
                    // Le serveur recrée les volumes et diffuse les profils. Le cycle
                    // quotidien reste actif, sans réimposer le choix après le sommeil.
                    Selection = null;
                    if (natural && daily) current.SetRandomWeatherSequence();
                    else if (requestedId != null && requestedId != current._currentWeatherSequence?.Id
                        && Sequences(current).Contains(requestedId))
                        current.SetWeatherSequence(requestedId);
                }
                else
                {
                    if (Selection == null || Selection.Count == 0)
                        Selection = new WeatherSelection(Sequences(current), current._currentWeatherSequence?.Id);
                    CanEdit = Selection.Count > 0;
                    CanRestoreNatural = daily && CanEdit;
                }
            }
            reported = false;
        }
        catch (Exception ex)
        {
            // Un problème de météo ne doit pas suspendre les déplacements ou l'horloge.
            CanEdit = CanRestoreNatural = false;
            Current = "Météo indisponible";
            if (!reported) warn?.Invoke("Météo indisponible. " + ex.Message);
            reported = true;
        }
    }

    private static IEnumerable<string> Sequences(EnvironmentManager current)
    {
        var sequences = current.WeatherSequences;
        if (sequences == null) yield break;
        for (int i = 0; i < sequences.Count; i++)
        {
            var sequence = sequences[i];
            if (sequence != null && sequence.WeatherProfiles is { Count: > 0 })
                yield return sequence.Id;
        }
    }

    private static bool Ready(EnvironmentManager current)
    {
        // GetCurrentWeather indexe la SyncList directement. SetWeatherSequence
        // parcourt tous les volumes, qui peuvent arriver séparément sur un client.
        var volumes = current._activeWeatherVolumes;
        if (volumes == null || !current.HasActiveWeatherVolumes()) return false;
        int count = volumes.Count;
        if (count != current._weatherVolumeCount || (uint)current._targetWeatherVolumeIndex >= count
            || (current._hasWeatherVolumeNeighbour && (uint)current._neighbourWeatherVolumeIndex >= count))
            return false;
        for (int i = 0; i < count; i++)
        {
            var volume = volumes[i];
            if (volume == null || volume.WeatherProfile == null) return false;
        }
        return true;
    }

    public static void Reset()
    {
        manager = null;
        pending = null;
        restoreNatural = CanEdit = CanRestoreNatural = reported = false;
        Selection = null;
        Current = "En attente";
        nextRead = 0;
    }
}
