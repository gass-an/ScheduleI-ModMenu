using ScheduleI.ModMenu.Configuration;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using Il2CppScheduleOne.Money;

namespace ScheduleI.ModMenu.Diagnostics;

// Diagnostics only: no balance writes, no RPC hooks, no changes to arguments or return values.
internal static class MoneyTrace
{
    private const string Label = "MoneyManager.ChangeCashBalance";
    public static void Install(HarmonyLib.Harmony harmony, string dir, Action<string> info, Action<string> warn)
    {
        if (File.Exists(Path.Combine(dir, ModSettings.DisableMoney)))
        {
            info("Money diagnostics disabled by disable-money-trace.txt");
            return;
        }
        try
        {
            var target = typeof(MoneyManager).GetMethod("ChangeCashBalance",
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly,
                null, new[] { typeof(float), typeof(bool), typeof(bool) }, null);
            if (target == null || target.ReturnType != typeof(void)) throw new MissingMethodException(Label);
            harmony.Patch(target,
                new HarmonyMethod(typeof(MoneyTrace).GetMethod(nameof(Pre))!),
                new HarmonyMethod(typeof(MoneyTrace).GetMethod(nameof(Post))!));
            info("Money diagnostics ready: 1/1 hook (read-only)");
        }
        catch (Exception e) { warn("Money diagnostics unavailable: " + e.Message); }
    }
    private static string Snapshot(MoneyManager manager)
    {
        if (!TraceLog.IsMainThread) return "cash_skipped_nonmain_thread";
        string value = "";
        try { value = "manager=" + manager.Pointer.ToInt64().ToString("X", CultureInfo.InvariantCulture); } catch { }
        try { value += ";cash=" + manager.cashBalance.ToString("R", CultureInfo.InvariantCulture); }
        catch (Exception e) { value += ";cash_error=" + e.GetType().Name; }
        return value;
    }
    public static void Pre(MoneyManager __instance, float __0, bool __1, bool __2, out long __state)
    {
        __state = 0;
        try { __state = TraceLog.Enter(Label, FormattableString.Invariant($"delta={__0:R};arg1={__1};arg2={__2};") + Snapshot(__instance)); }
        catch { }
    }
    public static void Post(MoneyManager __instance, long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, Label, Snapshot(__instance)); } catch { }
    }
}
