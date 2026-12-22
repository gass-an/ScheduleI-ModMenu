using ScheduleI.ModMenu.Configuration;
using ScheduleI.ModMenu.Core;
using ScheduleI.ModMenu.Casino.Slots;
using ScheduleI.ModMenu.Player;
using UnityEngine;

namespace ScheduleI.ModMenu.UI;

internal static class ModMenuPanel
{
    private const float PreferredWidth = 600f, PreferredHeight = 612f, Margin = 8f;
    private const float HeaderHeight = 44f, TabHeight = 32f, FooterHeight = 36f;
    private const float Padding = 16f, Gap = 6f;
    private static readonly string[] Tabs = { "Casino", "Joueur", "Monde", "Raccourcis" };
    private static readonly string[] CasinoTabs = { "Slots", "Blackjack", "Ride the Bus" };

    private static Rect window;
    private static string? positionPath;
    private static int selectedTab, selectedCasinoTab;
    private static bool visible, guiFailed, inputFailed, dragging;
    private static Vector2 dragOffset;

    public static bool IsOpen => visible;
    public static bool GameplayVisible => visible && selectedTab is 0 or 1 or 2;
    public static bool WorldVisible => visible && selectedTab == 2;
    public static bool Failed => guiFailed || inputFailed;

    public static void Initialize(string dataDirectory)
    {
        positionPath = Path.Combine(dataDirectory, ModSettings.WindowPositionFile);
        float width = Math.Min(PreferredWidth, Math.Max(1, Screen.width - 2 * Margin));
        float height = Math.Min(PreferredHeight, Math.Max(1, Screen.height - 2 * Margin));
        window = new Rect(Math.Max(Margin, Screen.width - width - Margin), Margin, width, height);
        if (WindowPosition.TryLoad(positionPath, out float x, out float y))
        {
            window.x = x;
            window.y = y;
        }
        FitToScreen();
    }

    public static GameplayAction? Update()
    {
        if (inputFailed || guiFailed) return null;
        try
        {
            if (visible && !LocalInputGuard.IsCurrent())
            {
                Close();
                return null;
            }
            bool escape = visible && Input.GetKeyDown(KeyCode.Escape);
            if (escape || Input.GetKeyDown(ModSettings.ToggleMenuKey))
            {
                if (ShortcutInput.Capturing.HasValue)
                {
                    ShortcutInput.CancelCapture();
                    return null;
                }
            }
            else
            {
                var action = ShortcutInput.Update(visible);
                if (action != GameplayAction.ToggleMenu) return action;
                if (visible && ShortcutInput.MenuUsesLeftClick)
                {
                    // Le clic gauche reste disponible pour les contrôles IMGUI.
                    var mouse = Input.mousePosition;
                    if (window.Contains(new Vector2(mouse.x, Screen.height - mouse.y))) return null;
                }
            }
            if (visible) Close();
            else Open();
        }
        catch (Exception ex)
        {
            inputFailed = true;
            Close();
            CasinoModes.Say("Entrée du menu indisponible : " + ex.Message);
        }
        return null;
    }

    public static void Draw()
    {
        if (!visible || guiFailed) return;
        try
        {
            MenuTheme.Ensure();
            Color previousColor = GUI.color;
            Color previousBackgroundColor = GUI.backgroundColor;
            bool previousEnabled = GUI.enabled;
            try
            {
                GUI.color = Color.white;
                GUI.backgroundColor = Color.white;
                GUI.enabled = !ShortcutInput.BlockMenuClick;
                DrawMenu();
            }
            finally
            {
                GUI.enabled = previousEnabled;
                GUI.backgroundColor = previousBackgroundColor;
                GUI.color = previousColor;
            }
        }
        catch (Exception ex)
        {
            guiFailed = true;
            Close();
            CasinoModes.Say("Interface indisponible : " + ex.Message);
        }
    }

    private static void DrawMenu()
    {
        FitToScreen();
        if (GUI.enabled) HandleDrag();
        GUI.Box(window, "", MenuTheme.Panel);
        GUI.Box(new Rect(window.x, window.y, window.width, HeaderHeight), "", MenuTheme.Header);
        GUI.Label(new Rect(window.x + Padding, window.y + 7f, Math.Max(1f, window.width - 126f), 30f),
            "ScheduleI-ModMenu", MenuTheme.Title);
        GUI.Label(new Rect(window.x + window.width - 88f, window.y + 12f, 42f, 22f),
            "v" + ModVersion.Value, MenuTheme.Version);
        if (GUI.Button(CloseRect(), "X", MenuTheme.CloseButton))
        {
            Close();
            return;
        }
        DrawTabs(Tabs, ref selectedTab, window.y + HeaderHeight + 12f);
        DrawContent();
        DrawFooter();
    }

    public static void Shutdown()
    {
        try { Close(); }
        finally
        {
            try { MenuTheme.Dispose(); }
            catch (Exception ex) { CasinoModes.Say("Thème du menu non libéré : " + ex.Message); }
        }
    }

