using ScheduleI.ModMenu.Core;
using UnityEngine;

namespace ScheduleI.ModMenu.UI;

internal static class ShortcutsTab
{
    private const float RowHeight = 36, HeaderHeight = 28;
    private static readonly (GameplayAction Action, string Label)[] Rows =
    {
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

    public static void Draw(Rect area)
    {
        if (area.width < 1 || area.height <= HeaderHeight) return;
        string message = ShortcutInput.Capturing.HasValue ? "Appuyez sur une touche ou un bouton de souris."
            : ShortcutInput.Conflict is GameplayAction other
                ? $"Déjà attribué à « {Rows.First(row => row.Action == other).Label} »."
                : ShortcutInput.Message ?? "Cliquez sur une association. F8 et Échap sont réservées au menu.";
        GUI.Label(new Rect(area.x, area.y, area.width, HeaderHeight), message, MenuTheme.Body);
        float width = Math.Max(400, area.width - 20);
        float height = Rows.Length * RowHeight + 2 * HeaderHeight;
        scroll = GUI.BeginScrollView(new Rect(area.x, area.y + HeaderHeight, area.width, area.height - HeaderHeight),
            scroll, new Rect(0, 0, width, height), false, false,
            GUI.skin.horizontalScrollbar, GUI.skin.verticalScrollbar, GUI.skin.scrollView);
        try
        {
            float y = 0;
            foreach (var (action, title) in Rows)
            {
                if (action is GameplayAction.ToggleFly or GameplayAction.ToggleFreeze)
                {
                    GUI.Label(new Rect(0, y, width, HeaderHeight),
                        action == GameplayAction.ToggleFly ? "JOUEUR" : "MONDE", MenuTheme.Section);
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
