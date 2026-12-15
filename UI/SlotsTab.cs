using static ScheduleI.ModMenu.Casino.Slots.CasinoModes;
using UnityEngine;

namespace ScheduleI.ModMenu.UI;

internal static class SlotsTab
{
    private static readonly string[] Results = { "Normal", "Gains", "Jackpot" };
    private static readonly string[] Players = { "Moi", "Tous" };

    public static void Draw(float x, float y, float width, float bottom)
    {
        Mode current = CurrentMode;
        bool everyone = current == Mode.Everyone || current == Mode.JackpotEveryone;
        int result = current switch
        {
            Mode.Me or Mode.Everyone => 1,
            Mode.JackpotMe or Mode.JackpotEveryone => 2,
            _ => 0
        };

        bool compact = bottom - y < 265f;
        float secondSection = compact ? 56f : 68f;
        float secondButtons = compact ? 76f : 92f;
        float cardsY = compact ? 116f : 142f;
        float cardHeight = compact ? 56f : 72f;
        float lastY = compact ? 178f : 224f;

        Label(x, y, width, bottom, "RÉSULTAT DU TIRAGE", MenuTheme.Section);
        int nextResult = Buttons(x, y + (compact ? 20f : 24f), width, bottom, Results, result,
            compact ? 30f : 34f);
        if (nextResult != result)
            SetMode(nextResult == 0 ? Mode.Normal : SelectMode(nextResult, everyone));

        Label(x, y + secondSection, width, bottom, "JOUEURS CONCERNÉS", MenuTheme.Section);
        bool wasEnabled = GUI.enabled;
        int nextPlayers;
        try
        {
            GUI.enabled = wasEnabled && nextResult != 0;
            nextPlayers = Buttons(x, y + secondButtons, width, bottom, Players, everyone ? 1 : 0,
                compact ? 30f : 34f);
        }
        finally { GUI.enabled = wasEnabled; }
        if (nextResult != 0 && nextPlayers != (everyone ? 1 : 0))
            SetMode(SelectMode(nextResult, nextPlayers == 1));

        if (y + cardsY + cardHeight <= bottom)
        {
            float cardWidth = (width - 8f) / 2f;
            CounterCard(x, y + cardsY, cardWidth, cardHeight,
                "GAINS CORRIGÉS", LocalAdjusted, AllAdjusted);
            CounterCard(x + cardWidth + 8f, y + cardsY, cardWidth, cardHeight,
                "JACKPOTS CORRIGÉS", LocalJackpots, AllJackpots);
        }
        Label(x, y + lastY, width, bottom, Last, MenuTheme.Body);
        if (!compact)
            Label(x, y + 252f, width, bottom,
                "Hôte/solo ; coopération privée avec accord des participants.", MenuTheme.Muted);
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

    private static int Buttons(float x, float y, float width, float bottom,
        string[] labels, int selected, float height)
    {
        if (y + height > bottom) return selected;
        const float gap = 6f;
        float buttonWidth = Math.Max(1f, (width - gap * (labels.Length - 1)) / labels.Length);
        for (int i = 0; i < labels.Length; i++)
        {
            GUIStyle style = !GUI.enabled ? MenuTheme.DisabledButton
                : i == selected ? MenuTheme.SelectedButton : MenuTheme.Button;
            if (GUI.Button(new Rect(x + i * (buttonWidth + gap), y, buttonWidth, height),
                    labels[i], style)) selected = i;
        }
        return selected;
    }

    private static void Label(float x, float y, float width, float bottom,
        string message, GUIStyle style)
    {
        if (y + 22f <= bottom) GUI.Label(new Rect(x, y, width, 22f), message, style);
    }

    private static Mode SelectMode(int result, bool everyone) => result == 2
        ? everyone ? Mode.JackpotEveryone : Mode.JackpotMe
        : everyone ? Mode.Everyone : Mode.Me;
}
