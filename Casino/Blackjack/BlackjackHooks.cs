using Il2CppScheduleOne.Casino;
using Il2CppScheduleOne.Casino.UI;
using ScheduleI.ModMenu.Diagnostics;
using static ScheduleI.ModMenu.Casino.CardFormatting;

namespace ScheduleI.ModMenu.Casino.Blackjack;

internal static class BlackjackHooks
{
    internal static readonly CardSpec[] Controller = {
        new(typeof(BlackjackGameController), "GetHandScore", new string[] { "List`1", "Boolean" }, nameof(P009), nameof(Q009)),
        new(typeof(BlackjackGameController), "DrawCard", new string[] {  }, nameof(P011), nameof(Q011)),
    };

    internal static readonly CardSpec[] Interface = {
        new(typeof(BlackjackInterface), "LocalPlayerReadyForInput", new string[] {  }, nameof(P120), nameof(Q120)),
        new(typeof(BlackjackInterface), "HitClicked", new string[] {  }, nameof(P121), nameof(Q121)),
        new(typeof(BlackjackInterface), "StandClicked", new string[] {  }, nameof(P122), nameof(Q122)),
    };

    public static void P009(out long __state, BlackjackGameController __instance, bool __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.GetHandScore(List`1<PlayingCard>,bool)", "instance=" + Pointer(__instance) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q009(long __state, int __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.GetHandScore(List`1<PlayingCard>,bool)", "result=" + Scalar(__result)); } catch { }
    }

    public static void P011(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.DrawCard()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q011(long __state, PlayingCard __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.DrawCard()", "result=" + Card(__result)); } catch { }
    }

    public static void P120(out long __state, BlackjackInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackInterface.LocalPlayerReadyForInput()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q120(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackInterface.LocalPlayerReadyForInput()", ""); } catch { }
    }

    public static void P121(out long __state, BlackjackInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackInterface.HitClicked()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q121(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackInterface.HitClicked()", ""); } catch { }
    }

    public static void P122(out long __state, BlackjackInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackInterface.StandClicked()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q122(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackInterface.StandClicked()", ""); } catch { }
    }
}
