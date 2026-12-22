using ScheduleI.ModMenu.Core;

namespace ScheduleI.ModMenu.Configuration;

internal sealed class ShortcutBindings
{
    private readonly Dictionary<GameplayAction, string> bindings = new();
    private readonly HashSet<string> supported;
    private int captureFrame, consumedFrame = -1;

    public ShortcutBindings(IEnumerable<string> buttons)
    {
        supported = new HashSet<string>(buttons, StringComparer.Ordinal);
        supported.Remove("F8");
        supported.Remove("Escape");
    }

    public string? this[GameplayAction action] => bindings.GetValueOrDefault(action);
    public bool Empty => bindings.Count == 0;
    public GameplayAction? Capturing { get; private set; }
    public bool BlockMenuClick(int frame) => Capturing.HasValue || frame == consumedFrame;

    public void BeginCapture(GameplayAction action, int frame)
    {
        Capturing = action;
        captureFrame = frame;
    }

    public void CancelCapture() => Capturing = null;

    public bool TryBind(GameplayAction action, string button, out GameplayAction? conflict)
    {
        conflict = null;
        if (!supported.Contains(button)) return false;
        foreach (var (other, assigned) in bindings)
        {
            if (other == action || assigned != button) continue;
            conflict = other;
            return false;
        }
        bindings[action] = button;
        return true;
    }

    public void Remove(GameplayAction action) => bindings.Remove(action);

    public GameplayAction? Poll(bool menuOpen, bool focused, int frame, Func<string, bool> pressed,
        Action<string, GameplayAction?> onCapture)
    {
        if (!focused || (!menuOpen && Capturing.HasValue))
        {
            CancelCapture();
            return null;
        }
        if (frame == consumedFrame) return null;
        if (Capturing is GameplayAction target)
        {
            // Ignorer le clic qui a lancé la capture, puis réserver la prochaine
            // pression à l'association, y compris si elle est déjà attribuée.
            if (frame == captureFrame) return null;
            foreach (string button in supported)
            {
                if (!pressed(button)) continue;
                consumedFrame = frame;
                CancelCapture();
                TryBind(target, button, out var conflict);
                onCapture(button, conflict);
                break;
            }
            return null;
        }
        if (this[GameplayAction.ToggleMenu] is string toggle && pressed(toggle))
        {
            // Le clic d'ouverture ne doit pas activer le bouton qui apparaît sous la souris.
            if (!menuOpen) consumedFrame = frame;
            return GameplayAction.ToggleMenu;
        }
        if (menuOpen) return null;
        foreach (var (action, button) in bindings)
            if (action != GameplayAction.ToggleMenu && pressed(button)) return action;
        return null;
    }

    public void Load(string path)
    {
        bindings.Clear();
        if (!File.Exists(path)) return;
        foreach (string line in File.ReadLines(path))
        {
            string[] pair = line.Split('=', 2);
            if (pair.Length == 2 && Enum.TryParse<GameplayAction>(pair[0], out var action)
                && Enum.IsDefined(action) && action.ToString() == pair[0] && !bindings.ContainsKey(action))
                TryBind(action, pair[1], out _);
        }
    }

    public void Save(string path)
    {
        string temp = path + ".tmp";
        File.WriteAllLines(temp, bindings.Select(pair => $"{pair.Key}={pair.Value}"));
        File.Move(temp, path, overwrite: true);
    }
}
