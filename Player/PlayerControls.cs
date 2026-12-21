using Il2CppScheduleOne;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.Tools;
using Il2CppScheduleOne.UI;
using UnityEngine;
using LocalPlayer = Il2CppScheduleOne.PlayerScripts.Player;

namespace ScheduleI.ModMenu.Player;

internal static class PlayerControls
{
    private const string SpeedLabel = "ScheduleI-ModMenu.Walk";
    private static PlayerMovement? movement;
    private static CharacterController? controller;
    private static FloatStack? speedStack;
    private static float appliedSpeed = 1f;
    private static MovementMode mode;
    private static bool disabledMovement, disabledController;
    private static LocalPlayer? flightOwner;
    private static Vector3 noclipStart, localCenter;

    public static MovementSettings Settings { get; } = new();
    public static bool ExitBlocked { get; private set; }
    public static bool Available => movement is not null;
    public static bool Active => Settings.Modified || speedStack != null || Settings.Jump.Applied
        || mode != MovementMode.Walk;

    public static void Update(LocalPlayer player, bool menuOpen)
    {
        var current = PlayerMovement.InstanceExists ? PlayerMovement.Instance : null;
        if (!player.PlayerLoaded || current == null || current.Player != player || !current.gameObject.activeInHierarchy
            || Riding(current, player) || current.playerRotCoroutine != null
            || current.IsOnLadder || current.IsRagdolled || player.IsRagdolled || player.IsSleeping
            || player.IsUnconscious || player.IsArrested || player.IsTased || player.Health == null
            || !player.Health.IsAlive || current.teleport || !current.CanMove || !OnFoot(player, menuOpen)
            || (Settings.Mode == MovementMode.Noclip && (player.CapCol == null || !player.CapCol.enabled)))
        {
            Suspend();
            return;
        }

        var body = current.Controller;
        var stack = current.MoveSpeedMultiplierStack;
        if (movement != current || controller != body || (flightOwner is not null && flightOwner != player))
            Suspend();
        // N'acquérir que des composants actifs. Si le jeu reprend la main,
        // ne pas tenter de désactiver ses composants en boucle.
        if (body == null || stack == null || current.enabled != (mode == MovementMode.Walk)
            || body.enabled != (mode != MovementMode.Noclip))
        {
            Suspend();
            return;
        }
        movement = current;
        controller = body;
        ApplySpeed(stack);
        ApplyJump();
        if (mode != Settings.Mode)
        {
            StopFlight(forced: false);
            // Teleport termine le déplacement dans PlayerMovement.LateUpdate.
            if (ExitBlocked || current.teleport) return;
            if (Settings.Mode != MovementMode.Walk)
            {
                if (Settings.Mode == MovementMode.Noclip)
                {
                    noclipStart = body.transform.position;
                    localCenter = body.transform.InverseTransformPoint(body.bounds.center);
                }
                flightOwner = player;
                mode = Settings.Mode;
                disabledMovement = true;
                current.enabled = false;
                if (mode == MovementMode.Noclip)
                {
                    disabledController = true;
                    body.enabled = false;
                }
            }
        }
        if (mode == MovementMode.Noclip) WaterProtection.Apply(player.CapCol);
        if (mode != MovementMode.Walk && !menuOpen && CanAcceptInput())
            Move(body);
    }

    private static bool OnFoot(LocalPlayer player, bool menuOpen)
    {
        // L'état natif change notamment en dialogue et pendant les tâches.
        // Le menu F8 enregistre sa propre interface et désactive les entrées.
        if (player.OnFootState == null || !player.OnFootState.IsAcceptingInput
            || !PlayerCamera.InstanceExists) return false;
        var camera = PlayerCamera.Instance;
        return camera != null && !camera.transformOverriden && !camera.FreeCamEnabled
            && camera.ActiveUIElementCount <= (menuOpen ? 1 : 0);
    }

    private static bool Riding(PlayerMovement current, LocalPlayer? player) =>
        current.CurrentVehicle != null || (player != null && (player.IsInVehicle || player.ActiveSkateboard != null));

