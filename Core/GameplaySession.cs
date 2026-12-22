using Il2CppFishNet;
using Il2CppFishNet.Connection;
using Il2CppScheduleOne.Persistence;
using ScheduleI.ModMenu.Casino.Slots;
using ScheduleI.ModMenu.Configuration;
using ScheduleI.ModMenu.Player;
using ScheduleI.ModMenu.World;
using LocalPlayer = Il2CppScheduleOne.PlayerScripts.Player;

namespace ScheduleI.ModMenu.Core;

internal static class GameplaySession
{
    private static NetworkConnection? session;
    private static bool playerReady;
    private static bool failed;
    private static Action<string>? warn;
    private static readonly List<(int Id, NetworkConnection Connection)> roster = new();
    private const int MaxRestoreAttempts = 3;
    private static int attemptsLeft, consecutiveFailures;

    public static SessionAccess Access { get; } = new();
    public static bool CanSetCasinoMode => playerReady && !failed && Access.CanEdit;
    public static string Status => failed ? "Réglages indisponibles. Consultez le journal."
        : !playerReady ? "En attente du joueur local."
        : !Access.CanEdit ? "Modifications réservées à l’hôte."
        : "Partie solo";

    public static void Initialize(string directory, Action<string> warning)
    {
        warn = warning;
        MovementPreferences.Initialize(Path.Combine(directory, ModSettings.MovementFile),
            PlayerControls.Settings, warning);
    }

    public static void Run(GameplayAction action)
    {
        if (!Access.CanEdit) return;
        if (CasinoModes.SelectMode(CasinoModes.CurrentMode, action) is CasinoModes.Mode mode)
        {
            if (CanSetCasinoMode) CasinoModes.SetMode(mode);
            return;
        }
        GameplayActions.Run(action, Access,
            PlayerControls.Available || action == GameplayAction.ResetPlayer ? PlayerControls.Settings : null,
            WorldClock.CanEdit ? WorldClock.Rate : null);
    }

    public static void Update(bool showControls, bool showWorld, bool menuOpen, bool menuFailed, GameplayAction? shortcut)
    {
        // Le nettoyage doit pouvoir aboutir même si le menu est fermé ou suspendu.
        if (attemptsLeft > 0)
        {
            Restore();
            return;
        }
        bool requested = showControls || shortcut.HasValue || WorldWeather.Requested;
        // Les préférences doivent s'appliquer même si F8 n'a jamais été utilisé.
        if (failed || (session is null && !requested && !PlayerControls.Active)) return;
        try
        {
            // Avant le chargement, InstanceFinder peut journaliser l'absence de
            // NetworkManager à chaque appel. Une connexion connue reste surveillée.
            if (session is null && (!LoadManager.InstanceExists || !LoadManager.Instance.IsGameLoaded
                || LoadManager.Instance.IsLoading || LocalPlayer.Local == null)) return;

            // Une réapparition peut remplacer Player.Local sans changer la
            // connexion FishNet. Une reconnexion doit toujours repartir à zéro.
            var client = InstanceFinder.IsClient ? InstanceFinder.ClientManager : null;
            var connection = client != null ? client.Connection : null;
            if (connection is null || !connection.IsActive
                || (session is not null && session.Pointer != connection.Pointer))
            {
                if (session is not null) End();
                return;
            }
            session = connection;
            // Sans réglage actif, il suffit de surveiller la déconnexion.
            if (!requested && !PlayerControls.Active && !WorldClock.Active
                && CasinoModes.CurrentMode == CasinoModes.Mode.Normal) return;

            // Surveiller le groupe y compris entre la mort et la réapparition.
            bool host = InstanceFinder.IsHost;
            UpdateAccess(host);
            if (!Access.CanEdit)
            {
                if (CasinoModes.CurrentMode != CasinoModes.Mode.Normal) CasinoModes.SetMode(CasinoModes.Mode.Normal);
                PlayerControls.Settings.Mode = MovementMode.Walk;
                PlayerControls.Suspend();
            }
            var player = LocalPlayer.Local;
            if (menuFailed || player == null || !player.IsClientInitialized || !player.IsOwner
                || (host && !player.IsServerInitialized) || !LoadManager.InstanceExists
                || LoadManager.Instance.IsLoading || !LoadManager.Instance.IsGameLoaded)
            {
                playerReady = false;
                PlayerControls.Suspend();
                WorldWeather.Reset();
                if (WorldClock.CanEdit || WorldClock.Active) WorldClock.Reset();
                return;
            }
            playerReady = true;
            if (Access.CanEdit && (requested || PlayerControls.Active)) PlayerControls.Update(player, menuOpen);
            if (requested || WorldClock.Active) WorldClock.Update(Access.CanEdit && !player.IsSleeping);
            if (showWorld || WorldWeather.Requested)
                WorldWeather.Update(Access.CanEdit && !player.IsSleeping, warn);

            // Seul le raccourci du menu échappe à la vérification des participants.
            // ModMenuPanel l'a déjà consommé avant ce point.
            if (!menuOpen && shortcut is GameplayAction action && PlayerControls.CanAcceptInput())
                Run(action);
            consecutiveFailures = 0;
        }
        catch (Exception ex)
        {
            // Une exception pendant le remplacement du personnage ne prouve
            // pas une déconnexion. Libérer les effets, puis revérifier l'accès.
            playerReady = false;
            failed = ++consecutiveFailures >= MaxRestoreAttempts;
            attemptsLeft = MaxRestoreAttempts;
            Restore();
            warn?.Invoke((failed ? "Réglages suspendus pour cette scène : "
                : "Interruption temporaire des réglages : ") + ex);
        }
    }

