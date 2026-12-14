using System.Globalization;
using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppScheduleOne.Casino;
using Il2CppFishNet.Connection;
using ScheduleI.ModMenu.Diagnostics;

namespace ScheduleI.ModMenu.Casino.Slots;

public static class Hooks
{
    internal static void Install(HarmonyLib.Harmony harmony, Action<string> info, Action<string> warn)
    {
        int ok = 0;
        foreach (var spec in Hooks.Specs)
        {
            try
            {
                var methods = typeof(SlotMachine).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Where(m => m.Name == spec.Target && m.GetParameters().Length == spec.Arity).ToArray();
                if (methods.Length != 1) throw new MissingMethodException($"{spec.Target} / {spec.Arity}: {methods.Length} matches");
                var flags = BindingFlags.Public | BindingFlags.Static;
                var prefix = typeof(Hooks).GetMethod(spec.Prefix, flags) ?? throw new MissingMethodException(spec.Prefix);
                var postfix = typeof(Hooks).GetMethod(spec.Postfix, flags) ?? throw new MissingMethodException(spec.Postfix);
                string? finalizerName = spec.Target switch
                {
                    "RpcLogic___SendStartSpin_2681120339" => nameof(Hooks.ServerLogicFinalizer),
                    "HandleInteracted" => nameof(Hooks.HandleFinalizer),
                    _ => null
                };
                var finalizer = finalizerName == null ? null : new HarmonyMethod(typeof(Hooks).GetMethod(finalizerName, flags)!);
                harmony.Patch(methods[0], new HarmonyMethod(prefix), new HarmonyMethod(postfix), finalizer: finalizer);
                CasinoModes.MarkHook(spec.Target);
                info("Hook OK: " + spec.Target);
                ok++;
            }
            catch (Exception e)
            {
                warn($"Hook unavailable: {spec.Target}: {e.GetType().Name}: {e.Message}");
            }
        }
        info($"Diagnostics ready: {ok}/{Hooks.Specs.Length} hooks. Private test save only.");
    }

    internal record Spec(string Target, int Arity, string Prefix, string Postfix);
    internal static readonly Spec[] Specs = {
        new("HandleInteracted", 0, nameof(HandlePre), nameof(HandlePost)),
        new("SendStartSpin", 2, nameof(SendPre), nameof(SendPost)),
        new("RpcWriter___Server_SendStartSpin_2681120339", 2, nameof(ServerWriterPre), nameof(ServerWriterPost)),
        new("RpcReader___Server_SendStartSpin_2681120339", 3, nameof(ServerReaderPre), nameof(ServerReaderPost)),
        new("RpcLogic___SendStartSpin_2681120339", 2, nameof(ServerLogicPre), nameof(ServerLogicPost)),
        new("StartSpin", 3, nameof(StartPre), nameof(StartPost)),
        new("RpcWriter___Observers_StartSpin_2659526290", 3, nameof(ObserverWriterPre), nameof(ObserverWriterPost)),
        new("RpcReader___Observers_StartSpin_2659526290", 2, nameof(ObserverReaderPre), nameof(ObserverReaderPost)),
        new("RpcLogic___StartSpin_2659526290", 3, nameof(ObserverLogicPre), nameof(ObserverLogicPost)),
        new("GetRandomSymbol", 0, nameof(SymbolPre), nameof(SymbolPost)),
        new("EvaluateOutcome", 1, nameof(EvalPre), nameof(EvalPost)),
        new("GetWinAmount", 2, nameof(WinPre), nameof(WinPost)),
        new("DisplayOutcome", 2, nameof(DisplayPre), nameof(DisplayPost)),
    };

    // Session-local IDs only; do not log Steam IDs, names or network addresses.
    private static string Context(SlotMachine machine, NetworkConnection? connection = null)
    {
        if (!TraceLog.IsMainThread) return "context_skipped_nonmain_thread";
        string detail = "";
        try { detail = "machine=" + machine.Pointer.ToInt64().ToString("X", CultureInfo.InvariantCulture); } catch { }
        try { detail += ";spinning=" + machine.IsSpinning; } catch { }
        try { detail += ";server=" + machine.IsServerInitialized; } catch { }
        try { if (connection != null) detail += ";client=" + connection.ClientId; }
        catch { detail += ";client=unavailable"; }
        return detail;
    }

    private static string Symbols(Il2CppStructArray<SlotMachine.ESymbol>? symbols)
    {
        try
        {
            if (symbols == null) return "symbols=null";
            var list = new List<string>();
            int count = (int)Math.Min(16L, (long)symbols.Length);
            for (int i = 0; i < count; i++) list.Add(symbols[i].ToString());
            return "symbols=" + string.Join("/", list);
        }
        catch (Exception e) { return "symbols_error=" + e.GetType().Name; }
    }
    public static void HandlePre(SlotMachine __instance, out long __state)
    {
        __state = TraceLog.Enter("HandleInteracted", Context(__instance));
        CasinoModes.BeginLocal(__instance, __state);
    }
    public static void HandlePost(long __state)
    {
        CasinoModes.EndLocal(__state);
        TraceLog.Exit(__state, "HandleInteracted");
    }
    public static Exception? HandleFinalizer(Exception? __exception, long __state)
    {
        CasinoModes.EndLocal(__state);
        return __exception;
    }