    private static void ApplySpeed(FloatStack stack)
    {
        if (appliedSpeed == Settings.WalkMultiplier &&
            (speedStack == null || speedStack.Pointer == stack.Pointer)) return;

        RemoveSpeed();
        if (Settings.WalkMultiplier == 1f) return;
        // Appliquer le facteur après les autres effets, sans remplacer leurs entrées.
        speedStack = stack;
        stack.Add(new FloatStack.StackEntry(SpeedLabel, Settings.WalkMultiplier,
            FloatStack.EStackMode.Multiplicative, int.MaxValue));
        appliedSpeed = Settings.WalkMultiplier;
    }

    private static void RemoveSpeed()
    {
        // Conserver la pile si Remove lève une exception. Un second retrait par
        // libellé reste sans effet si l'entrée a déjà disparu.
        if (speedStack != null && movement != null)
            speedStack.Remove(SpeedLabel);
        speedStack = null;
        appliedSpeed = 1f;
    }

    private static void ApplyJump(bool suspended = false)
    {
        // Le champ est statique et survit à la destruction du joueur local.
        if (suspended ? Settings.Jump.Applied : Settings.Jump.Active)
            Settings.Jump.Apply(PlayerMovement.JumpMultiplier,
                static value => PlayerMovement.JumpMultiplier = value, suspended);
    }

    public static bool CanAcceptInput()
    {
        if (!Application.isFocused || !GameInput.InstanceExists || GameInput.IsTyping
            || RebindActionUI.IsRebindingInProgress
            || (PauseMenu.InstanceExists && PauseMenu.Instance.IsPaused)
            || !PlayerCamera.InstanceExists || LocalPlayer.LocalPlayerState == null
            || !LocalPlayer.LocalPlayerState.IsAcceptingInput) return false;

        // HasActiveScreen compte aussi les écrans enregistrés mais masqués (FilterPanel).
        // La caméra et l'état à pied couvrent les interfaces de jeu. Vérifier en plus
        // les fenêtres contextuelles et les écrans qui interceptent la commande Retour.
        var screens = UIScreenManager.InstanceExists ? UIScreenManager.Instance : null;
        if (screens != null && (screens.IsAnyPopupScreenActive() || screens.IsActiveScreenRegisteredForBack()))
            return false;

        var camera = PlayerCamera.Instance;
        var input = GameInput.Instance.PlayerInput;
        return input != null && input.inputIsActive && camera != null && camera.CanLook
            && camera.ActiveUIElementCount == 0 && !camera.FreeCamEnabled && !camera.transformOverriden;
    }

    private static void Move(CharacterController body)
    {
        Vector2 axis = GameInput.MotionAxis;
        var (right, up, forward) = Settings.FlightStep(axis.x, axis.y,
            GameInput.GetButton(GameInput.ButtonCode.Jump),
            GameInput.GetButton(GameInput.ButtonCode.Crouch), Time.deltaTime);
        if (right == 0 && up == 0 && forward == 0) return;

        Transform transform = body.transform;
        Vector3 delta = transform.TransformDirection(new Vector3(right, 0, forward)) + Vector3.up * up;
        if (mode == MovementMode.Noclip)
        {
            transform.position += delta;
            ExitBlocked = false;
        }
        else body.Move(delta);
    }

    private static void StopFlight(bool forced)
    {
        try { RestoreComponents(forced); }
        finally
        {
            // Une sortie refusée dans un obstacle conserve le noclip et sa protection.
            if (forced || !disabledController) WaterProtection.Restore();
        }
    }

