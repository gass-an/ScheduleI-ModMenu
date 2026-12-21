using Il2CppFishNet;
using Il2CppFishNet.Connection;
using Il2CppScheduleOne.Persistence;
using ScheduleI.ModMenu.Player;
using ScheduleI.ModMenu.World;
using LocalPlayer = Il2CppScheduleOne.PlayerScripts.Player;

namespace ScheduleI.ModMenu.Core;

internal static class GameplaySession
{
    private static LocalPlayer? owner;
    private static bool failed;
    private static Action<string>? warn;
    private static readonly List<(int Id, NetworkConnection Connection)> roster = new();
    private const int MaxRestoreAttempts = 3;
    private static int attemptsLeft;

    public static SessionAccess Access { get; } = new();
    public static string Status => failed ? "Réglages indisponibles. Consultez le journal."
        : owner is null ? "En attente du joueur local."
        : !Access.CanEdit ? "Modifications réservées à l’hôte."
        : "Partie solo";

    public static void Initialize(Action<string> warning) => warn = warning;

    public static void Run(GameplayAction action) =>
        GameplayActions.Run(action, Access, PlayerControls.Available ? PlayerControls.Settings : null,
            WorldClock.CanEdit ? WorldClock.Rate : null);

    public static void Update(bool showControls, bool menuOpen, bool menuFailed, GameplayAction? shortcut)
    {
        // Le nettoyage doit pouvoir aboutir même si le menu est fermé ou suspendu.
        if (attemptsLeft > 0)
        {
            Restore();
            return;
        }
        bool requested = showControls || shortcut.HasValue;
        if (failed || (owner is null && !requested)) return;
        try
        {
            var player = LocalPlayer.Local;
            if (player == null || !player.IsClientInitialized || !player.IsOwner
                || !LoadManager.InstanceExists || LoadManager.Instance.IsLoading
                || !LoadManager.Instance.IsGameLoaded || menuFailed
                || (owner is not null && owner != player))
            {
                if (owner is not null) End();
                return;
            }

            owner = player;
            // Sans réglage actif, il suffit de surveiller la déconnexion.
            if (!requested && !PlayerControls.Active && !WorldClock.Active) return;

            UpdateAccess(player);
            if (!Access.CanEdit) PlayerControls.Reset();
            else if (requested || PlayerControls.Active) PlayerControls.Update(player, menuOpen);
            if (requested || WorldClock.Active) WorldClock.Update(Access.CanEdit && !player.IsSleeping);

            // Comme les clics IMGUI, le raccourci ne modifie que les réglages.
            // Leur application repasse par la vérification des participants à la frame suivante.
            if (!menuOpen && shortcut is GameplayAction action && PlayerControls.CanAcceptInput())
                Run(action);
        }
        catch (Exception ex)
        {
            End();
            failed = true;
            warn?.Invoke("Réglages Joueur et Monde suspendus pour cette scène : " + ex);
        }
    }

    private static void UpdateAccess(LocalPlayer player)
    {
        var clients = player.IsServerInitialized && InstanceFinder.IsHost
            ? player.ServerManager.Clients : null;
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
        owner = null;
        failed = false;
        roster.Clear();
        Access.Update(0, false);
        if (attemptsLeft == 0) attemptsLeft = MaxRestoreAttempts;
        Restore();
        // Il n'y aura plus de OnUpdate après le déchargement du mod.
        while (shutdown && attemptsLeft > 0) Restore();
    }

    private static void Restore()
    {
        attemptsLeft--;
        bool error = false;
        try { PlayerControls.Reset(); }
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
