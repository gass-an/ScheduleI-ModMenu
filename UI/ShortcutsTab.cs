using ScheduleI.ModMenu.Core;
using UnityEngine;

namespace ScheduleI.ModMenu.UI;

internal static class ShortcutsTab
{
    private const float RowHeight = 36, HeaderHeight = 28;
    private static readonly (GameplayAction Action, string Label)[] Rows =
    {
        (GameplayAction.ToggleMenu, "Ouvrir ou fermer le menu"),
        (GameplayAction.CasinoNormal, "Mode Normal"),
        (GameplayAction.CasinoGains, "Mode Gains"),
        (GameplayAction.CasinoJackpot, "Mode Jackpot"),
        (GameplayAction.ToggleCasinoTarget, "Ciblage Moi / Tous"),
        (GameplayAction.ToggleFly, "Activer ou quitter le vol"),
        (GameplayAction.ToggleNoclip, "Activer ou quitter le noclip"),
        (GameplayAction.WalkUp, "Vitesse au sol  +"),
        (GameplayAction.WalkDown, "Vitesse au sol  −"),
        (GameplayAction.FlightUp, "Vitesse de vol  +"),
        (GameplayAction.FlightDown, "Vitesse de vol  −"),
        (GameplayAction.JumpUp, "Hauteur du saut  +"),
        (GameplayAction.JumpDown, "Hauteur du saut  −"),
        (GameplayAction.ResetPlayer, "Rétablir le déplacement"),
        (GameplayAction.ToggleFreeze, "Figer ou reprendre le temps"),
        (GameplayAction.TimeUp, "Vitesse du temps  +"),
        (GameplayAction.TimeDown, "Vitesse du temps  −"),
        (GameplayAction.ResetTime, "Rétablir le rythme initial")
    };
    private static Vector2 scroll;
    private static readonly float ContentHeight = Rows.Length * RowHeight
        + Rows.Count(row => Section(row.Action) != null) * HeaderHeight;

    private static string? Section(GameplayAction action) => action switch
    {
        GameplayAction.ToggleMenu => "MENU",
        GameplayAction.CasinoNormal => "CASINO • SLOTS",
        GameplayAction.ToggleFly => "JOUEUR",
        GameplayAction.ToggleFreeze => "MONDE",
        _ => null
    };

    public static void Draw(Rect area)
    {
        if (area.width < 1 || area.height <= HeaderHeight) return;
        string message = ShortcutInput.Capturing.HasValue ? "Appuyez sur une touche ou un bouton de souris. F8 ou Échap pour annuler."
            : ShortcutInput.Conflict is GameplayAction other
                ? $"Déjà attribué à « {Rows.First(row => row.Action == other).Label} »."
                : ShortcutInput.Message ?? (ShortcutInput.MenuUsesLeftClick
                    ? "Cliquez hors du menu pour le fermer. F8 reste disponible."
                    : "F8 reste disponible. Les actions de jeu fonctionnent menu fermé.");
        GUI.Label(new Rect(area.x, area.y, area.width, HeaderHeight), message, MenuTheme.Body);
        float width = Math.Max(460, area.width - 20);
        scroll = GUI.BeginScrollView(new Rect(area.x, area.y + HeaderHeight, area.width, area.height - HeaderHeight),
            scroll, new Rect(0, 0, width, ContentHeight), false, false,
            GUI.skin.horizontalScrollbar, GUI.skin.verticalScrollbar, GUI.skin.scrollView);
        try
        {
            float y = 0;
            foreach (var (action, title) in Rows)
            {
                if (Section(action) is string section)
                {
                    GUI.Label(new Rect(0, y, width, HeaderHeight), section, MenuTheme.Section);
                    y += HeaderHeight;
                }
                GUI.Box(new Rect(0, y, width, 32), "", MenuTheme.Card);
                GUI.Label(new Rect(10, y, width - 236, 32), title, MenuTheme.Body);
                bool waiting = ShortcutInput.Capturing == action;
                string? label = ShortcutInput.Label(action);
                if (GUI.Button(new Rect(width - 222, y, 130, 32), waiting ? "En attente…" : label ?? "Associer",
                    waiting ? MenuTheme.SelectedButton : MenuTheme.Button))
                    ShortcutInput.BeginCapture(action);
                if (label != null && GUI.Button(new Rect(width - 86, y, 86, 32), "Effacer", MenuTheme.Button))
                    ShortcutInput.Remove(action);
                y += RowHeight;
            }
        }
        finally { GUI.EndScrollView(true); }
    }
}
