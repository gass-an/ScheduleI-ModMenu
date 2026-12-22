using static ScheduleI.ModMenu.Casino.Slots.CasinoModes;
using ScheduleI.ModMenu.Core;
using UnityEngine;

namespace ScheduleI.ModMenu.UI;

internal static class SlotsTab
{
    private static readonly string[] Results = { "Normal", "Gains", "Jackpot" };
    private static readonly string[] Players = { "Moi", "Tous" };
    private static readonly GameplayAction[] Actions =
        { GameplayAction.CasinoNormal, GameplayAction.CasinoGains, GameplayAction.CasinoJackpot };
    private static Vector2 scroll;

    public static void Draw(float x, float y, float width, float bottom)
    {
        const float height = 292f, minWidth = 440f;
        if (bottom <= y) return;
        bool compact = bottom - y < height || width < minWidth;
        if (compact)
        {
            var area = new Rect(x, y, width, bottom - y);
            width = Math.Max(minWidth, width - 20f);
            scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, width, height), false, false,
                GUI.skin.horizontalScrollbar, GUI.skin.verticalScrollbar, GUI.skin.scrollView);
            x = y = 0;
        }
        try
        {
            DrawModes(x, y, width);
            float cardWidth = (width - 8f) / 2f;
            CounterCard(x, y + 142, cardWidth, 72, "GAINS CORRIGÉS", LocalAdjusted, AllAdjusted);
            CounterCard(x + cardWidth + 8, y + 142, cardWidth, 72, "JACKPOTS CORRIGÉS", LocalJackpots, AllJackpots);
            GUI.Label(new Rect(x, y + 224, width, 22), Last, MenuTheme.Body);
            GameplayTabs.DrawAccess(x, y + 260, width);
        }
        finally { if (compact) GUI.EndScrollView(true); }
    }

    private static void DrawModes(float x, float y, float width)
    {
        Mode current = CurrentMode;
        int result = current == Mode.Normal ? 0 : IsJackpot(current) ? 2 : 1;
        int target = IsEveryone(current) ? 1 : 0;
        bool wasEnabled = GUI.enabled;
        try
        {
            GUI.enabled = wasEnabled && GameplaySession.CanSetCasinoMode;
            GUI.Label(new Rect(x, y, width, 22), "RÉSULTAT DU TIRAGE", MenuTheme.Section);
            int next = Buttons(x, y + 24, width, Results, result);
            if (next != result) GameplaySession.Run(Actions[next]);

            GUI.Label(new Rect(x, y + 68, width, 22), "JOUEURS CONCERNÉS", MenuTheme.Section);
            GUI.enabled = GUI.enabled && SelectMode(current, GameplayAction.ToggleCasinoTarget) is Mode mode
                && Available(mode);
            if (Buttons(x, y + 92, width, Players, target) != target)
                GameplaySession.Run(GameplayAction.ToggleCasinoTarget);
        }
        finally { GUI.enabled = wasEnabled; }
    }

    private static void CounterCard(float x, float y, float width, float height,
        string title, int local, int all)
    {
        GUI.Box(new Rect(x, y, width, height), "", MenuTheme.Card);
        GUI.Label(new Rect(x + 12f, y + 7f, width - 24f, 20f), title, MenuTheme.Section);
        float valueWidth = (width - 24f) / 2f;
        GUI.Label(new Rect(x + 12f, y + 28f, valueWidth, 25f), "Moi " + local, MenuTheme.Counter);
        GUI.Label(new Rect(x + 12f + valueWidth, y + 28f, valueWidth, 25f),
            "Tous " + all, MenuTheme.Counter);
    }

    private static int Buttons(float x, float y, float width, string[] labels, int selected)
    {
        const float gap = 6f;
        float buttonWidth = Math.Max(1f, (width - gap * (labels.Length - 1)) / labels.Length);
        for (int i = 0; i < labels.Length; i++)
        {
            GUIStyle style = !GUI.enabled ? MenuTheme.DisabledButton
                : i == selected ? MenuTheme.SelectedButton : MenuTheme.Button;
            if (GUI.Button(new Rect(x + i * (buttonWidth + gap), y, buttonWidth, 34),
                    labels[i], style)) selected = i;
        }
        return selected;
    }
}
