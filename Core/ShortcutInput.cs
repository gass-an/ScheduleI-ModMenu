using Il2CppScheduleOne;
using Il2CppScheduleOne.DevUtilities;
using ScheduleI.ModMenu.Configuration;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ScheduleI.ModMenu.Core;

internal static class ShortcutInput
{
    private static readonly string[] MouseButtons = { "MouseLeft", "MouseRight", "MouseMiddle", "MouseBack", "MouseForward" };
    private static readonly ShortcutBindings Bindings = new(Enum.GetValues<Key>()
        .Where(key => key is not (Key.None or Key.IMESelected)).Select(key => key.ToString()).Concat(MouseButtons));
    private static readonly Dictionary<string, ButtonControl> controls = new();
    private static Keyboard? keyboard;
    private static Mouse? mouse;
    private static string path = "";
    private static Action<string>? warn;
    private static bool failed;

    public static GameplayAction? Capturing => Bindings.Capturing;
    public static GameplayAction? Conflict { get; private set; }
    public static string? Message { get; private set; }
    public static bool BlockMenuClick => Bindings.BlockMenuClick(Time.frameCount);
    public static bool MenuUsesLeftClick => Bindings[GameplayAction.ToggleMenu] == "MouseLeft";

    public static void Initialize(string directory, Action<string> warning)
    {
        path = Path.Combine(directory, ModSettings.ShortcutsFile);
        warn = warning;
        try { Bindings.Load(path); }
        catch (Exception ex) { Report("Lecture des raccourcis impossible.", ex); }
    }

    public static string? Label(GameplayAction action)
    {
        string? id = Bindings[action];
        return id switch
        {
            null => null,
            "MouseLeft" => "Clic gauche",
            "MouseRight" => "Clic droit",
            "MouseMiddle" => "Clic molette",
            "MouseBack" => "Souris arrière",
            "MouseForward" => "Souris avant",
            _ => controls.GetValueOrDefault(id)?.displayName ?? id
        };
    }

    public static void BeginCapture(GameplayAction action)
    {
        failed = false;
        Conflict = null;
        Message = null;
        Bindings.BeginCapture(action, Time.frameCount);
    }

    public static void CancelCapture() => Bindings.CancelCapture();

    public static void Remove(GameplayAction action)
    {
        Bindings.Remove(action);
        Conflict = null;
        Message = "Association supprimée.";
        Save();
    }

    public static GameplayAction? Update(bool menuOpen)
    {
        if (failed || (!Capturing.HasValue && (Bindings.Empty
            || (menuOpen && Bindings[GameplayAction.ToggleMenu] == null)))) return null;
        try
        {
            bool focused = Application.isFocused;
            if (focused) RefreshDevices();
            var action = Bindings.Poll(menuOpen, focused, Time.frameCount,
                static id => controls.GetValueOrDefault(id)?.wasPressedThisFrame == true,
                static (id, conflict) => OnCapture(id, conflict));
            if (action == GameplayAction.ToggleMenu && !menuOpen
                && (!GameInput.InstanceExists || GameInput.IsTyping || RebindActionUI.IsRebindingInProgress))
                return null;
            return action;
        }
        catch (Exception ex)
        {
            failed = true;
            CancelCapture();
            Report("Lecture des touches suspendue. Réessayez une association.", ex);
            return null;
        }
    }

    private static void RefreshDevices()
    {
        var keys = Keyboard.current;
        var pointer = Mouse.current;
        if (keys?.Pointer == keyboard?.Pointer && pointer?.Pointer == mouse?.Pointer) return;
        controls.Clear();
        if (keys != null)
        {
            var all = keys.allKeys;
            for (int i = 0; i < all.Count; i++)
            {
                var key = all[i];
                if (key != null && key.keyCode is not (Key.None or Key.IMESelected))
                    controls[key.keyCode.ToString()] = key;
            }
        }
        if (pointer != null)
        {
            controls[MouseButtons[0]] = pointer.leftButton;
            controls[MouseButtons[1]] = pointer.rightButton;
            controls[MouseButtons[2]] = pointer.middleButton;
            controls[MouseButtons[3]] = pointer.backButton;
            controls[MouseButtons[4]] = pointer.forwardButton;
        }
        keyboard = keys;
        mouse = pointer;
    }

    private static void OnCapture(string id, GameplayAction? conflict)
    {
        Conflict = conflict;
        if (conflict.HasValue) return;
        Message = "Association enregistrée.";
        try
        {
            if (GameUses(controls[id])) Message = "Attention, cette commande est aussi utilisée par le jeu.";
        }
        catch (Exception ex) { Report("Conflits avec le jeu non vérifiés.", ex); }
        Save();
    }

    // Les chemins effectifs comprennent les réaffectations faites dans les options du jeu.
    private static bool GameUses(ButtonControl button)
    {
        var maps = GameInput.Instance.PlayerInput.actions.actionMaps;
        for (int i = 0; i < maps.Count; i++)
        {
            var bindings = maps[i].bindings;
            for (int j = 0; j < bindings.Count; j++)
            {
                var binding = bindings[j];
                string? path = binding.effectivePath;
                if (!binding.isComposite && !string.IsNullOrEmpty(path)
                    && InputControlPath.Matches(path, button)) return true;
            }
        }
        return false;
    }

    private static void Save()
    {
        try { Bindings.Save(path); }
        catch (Exception ex) { Report("Raccourcis modifiés en mémoire uniquement. Écriture impossible.", ex); }
    }

    private static void Report(string message, Exception ex)
    {
        Message = message;
        warn?.Invoke(message + " " + ex.Message);
    }
}
