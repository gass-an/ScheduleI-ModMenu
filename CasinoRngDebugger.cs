using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Threading;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppScheduleOne.Casino;
using Il2CppFishNet.Connection;
using MelonLoader;
using UnityEngine;
using URandom = UnityEngine.Random;

[assembly: MelonInfo(typeof(CasinoRngDebugger.DebuggerMod), "CasinoRngDebugger", "0.3.5", "Local diagnostics", "")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace CasinoRngDebugger;

public sealed class DebuggerMod : MelonMod
{
    public override void OnInitializeMelon()
    {
        try
        {
            string game = Path.GetDirectoryName(Environment.ProcessPath!) ?? Environment.CurrentDirectory;
            string dir = Path.Combine(game, "UserData", "CasinoRngDebugger");
            TraceLog.Open(dir);
            LoggerInstance.Msg("CSV: " + TraceLog.FilePath);
        }
        catch (Exception e)
        {
            LoggerInstance.Error("Cannot open diagnostic log: " + e);
            return;
        }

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
                HarmonyInstance.Patch(methods[0], new HarmonyMethod(prefix), new HarmonyMethod(postfix), finalizer: finalizer);
                CasinoModes.MarkHook(spec.Target);
                LoggerInstance.Msg("Hook OK: " + spec.Target);
                ok++;
            }
            catch (Exception e)
            {
                LoggerInstance.Warning($"Hook unavailable: {spec.Target}: {e.GetType().Name}: {e.Message}");
            }
        }
        LoggerInstance.Msg($"Diagnostics ready: {ok}/{Hooks.Specs.Length} hooks. Private test save only.");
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
    }
    public override void OnGUI() => CasinoModes.Draw();
    public override void OnDeinitializeMelon()
    {
        CasinoModes.Reset();
        TraceLog.Close();
    }
}

internal static class TraceLog
{
    private static readonly ConcurrentQueue<string> Queue = new();
    private static StreamWriter? writer;
    private static long origin, sequence, callId, nextFlush;
    private static int mainThread, pending, dropped;
    private static volatile bool active;
    public static string FilePath { get; private set; } = "";
    public static bool IsMainThread => Environment.CurrentManagedThreadId == mainThread;

    public static void Open(string directory)
    {
        Directory.CreateDirectory(directory);
        FilePath = Path.Combine(directory, "casino-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".csv");
        writer = new StreamWriter(FilePath, false, new UTF8Encoding(false), 65536);
        writer.WriteLine("seq,call_id,time_us,frame,thread,method,phase,rng_s0,rng_s1,rng_s2,rng_s3,detail");
        writer.Flush();
        origin = Stopwatch.GetTimestamp();
        mainThread = Environment.CurrentManagedThreadId;
        nextFlush = origin;
        active = true;
    }

    public static long Enter(string method, string detail = "")
    {
        long id = Interlocked.Increment(ref callId);
        Capture(id, method, "enter", detail);
        return id;
    }
    public static void Exit(long id, string method, string detail = "") => Capture(id, method, "exit", detail);

    private static void Capture(long id, string method, string phase, string detail)
    {
        if (!active) return;
        try
        {
            long stamp = Stopwatch.GetTimestamp();
            long seq = Interlocked.Increment(ref sequence);
            long us = (long)((stamp - origin) * (1_000_000.0 / Stopwatch.Frequency));
            int thread = Environment.CurrentManagedThreadId;
            int frame = -1;
            string rng = ",,,";
            // Unity getters must run on the game thread. Never change the RNG.
            if (thread == mainThread)
            {
                try
                {
                    frame = Time.frameCount;
                    var s = URandom.state;
                    rng = $"{unchecked((uint)s.s0):X8},{unchecked((uint)s.s1):X8},{unchecked((uint)s.s2):X8},{unchecked((uint)s.s3):X8}";
                }
                catch (Exception e) { detail += ";snapshot_error=" + e.GetType().Name; }
            }
            else detail += ";snapshot_skipped_nonmain_thread";
            if (Interlocked.Increment(ref pending) > 20000)
            {
                Interlocked.Decrement(ref pending);
                Interlocked.Increment(ref dropped);
                return;
            }
            Queue.Enqueue(FormattableString.Invariant($"{seq},{id},{us},{frame},{thread},{Escape(method)},{phase},{rng},{Escape(detail)}"));
            // Flush Blackjack trace entries immediately on the game thread, before
            // returning control to native code. Other events use the periodic flush.
            if (thread == mainThread && method.StartsWith("Blackjack", StringComparison.Ordinal)) Flush();
        }
        catch { /* A diagnostic hook must not interrupt the original method. */ }
    }
    private static string Escape(string text) => "\"" + text.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";

    public static void FlushIfDue()
    {
        if (!active || Stopwatch.GetTimestamp() < nextFlush) return;
        nextFlush = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 2;
        Flush();
    }
    private static void Flush()
    {
        try
        {
            if (writer == null) return;
            while (Queue.TryDequeue(out var row))
            {
                Interlocked.Decrement(ref pending);
                writer.WriteLine(row);
            }
            int lost = Interlocked.Exchange(ref dropped, 0);
            if (lost != 0) writer.WriteLine($"0,0,0,-1,0,diagnostic,warning,,,,,\"dropped={lost}\"");
            writer.Flush();
        }
        catch { active = false; }
    }
    public static void Close()
    {
        active = false;
        Flush();
        try { writer?.Dispose(); } catch { }
        writer = null;
    }
}

public static class Hooks
{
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
