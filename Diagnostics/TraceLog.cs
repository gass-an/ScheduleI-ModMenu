using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using UnityEngine;
using ScheduleI.ModMenu.Configuration;

namespace ScheduleI.ModMenu.Diagnostics;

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
        writer.WriteLine(CsvFormat.Header);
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
                    rng = RngSnapshot.Capture();
                }
                catch (Exception e) { detail += ";snapshot_error=" + e.GetType().Name; }
            }
            else detail += ";snapshot_skipped_nonmain_thread";
            if (Interlocked.Increment(ref pending) > ModSettings.MaxPendingRows)
            {
                Interlocked.Decrement(ref pending);
                Interlocked.Increment(ref dropped);
                return;
            }
            Queue.Enqueue(FormattableString.Invariant($"{seq},{id},{us},{frame},{thread},{CsvFormat.Escape(method)},{phase},{rng},{CsvFormat.Escape(detail)}"));
            // Flush Blackjack trace entries immediately on the game thread, before
            // returning control to native code. Other events use the periodic flush.
            if (thread == mainThread && method.StartsWith("Blackjack", StringComparison.Ordinal)) Flush();
        }
        catch { /* A diagnostic hook must not interrupt the original method. */ }
    }

    public static void FlushIfDue()
    {
        if (!active || Stopwatch.GetTimestamp() < nextFlush) return;
        nextFlush = Stopwatch.GetTimestamp() + Stopwatch.Frequency / ModSettings.FlushesPerSecond;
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