    private static void UpdateAccess(bool host)
    {
        var clients = host ? InstanceFinder.ServerManager.Clients : null;
        int count = clients?.Count ?? 0;
        if (clients == null || count <= 1)
        {
            roster.Clear();
            Access.Update(count, false);
            return;
        }

        // FishNet crée une nouvelle connexion même s'il réutilise le même ClientId.
        // Conserver les références de session évite de confondre deux instances.
        bool same = roster.Count == count;
        foreach (var (id, connection) in roster)
        {
            if (!clients.TryGetValue(id, out var live) || live is null || live.Pointer != connection.Pointer)
            {
                same = false;
                break;
            }
        }
        Access.Update(count, same);
        if (same) return;

        roster.Clear();
        var entries = clients.GetEnumerator();
        try
        {
            while (entries.MoveNext())
            {
                var pair = entries.Current;
                roster.Add((pair.Key, pair.Value));
            }
        }
        finally { entries.Dispose(); }
    }

    public static void End(bool shutdown = false)
    {
        session = null;
        playerReady = false;
        failed = false;
        consecutiveFailures = 0;
        roster.Clear();
        Access.Update(0, false);
        PlayerControls.Settings.Mode = MovementMode.Walk;
        if (attemptsLeft == 0) attemptsLeft = MaxRestoreAttempts;
        Restore();
        // Il n'y aura plus de OnUpdate après le déchargement du mod.
        while (shutdown && attemptsLeft > 0) Restore();
    }

    private static void Restore()
    {
        attemptsLeft--;
        CasinoModes.Reset();
        WorldWeather.Reset();
        bool error = false;
        try { PlayerControls.Suspend(); }
        catch (Exception ex)
        {
            error = true;
            warn?.Invoke($"Restauration du joueur, essais restants {attemptsLeft} : {ex}");
        }
        try { WorldClock.Reset(); }
        catch (Exception ex)
        {
            error = true;
            warn?.Invoke($"Restauration de l’horloge, essais restants {attemptsLeft} : {ex}");
        }
        if (!error) attemptsLeft = 0;
        else if (attemptsLeft == 0)
        {
            PlayerControls.Forget();
            WorldClock.Forget();
            failed = true;
        }
    }
}
