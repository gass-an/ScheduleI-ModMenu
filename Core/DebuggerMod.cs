using ScheduleI.ModMenu.UI;
using ScheduleI.ModMenu.Casino;
using MelonLoader;
using ScheduleI.ModMenu.Casino.Slots;
using ScheduleI.ModMenu.Configuration;
using ScheduleI.ModMenu.Diagnostics;

[assembly: MelonInfo(typeof(ScheduleI.ModMenu.Core.DebuggerMod), "ScheduleI-ModMenu", ModVersion.Value, "Local diagnostics", "")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ScheduleI.ModMenu.Core;

public sealed class DebuggerMod : MelonMod
{
    public override void OnInitializeMelon()
    {
        try
        {
            string game = Path.GetDirectoryName(Environment.ProcessPath!) ?? Environment.CurrentDirectory;
            string dir = Path.Combine(game, "UserData", ModSettings.DataFolder);
            TraceLog.Open(dir);
            LoggerInstance.Msg("CSV: " + TraceLog.FilePath);
        }
        catch (Exception e)
        {
            LoggerInstance.Error("Cannot open diagnostic log: " + e);
            return;
        }

        Hooks.Install(HarmonyInstance, LoggerInstance.Msg, LoggerInstance.Warning);
        CasinoModes.Initialize(LoggerInstance.Msg);
        // Separate, read-only instrumentation. Slot-machine hooks and modes stay unchanged.
        try { CardTrace.Install(HarmonyInstance, LoggerInstance.Msg, LoggerInstance.Warning); }
        catch (Exception e) { LoggerInstance.Warning("Card diagnostics initialization failed: " + e); }
        try { MoneyTrace.Install(HarmonyInstance, dir: Path.GetDirectoryName(TraceLog.FilePath)!, info: LoggerInstance.Msg, warn: LoggerInstance.Warning); }
        catch (Exception e) { LoggerInstance.Warning("Money diagnostics initialization failed: " + e.Message); }
    }

    public override void OnUpdate()
    {
        TraceLog.FlushIfDue();
        CasinoModes.Update();
        CasinoPanel.Update();
    }
    public override void OnGUI() => CasinoPanel.Draw();
    public override void OnDeinitializeMelon()
    {
        CasinoModes.Reset();
        TraceLog.Close();
    }
}