    private static void RestoreComponents(bool forced)
    {
        if (!disabledMovement && !disabledController) return;
        var player = flightOwner;
        // La référence Local peut disparaître avant les composants que nous
        // avons désactivés. Restituer seulement les instances acquises.
        if (player != null && movement != null && movement.Player == player)
        {
            try
            {
                // Le jeu reprend le contrôleur pendant le transport, les rotations
                // interpolées et les téléportations. Il le réactive lui-même.
                if (disabledController && controller != null && movement.Controller == controller
                    && !controller.enabled && !Riding(movement, player)
                    && movement.playerRotCoroutine == null && !movement.teleport)
                {
                    if (!RestoreController(player, movement, controller, forced))
                    {
                        Settings.Mode = MovementMode.Noclip;
                        ExitBlocked = true;
                        return;
                    }
                }
                disabledController = false;
            }
            finally
            {
                // Le jeu verrouille CanMove indépendamment du MonoBehaviour.
                // En nettoyage forcé, restituer le mouvement même si la remise
                // en service du contrôleur doit être retentée.
                if (disabledMovement && (forced || !disabledController))
                {
                    if (movement != null && !movement.enabled) movement.enabled = true;
                    disabledMovement = false;
                }
            }
        }
        flightOwner = null;
        disabledMovement = disabledController = ExitBlocked = false;
        mode = MovementMode.Walk;
    }

    private static bool RestoreController(LocalPlayer player, PlayerMovement current,
        CharacterController body, bool forced)
    {
        bool release = forced;
        try
        {
            bool canRelocate = LocalPlayer.Local == player && player.IsOwner && player.IsClientInitialized
                && player.IsServerInitialized && PlayerMovement.InstanceExists && PlayerMovement.Instance == current
                && !player.IsSleeping && !player.IsArrested
                && !player.IsRagdolled && !current.IsRagdolled && !player.IsUnconscious
                && player.Health != null && player.Health.IsAlive && current.gameObject.activeInHierarchy;
            release = !canRelocate || TryExitNoclip(current, body, forced) || forced;
            return release;
        }
        finally
        {
            // Une erreur de requête physique ne doit pas laisser le joueur sans
            // collisions après une déconnexion ou une révocation de l'accord.
            if (release && body != null && !body.enabled) body.enabled = true;
        }
    }

    private static bool TryExitNoclip(PlayerMovement current, CharacterController body, bool forced)
    {
        Transform transform = body.transform;
        Vector3 center = transform.TransformPoint(localCenter);
        Vector3 scale = transform.lossyScale;
        var capsule = ExitCapsule.Create(body.radius, body.height, body.skinWidth, scale.x, scale.y, scale.z);
        Vector3 bottom = center + transform.up * capsule.Bottom;
        Vector3 top = center + transform.up * capsule.Top;
        if (Clear(Vector3.zero)) return true;
        Vector3 destination = noclipStart;
        if (!Clear(destination - transform.position))
        {
            if (!forced) return false;
            // Lors d'un arrêt imposé, essayer aussi juste au-dessus du départ.
            // Si cette position est occupée, ne pas téléporter à l'aveugle.
            destination += Vector3.up * (body.height * Math.Abs(scale.y));
            if (!Clear(destination - transform.position)) return false;
        }

        // Le point enregistré est celui du contrôleur, sans alignement des pieds.
        // L'appel local réactive le contrôleur et programme le second passage natif.
        current.Teleport(destination, false);
        return true;

        bool Clear(Vector3 offset)
        {
            // GroundDetectionMask exclut notamment PlayerBlocker. Respecter la
            // matrice de collision du joueur et exclure ses propres colliders.
            var hits = Physics.OverlapCapsule(bottom + offset, top + offset, capsule.Radius,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
                if (hit != null && !hit.transform.IsChildOf(transform)
                    && !Physics.GetIgnoreLayerCollision(body.gameObject.layer, hit.gameObject.layer))
                    return false;
            return true;
        }
    }

    public static void Reset()
    {
        Settings.Reset();
        Suspend();
    }

    public static void Suspend()
    {
        // Les réglages appartiennent à la session. Seuls les effets et les
        // références au personnage sont libérés lors d'une interruption.
        if (movement is null && !Settings.Jump.Applied && speedStack == null) return;
        try { StopFlight(forced: true); }
        finally
        {
            try { RemoveSpeed(); }
            finally { ApplyJump(suspended: true); }
        }
        Forget();
    }

    public static void Forget()
    {
        WaterProtection.Forget();
        Settings.Jump.Forget();
        flightOwner = null;
        movement = null;
        controller = null;
        speedStack = null;
        appliedSpeed = 1f;
        disabledMovement = disabledController = ExitBlocked = false;
        mode = MovementMode.Walk;
    }
}
