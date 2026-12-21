using Il2CppScheduleOne;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using LocalPlayer = Il2CppScheduleOne.PlayerScripts.Player;

namespace ScheduleI.ModMenu.Player;

// Garde uniquement les commandes du joueur local pendant que le menu est ouvert.
internal static class LocalInputGuard
{
    private const string UiName = "ScheduleI-ModMenu";
    private static Action<string>? warn;
    private static LocalPlayer? owner;
    private static PlayerCamera? camera;
    private static PlayerInput? input;
    private static readonly List<(InputActionReference Reference, InputAction Action)> suspended = new();
    private static string? actionMapName;
    private static bool registered, inputDeactivated, mouseFreed, lookChanged;
    private static bool previousCanLook, mouseWasLocked;

    public static void Initialize(Action<string> warning) => warn = warning;

    public static bool TryAcquire()
    {
        if (owner != null) return IsCurrent();
        if (LocalPlayer.Local == null || !PlayerCamera.InstanceExists || !GameInput.InstanceExists)
            return false;

        PlayerCamera currentCamera = PlayerCamera.Instance;
        PlayerInput? currentInput = GameInput.Instance.PlayerInput;
        if (currentCamera == null || currentInput == null) return false;

        owner = LocalPlayer.Local;
        camera = currentCamera;
        input = currentInput;
        previousCanLook = currentCamera.CanLook;
        mouseWasLocked = Cursor.lockState == CursorLockMode.Locked;
        actionMapName = currentInput.currentActionMap?.name;
        try
        {
            registered = true;
            currentCamera.AddActiveUIElement(UiName);
            if (currentInput.inputIsActive)
            {
                inputDeactivated = true;
                currentInput.DeactivateInput();
            }
            Attempt(SuspendEscape, "protection de la touche Échap");
            lookChanged = true;
            currentCamera.SetCanLook(false);
            mouseFreed = true;
            currentCamera.FreeMouse(true);
            return true;
        }
        catch (Exception ex)
        {
            Release();
            Report("Contrôles du menu indisponibles : " + ex.Message);
            return false;
        }
    }

    private static void SuspendEscape()
    {
        // DeactivateInput ne désactive que la carte courante. Les trois gestionnaires
        // consultent aussi des références d'action qui peuvent rester actives.
        var escape = Keyboard.current?.escapeKey;
        if (escape == null) return;
        if (PauseMenu.InstanceExists) Suspend(PauseMenu.Instance.TogglePauseAction);
        Suspend(GameInput.Instance.PrimaryExitAction);
        Suspend(GameInput.Instance.SecondaryExitAction);
        if (UIScreenManager.InstanceExists && UIScreenManager.Instance.HasActiveScreen)
        {
            Suspend(UIScreenManager.Instance.escapeInputAction);
            Suspend(UIScreenManager.Instance.backInputAction);
        }

        void Suspend(InputActionReference? reference)
        {
            if (reference == null) return;
            var action = reference.action;
            if (action == null || !action.enabled
                || InputActionRebindingExtensions.GetBindingIndexForControl(action, escape) < 0) return;
            suspended.Add((reference, action));
            action.Disable();
        }
    }

    public static bool IsCurrent()
    {
        return owner != null && LocalPlayer.Local == owner && owner.IsClientInitialized && owner.IsOwner
            && PlayerCamera.InstanceExists && PlayerCamera.Instance == camera
            && GameInput.InstanceExists && GameInput.Instance.PlayerInput == input;
    }

    public static void Release()
    {
        PlayerCamera? oldCamera = camera;
        PlayerInput? oldInput = input;
        bool wasRegistered = registered, wasInputDeactivated = inputDeactivated;
        bool wasMouseFreed = mouseFreed, wasLookChanged = lookChanged;
        bool canLook = previousCanLook, wasLocked = mouseWasLocked;
        string? originalMapName = actionMapName;

        owner = null;
        camera = null;
        input = null;
        actionMapName = null;
        registered = inputDeactivated = mouseFreed = lookChanged = false;

        bool cameraIsCurrent = false, inputIsCurrent = false;
        Attempt(() => cameraIsCurrent = oldCamera != null && PlayerCamera.InstanceExists
            && PlayerCamera.Instance == oldCamera, "vérification de la caméra");
        Attempt(() => inputIsCurrent = oldInput != null && GameInput.InstanceExists
            && GameInput.Instance.PlayerInput == oldInput, "vérification des commandes");

        // Une scène peut avoir détruit les anciennes instances : ne pas toucher aux nouvelles.
        if (cameraIsCurrent)
        {
            if (wasRegistered)
                Attempt(() => oldCamera!.RemoveActiveUIElement(UiName), "retrait de l'interface");
            int activeUiCount = -1;
            Attempt(() => activeUiCount = oldCamera!.ActiveUIElementCount, "lecture des interfaces actives");
            if (activeUiCount == 0)
            {
                if (wasLookChanged)
                    Attempt(() => oldCamera!.SetCanLook(canLook), "restauration de la caméra");
                if (wasMouseFreed && wasLocked)
                    Attempt(() => oldCamera!.LockMouse(true), "capture du curseur");
            }
        }
        if (inputIsCurrent && wasInputDeactivated)
        {
            Attempt(() =>
            {
                if (!oldInput!.inputIsActive && oldInput.currentActionMap?.name == originalMapName)
                    oldInput.ActivateInput();
            }, "restauration des commandes");
        }
        foreach (var (reference, action) in suspended)
            Attempt(() =>
            {
                if (reference != null && reference.action?.Pointer == action.Pointer && !action.enabled)
                    action.Enable();
            }, "restauration de la touche Échap");
        suspended.Clear();
    }

    private static void Attempt(Action action, string step)
    {
        try { action(); }
        catch (Exception ex) { Report("Menu : échec de " + step + " : " + ex.Message); }
    }

    private static void Report(string message)
    {
        // La restitution des commandes doit continuer même si le journal est indisponible.
        try { warn?.Invoke(message); }
        catch { }
    }
}