    public static void SendPre(SlotMachine __instance, NetworkConnection __0, out long __state, int __1) => __state = TraceLog.Enter("SendStartSpin", Context(__instance, __0) + ";bet=" + __1);
    public static void SendPost(long __state) => TraceLog.Exit(__state, "SendStartSpin");

    public static void ServerWriterPre(SlotMachine __instance, NetworkConnection __0, out long __state, int __1) => __state = TraceLog.Enter("RpcWriter___Server_SendStartSpin_2681120339", Context(__instance, __0) + ";bet=" + __1);
    public static void ServerWriterPost(long __state) => TraceLog.Exit(__state, "RpcWriter___Server_SendStartSpin_2681120339");

    public static void ServerReaderPre(SlotMachine __instance, NetworkConnection __2, out long __state) => __state = TraceLog.Enter("RpcReader___Server_SendStartSpin_2681120339", Context(__instance, __2));
    public static void ServerReaderPost(long __state) => TraceLog.Exit(__state, "RpcReader___Server_SendStartSpin_2681120339");

    public static void ServerLogicPre(SlotMachine __instance, NetworkConnection __0, out long __state, int __1)
    {
        __state = TraceLog.Enter("RpcLogic___SendStartSpin_2681120339", Context(__instance, __0) + ";bet=" + __1);
        CasinoModes.BeginServerSpin(__instance, __state, __1);
    }
    public static void ServerLogicPost(long __state)
    {
        CasinoModes.EndServerSpin(__state);
        TraceLog.Exit(__state, "RpcLogic___SendStartSpin_2681120339");
    }
    public static Exception? ServerLogicFinalizer(Exception? __exception, long __state)
    {
        CasinoModes.EndServerSpin(__state);
        return __exception;
    }

    public static void StartPre(SlotMachine __instance, NetworkConnection __0, out long __state, Il2CppStructArray<SlotMachine.ESymbol> __1, int __2)
    {
        CasinoModes.CheckCombination(__instance, __1);
        __state = TraceLog.Enter("StartSpin", Context(__instance, __0) + ";" + Symbols(__1) + ";bet=" + __2);
    }
    public static void StartPost(long __state) => TraceLog.Exit(__state, "StartSpin");

    public static void ObserverWriterPre(SlotMachine __instance, NetworkConnection __0, out long __state, Il2CppStructArray<SlotMachine.ESymbol> __1, int __2)
    {
        CasinoModes.CheckCombination(__instance, __1);
        __state = TraceLog.Enter("RpcWriter___Observers_StartSpin_2659526290", Context(__instance, __0) + ";" + Symbols(__1) + ";bet=" + __2);
    }
    public static void ObserverWriterPost(long __state) => TraceLog.Exit(__state, "RpcWriter___Observers_StartSpin_2659526290");

    public static void ObserverReaderPre(SlotMachine __instance, out long __state) => __state = TraceLog.Enter("RpcReader___Observers_StartSpin_2659526290", Context(__instance));
    public static void ObserverReaderPost(long __state) => TraceLog.Exit(__state, "RpcReader___Observers_StartSpin_2659526290");

    public static void ObserverLogicPre(SlotMachine __instance, NetworkConnection __0, out long __state, Il2CppStructArray<SlotMachine.ESymbol> __1, int __2)
    {
        CasinoModes.CheckCombination(__instance, __1);
        __state = TraceLog.Enter("RpcLogic___StartSpin_2659526290", Context(__instance, __0) + ";" + Symbols(__1) + ";bet=" + __2);
    }
    public static void ObserverLogicPost(SlotMachine __instance, long __state) => TraceLog.Exit(__state, "RpcLogic___StartSpin_2659526290", Context(__instance));

    public static void SymbolPre(out long __state) => __state = TraceLog.Enter("GetRandomSymbol");
    public static void SymbolPost(long __state, ref SlotMachine.ESymbol __result)
    {
        var original = __result;
        CasinoModes.AdjustSymbol(ref __result);
        TraceLog.Exit(__state, "GetRandomSymbol", "symbol=" + __result + (original == __result ? "" : ";natural=" + original));
    }

    public static void EvalPre(out long __state, Il2CppStructArray<SlotMachine.ESymbol> __0) => __state = TraceLog.Enter("EvaluateOutcome", Symbols(__0));
    public static void EvalPost(long __state, SlotMachine.EOutcome __result) => TraceLog.Exit(__state, "EvaluateOutcome", "outcome=" + __result);

    public static void WinPre(out long __state, SlotMachine.EOutcome __0, int __1) => __state = TraceLog.Enter("GetWinAmount", "outcome=" + __0 + ";bet=" + __1);
    public static void WinPost(long __state, int __result) => TraceLog.Exit(__state, "GetWinAmount", "amount=" + __result);

    public static void DisplayPre(SlotMachine __instance, out long __state, SlotMachine.EOutcome __0, int __1) => __state = TraceLog.Enter("DisplayOutcome", Context(__instance) + ";outcome=" + __0 + ";arg1=" + __1);
    public static void DisplayPost(long __state) => TraceLog.Exit(__state, "DisplayOutcome");

}
