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

        Label(x, y, width, bottom, "Mode des machines à sous");
        int nextResult = Buttons(x, y + 24f, width, bottom, Results, result);
        if (nextResult != result)
            SetMode(nextResult == 0 ? Mode.Normal : SelectMode(nextResult, everyone));

        Label(x, y + 62f, width, bottom, "Joueurs concernés");
        bool wasEnabled = GUI.enabled;
        int nextPlayers;
        try
        {
            GUI.enabled = wasEnabled && nextResult != 0;
            nextPlayers = Buttons(x, y + 86f, width, bottom, Players, everyone ? 1 : 0);
        }
        finally { GUI.enabled = wasEnabled; }
        if (nextResult != 0 && nextPlayers != (everyone ? 1 : 0))
            SetMode(SelectMode(nextResult, nextPlayers == 1));

        Label(x, y + 126f, width, bottom, "Mode actif : " + ModeName(CurrentMode));
        Label(x, y + 150f, width, bottom, $"Corrections gains : Moi {LocalAdjusted} / Tous {AllAdjusted}");
        Label(x, y + 174f, width, bottom, $"Corrections jackpots : Moi {LocalJackpots} / Tous {AllJackpots}");
        Label(x, y + 198f, width, bottom, Last);
        Label(x, y + 230f, width, bottom, "Hôte/solo ; coopération privée avec accord des participants.");
    }

    private static int Buttons(float x, float y, float width, float bottom, string[] labels, int selected)
    {
        const float height = 30f;
        if (y + height > bottom) return selected;
        float buttonWidth = width / labels.Length;
        for (int i = 0; i < labels.Length; i++)
        {
            string label = i == selected ? "> " + labels[i] : labels[i];
            if (GUI.Button(new Rect(x + i * buttonWidth, y, buttonWidth, height), label)) selected = i;
        }
        return selected;
    }

    private static void Label(float x, float y, float width, float bottom, string message)
    {
        if (y + 22f <= bottom) GUI.Label(new Rect(x, y, width, 22f), message);
    }

    private static Mode SelectMode(int result, bool everyone) => result == 2
        ? everyone ? Mode.JackpotEveryone : Mode.JackpotMe
        : everyone ? Mode.Everyone : Mode.Me;
}
