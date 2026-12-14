using Il2CppScheduleOne.Casino;
using Il2CppScheduleOne.Casino.UI;
using ScheduleI.ModMenu.Diagnostics;
using static ScheduleI.ModMenu.Casino.CardFormatting;

namespace ScheduleI.ModMenu.Casino.RideTheBus;

internal static class RideTheBusHooks
{
    internal static readonly CardSpec[] Controller = {
        new(typeof(RTBGameController), "GetAnswerIndex", new string[] { "EStage", "CardData" }, nameof(P078), nameof(Q078)),
        new(typeof(RTBGameController), "PullCardFromDeck", new string[] {  }, nameof(P085), nameof(Q085)),
        new(typeof(RTBGameController), "GetCardNumberValue", new string[] { "CardData" }, nameof(P089), nameof(Q089)),
    };

    internal static readonly CardSpec[] Interface = {
        new(typeof(RTBInterface), "Open", new string[] { "RTBGameController" }, nameof(P127), nameof(Q127)),
        new(typeof(RTBInterface), "Close", new string[] {  }, nameof(P128), nameof(Q128)),
        new(typeof(RTBInterface), "QuestionReady", new string[] { "String", "Il2CppStringArray" }, nameof(P129), nameof(Q129)),
        new(typeof(RTBInterface), "AnswerButtonClicked", new string[] { "Int32" }, nameof(P130), nameof(Q130)),
        new(typeof(RTBInterface), "ForfeitClicked", new string[] {  }, nameof(P131), nameof(Q131)),
        new(typeof(RTBInterface), "QuestionDone", new string[] {  }, nameof(P132), nameof(Q132)),
        new(typeof(RTBInterface), "LocalPlayerExitRound", new string[] {  }, nameof(P133), nameof(Q133)),
        new(typeof(RTBInterface), "Correct", new string[] {  }, nameof(P134), nameof(Q134)),
        new(typeof(RTBInterface), "Incorrect", new string[] {  }, nameof(P135), nameof(Q135)),
        new(typeof(RTBInterface), "ReadyButtonClicked", new string[] {  }, nameof(P136), nameof(Q136)),
    };

    public static void P078(out long __state, RTBGameController __instance, RTBGameController.EStage __0, PlayingCard.CardData __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.GetAnswerIndex(EStage,CardData)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Data(__1)); } catch { }
    }
    public static void Q078(long __state, float __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.GetAnswerIndex(EStage,CardData)", "result=" + Scalar(__result)); } catch { }
    }

    public static void P085(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.PullCardFromDeck()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q085(long __state, PlayingCard.CardData __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.PullCardFromDeck()", "result=" + Data(__result)); } catch { }
    }

    public static void P089(out long __state, RTBGameController __instance, PlayingCard.CardData __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.GetCardNumberValue(CardData)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Data(__0)); } catch { }
    }
    public static void Q089(long __state, int __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.GetCardNumberValue(CardData)", "result=" + Scalar(__result)); } catch { }
    }

    public static void P127(out long __state, RTBInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBInterface.Open(RTBGameController)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q127(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBInterface.Open(RTBGameController)", ""); } catch { }
    }

    public static void P128(out long __state, RTBInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBInterface.Close()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q128(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBInterface.Close()", ""); } catch { }
    }

    public static void P129(out long __state, RTBInterface __instance, string __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBInterface.QuestionReady(string,Il2CppStringArray)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q129(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBInterface.QuestionReady(string,Il2CppStringArray)", ""); } catch { }
    }

    public static void P130(out long __state, RTBInterface __instance, int __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBInterface.AnswerButtonClicked(int)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q130(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBInterface.AnswerButtonClicked(int)", ""); } catch { }
    }

    public static void P131(out long __state, RTBInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBInterface.ForfeitClicked()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q131(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBInterface.ForfeitClicked()", ""); } catch { }
    }

    public static void P132(out long __state, RTBInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBInterface.QuestionDone()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q132(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBInterface.QuestionDone()", ""); } catch { }
    }

    public static void P133(out long __state, RTBInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBInterface.LocalPlayerExitRound()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q133(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBInterface.LocalPlayerExitRound()", ""); } catch { }
    }

    public static void P134(out long __state, RTBInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBInterface.Correct()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q134(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBInterface.Correct()", ""); } catch { }
    }

    public static void P135(out long __state, RTBInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBInterface.Incorrect()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q135(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBInterface.Incorrect()", ""); } catch { }
    }

    public static void P136(out long __state, RTBInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBInterface.ReadyButtonClicked()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q136(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBInterface.ReadyButtonClicked()", ""); } catch { }
    }
}
