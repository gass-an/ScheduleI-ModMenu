using UnityEngine;
using ScheduleI.ModMenu.Configuration;
using static ScheduleI.ModMenu.Casino.Slots.CasinoModes;

namespace ScheduleI.ModMenu.UI;

internal static class CasinoPanel
{
    private static bool visible = true, guiFailed, inputFailed;

    public static void Update()
    {
        if (inputFailed) return;
        try
        {
            if (Input.GetKeyDown(ModSettings.ToggleMenuKey)) visible = !visible;
            if (Input.GetKeyDown(ModSettings.NormalKey)) SetMode(Mode.Normal);
            if (Input.GetKeyDown(ModSettings.MeKey)) SetMode(Mode.Me);
            if (Input.GetKeyDown(ModSettings.EveryoneKey)) SetMode(Mode.Everyone);
            if (Input.GetKeyDown(ModSettings.JackpotMeKey)) SetMode(Mode.JackpotMe);
            if (Input.GetKeyDown(ModSettings.JackpotEveryoneKey)) SetMode(Mode.JackpotEveryone);
        }
        catch (Exception ex) { inputFailed = true; Say("Raccourcis indisponibles : " + ex.Message); }
    }

    public static void Draw()
    {
        if (!visible || guiFailed) return;
        try
        {
            float x = Math.Max(8f, Screen.width - 382f), y = 16f;
            GUI.Box(new Rect(x,y,366,254), "Casino - Safe Spin / Jackpot v" + ModVersion.Value);
            GUI.Label(new Rect(x+12,y+25,342,22), "Mode : " + ModeName(CurrentMode));
            if (GUI.Button(new Rect(x+12,y+51,108,29), $"Normal [{ModSettings.NormalKey}]")) SetMode(Mode.Normal);
            if (GUI.Button(new Rect(x+126,y+51,108,29), $"Moi [{ModSettings.MeKey}]")) SetMode(Mode.Me);
            if (GUI.Button(new Rect(x+240,y+51,114,29), $"Tous [{ModSettings.EveryoneKey}]")) SetMode(Mode.Everyone);
            if (GUI.Button(new Rect(x+12,y+86,168,30), $"Jackpot Moi [{ModSettings.JackpotMeKey}]")) SetMode(Mode.JackpotMe);
            if (GUI.Button(new Rect(x+186,y+86,168,30), $"Jackpot Tous [{ModSettings.JackpotEveryoneKey}]")) SetMode(Mode.JackpotEveryone);
            GUI.Label(new Rect(x+12,y+120,342,22), $"Corrections gains : Moi {LocalAdjusted} / Tous {AllAdjusted}");
            GUI.Label(new Rect(x+12,y+142,342,22), $"Corrections jackpots : Moi {LocalJackpots} / Tous {AllJackpots}");
            GUI.Label(new Rect(x+12,y+164,342,22), Last);
            GUI.Label(new Rect(x+12,y+190,342,22), $"{ModSettings.ToggleMenuKey} : afficher / masquer");
            GUI.Label(new Rect(x+12,y+215,342,22), "Hote/solo ; coop avec accord");
        }
        catch (Exception ex) { guiFailed = true; Say("Interface indisponible : " + ex.Message); }
    }
}
