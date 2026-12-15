using ScheduleI.ModMenu.Configuration;
using ScheduleI.ModMenu.Casino.Slots;
using ScheduleI.ModMenu.Player;
using UnityEngine;

namespace ScheduleI.ModMenu.UI;

internal static class ModMenuPanel
{
    private const float PreferredWidth = 540f, PreferredHeight = 390f, Margin = 8f;
    private const float HeaderHeight = 24f, TabHeight = 28f;
    private static readonly string[] Tabs = { "Casino", "Joueur", "Monde", "Debug", "Paramètres" };
    private static readonly string[] CasinoTabs = { "Slots", "Blackjack", "Ride the Bus" };

    private static Rect window;
    private static string? positionPath;
    private static int selectedTab, selectedCasinoTab;
    private static bool visible, guiFailed, inputFailed, dragging;
    private static bool firstOpenLogged, firstDrawLogged, firstRepaintLogged;
    private static Vector2 dragOffset;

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

    public static void Update()
    {
        if (inputFailed || guiFailed) return;
        try
        {
            if (visible && !LocalInputGuard.IsCurrent())
            {
                Close();
                return;
            }
            if (Input.GetKeyDown(ModSettings.ToggleMenuKey))
            {
                if (visible) Close();
                else Open();
            }
        }
        catch (Exception ex)
        {
            inputFailed = true;
            Close();
            CasinoModes.Say("Entrée du menu indisponible : " + ex.Message);
        }
    }

    public static void Draw()
    {
        if (!visible || guiFailed) return;
        try
        {
            FitToScreen();
            if (!firstDrawLogged) CasinoModes.Say("Menu première ouverture : début OnGUI");
            Event? guiEvent = Event.current;
            bool firstRepaint = !firstRepaintLogged && guiEvent != null && guiEvent.type == EventType.Repaint;
            if (firstRepaint) CasinoModes.Say("Menu première ouverture : début Repaint");
            HandleDrag();
            GUI.Box(window, "ScheduleI-ModMenu v" + ModVersion.Value);
            if (!firstDrawLogged) CasinoModes.Say("Menu première ouverture : fenêtre dessinée");
            DrawTabs(Tabs, ref selectedTab, window.y + HeaderHeight + 4f);
            if (!firstDrawLogged) CasinoModes.Say("Menu première ouverture : onglets dessinés");
            DrawContent();
            if (!firstDrawLogged)
            {
                firstDrawLogged = true;
                CasinoModes.Say("Menu première ouverture : contenu dessiné");
            }
            if (firstRepaint)
            {
                firstRepaintLogged = true;
                CasinoModes.Say("Menu première ouverture : fin Repaint");
            }
        }
        catch (Exception ex)
        {
            guiFailed = true;
            Close();
            CasinoModes.Say("Interface indisponible : " + ex.Message);
        }
    }

    public static void Shutdown() => Close();

    private static void Open()
    {
        if (guiFailed) return;
        if (!firstOpenLogged) CasinoModes.Say("Menu première ouverture : F8 reçu");
        if (!LocalInputGuard.TryAcquire()) return;
        visible = true;
        if (!firstOpenLogged)
        {
            firstOpenLogged = true;
            CasinoModes.Say("Menu première ouverture : commandes suspendues et curseur libéré");
        }
    }

    private static void Close()
    {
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

    // OnGUI utilise des coordonnées dont l'origine est en haut à gauche.
    private static void HandleDrag()
    {
        Event current = Event.current;
        if (current == null) return;
        if (current.type == EventType.MouseDown && current.button == 0)
        {
            Vector2 mouse = current.mousePosition;
            if (new Rect(window.x, window.y, window.width, HeaderHeight).Contains(mouse))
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
        float x = window.x + 12f;
        float width = Math.Max(1f, window.width - 24f);
        float buttonWidth = width / tabs.Length;
        if (y + TabHeight > window.y + window.height) return;
        for (int i = 0; i < tabs.Length; i++)
        {
            string label = i == selected ? "> " + tabs[i] : tabs[i];
            if (GUI.Button(new Rect(x + i * buttonWidth, y, buttonWidth, TabHeight), label)) selected = i;
        }
    }

    private static void DrawContent()
    {
        float x = window.x + 12f;
        float y = window.y + HeaderHeight + TabHeight + 8f;
        float width = Math.Max(1f, window.width - 24f);
        float bottom = window.y + window.height - 8f;
        if (selectedTab == 0)
        {
            DrawTabs(CasinoTabs, ref selectedCasinoTab, y);
            y += TabHeight + 8f;
            if (selectedCasinoTab == 0) SlotsTab.Draw(x, y, width, bottom);
            else DrawLabel(x, y, width, bottom, "Fonctionnalité à venir ; diagnostics existants conservés.");
        }
        else
        {
            string message = selectedTab switch
            {
                1 => "Fonctionnalités Joueur à venir.",
                2 => "Fonctionnalités Monde à venir.",
                3 => "Diagnostics existants : consulter les journaux et CSV.",
                _ => "F8 : afficher ou masquer le menu."
            };
            DrawLabel(x, y, width, bottom, message);
        }
    }

    private static void DrawLabel(float x, float y, float width, float bottom, string message)
    {
        if (y + 22f <= bottom) GUI.Label(new Rect(x, y, width, 22f), message);
    }
}