    private static void Open()
    {
        if (guiFailed) return;
        if (!LocalInputGuard.TryAcquire()) return;
        visible = true;
    }

    public static void Close()
    {
        ShortcutInput.CancelCapture();
        try
        {
            if (visible) SavePosition();
            visible = false;
            dragging = false;
        }
        finally { LocalInputGuard.Release(); }
    }

    private static void FitToScreen()
    {
        window.width = Math.Min(PreferredWidth, Math.Max(1, Screen.width - 2 * Margin));
        window.height = Math.Min(PreferredHeight, Math.Max(1, Screen.height - 2 * Margin));
        window.x = Mathf.Clamp(window.x, 0, Math.Max(0, Screen.width - window.width));
        window.y = Mathf.Clamp(window.y, 0, Math.Max(0, Screen.height - window.height));
    }

    private static Rect CloseRect() =>
        new(window.x + window.width - 40f, window.y + 7f, 30f, 30f);

    // OnGUI utilise des coordonnées dont l'origine est en haut à gauche.
    private static void HandleDrag()
    {
        Event current = Event.current;
        if (current == null) return;
        if (current.type == EventType.MouseDown && current.button == 0)
        {
            Vector2 mouse = current.mousePosition;
            if (new Rect(window.x, window.y, window.width, HeaderHeight).Contains(mouse)
                && !CloseRect().Contains(mouse))
            {
                dragging = true;
                dragOffset = new Vector2(mouse.x - window.x, mouse.y - window.y);
            }
        }
        else if (current.type == EventType.MouseDrag && dragging)
        {
            Vector2 mouse = current.mousePosition;
            window.x = mouse.x - dragOffset.x;
            window.y = mouse.y - dragOffset.y;
            FitToScreen();
        }
        else if (current.rawType == EventType.MouseUp && dragging)
        {
            dragging = false;
            SavePosition();
        }
    }

    private static void SavePosition()
    {
        if (positionPath == null) return;
        try { WindowPosition.Save(positionPath, window.x, window.y); }
        catch (Exception ex) { CasinoModes.Say("Position du menu non enregistrée : " + ex.Message); return; }
    }

    private static void DrawTabs(string[] tabs, ref int selected, float y)
    {
        float x = window.x + Padding;
        float width = Math.Max(1f, window.width - 2f * Padding);
        float buttonWidth = Math.Max(1f, (width - Gap * (tabs.Length - 1)) / tabs.Length);
        if (y + TabHeight > window.y + window.height - FooterHeight) return;
        for (int i = 0; i < tabs.Length; i++)
        {
            GUIStyle style = i == selected ? MenuTheme.SelectedButton : MenuTheme.Button;
            if (GUI.Button(new Rect(x + i * (buttonWidth + Gap), y, buttonWidth, TabHeight),
                    tabs[i], style)) selected = i;
        }
    }

    private static void DrawContent()
    {
        float x = window.x + Padding;
        float y = window.y + HeaderHeight + TabHeight + 20f;
        float width = Math.Max(1f, window.width - 2f * Padding);
        float bottom = window.y + window.height - FooterHeight - 10f;
        if (selectedTab == 0)
        {
            DrawTabs(CasinoTabs, ref selectedCasinoTab, y);
            y += TabHeight + 12f;
            if (selectedCasinoTab == 0) SlotsTab.Draw(x, y, width, bottom);
            else DrawPlaceholder(x, y, width, bottom,
                "Fonctionnalité à venir ; diagnostics existants conservés.");
        }
        else if (selectedTab is 1 or 2)
        {
            GameplayTabs.Draw(new Rect(x, y, width, bottom - y), selectedTab == 2);
        }
        else ShortcutsTab.Draw(new Rect(x, y, width, bottom - y));
    }

    private static void DrawPlaceholder(float x, float y, float width, float bottom, string message)
    {
        if (y + 64f > bottom) return;
        GUI.Box(new Rect(x, y, width, 64f), "", MenuTheme.Card);
        GUI.Label(new Rect(x + 14f, y + 20f, width - 28f, 24f), message, MenuTheme.Body);
    }

    private static void DrawFooter()
    {
        float y = window.y + window.height - FooterHeight;
        if (y < window.y + HeaderHeight + TabHeight + 12f) return;
        GUI.Box(new Rect(window.x, y, window.width, FooterHeight), "", MenuTheme.Footer);
        string status = selectedTab switch
        {
            1 => "JOUEUR LOCAL",
            2 => "HEURE ET MÉTÉO",
            3 => "RACCOURCIS",
            _ => "MODE  " + CasinoModes.ModeName(CasinoModes.CurrentMode)
        };
        GUI.Label(new Rect(window.x + Padding, y + 7f, Math.Max(1f, window.width - 163f), 22f),
            status, MenuTheme.Status);
        GUI.Label(new Rect(window.x + window.width - 136f, y + 7f, 120f, 22f),
            ShortcutInput.Capturing.HasValue ? "Échap · annuler" : "F8 ou Échap · fermer", MenuTheme.Version);
    }
}
