using System.Globalization;
using System.Reflection;
using HarmonyLib;
using Il2CppScheduleOne.Casino;
using Il2CppScheduleOne.Casino.UI;
using Il2CppInterop.Runtime.InteropTypes;

namespace CasinoRngDebugger;

// Blackjack and Ride the Bus: observation only. No writes, no skipped originals,
// no changes to arguments, results, cards, player balances or RNG state.
internal static class CardTrace
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
    private const BindingFlags HookFlags = BindingFlags.Public | BindingFlags.Static;
    private sealed record Spec(Type Owner, string Name, string[] ParameterNames, string Prefix, string Postfix);
    private static readonly Spec[] Specs = {
        new(typeof(BlackjackGameController), "Open", new string[] {  }, nameof(P000), nameof(Q000)),
        new(typeof(BlackjackGameController), "OnClose", new string[] {  }, nameof(P001), nameof(Q001)),
        new(typeof(BlackjackGameController), "Exit", new string[] { "ExitAction" }, nameof(P002), nameof(Q002)),
        new(typeof(BlackjackGameController), "StartGame", new string[] {  }, nameof(P003), nameof(Q003)),
        new(typeof(BlackjackGameController), "NotifyPlayerScore", new string[] { "NetworkObject", "Int32", "Boolean" }, nameof(P004), nameof(Q004)),
        new(typeof(BlackjackGameController), "SetRoundEnded", new string[] { "Boolean" }, nameof(P005), nameof(Q005)),
        new(typeof(BlackjackGameController), "AddCardToPlayerHand", new string[] { "Int32", "PlayingCard" }, nameof(P006), nameof(Q006)),
        new(typeof(BlackjackGameController), "AddCardToPlayerHand", new string[] { "Int32", "String" }, nameof(P007), nameof(Q007)),
        new(typeof(BlackjackGameController), "AddCardToDealerHand", new string[] { "String" }, nameof(P008), nameof(Q008)),
        new(typeof(BlackjackGameController), "GetHandScore", new string[] { "List`1", "Boolean" }, nameof(P009), nameof(Q009)),
        new(typeof(BlackjackGameController), "GetCardValue", new string[] { "PlayingCard", "Boolean" }, nameof(P010), nameof(Q010)),
        new(typeof(BlackjackGameController), "DrawCard", new string[] {  }, nameof(P011), nameof(Q011)),
        new(typeof(BlackjackGameController), "ResetCards", new string[] {  }, nameof(P012), nameof(Q012)),
        new(typeof(BlackjackGameController), "EndGame", new string[] {  }, nameof(P013), nameof(Q013)),
        new(typeof(BlackjackGameController), "RemoveLocalPlayerFromGame", new string[] { "EPayoutType", "Single" }, nameof(P014), nameof(Q014)),
        new(typeof(BlackjackGameController), "GetPayout", new string[] { "Single", "EPayoutType" }, nameof(P015), nameof(Q015)),
        new(typeof(BlackjackGameController), "AddPlayerToCurrentRound", new string[] { "NetworkObject" }, nameof(P016), nameof(Q016)),
        new(typeof(BlackjackGameController), "RequestRemovePlayerFromCurrentRound", new string[] { "NetworkObject" }, nameof(P017), nameof(Q017)),
        new(typeof(BlackjackGameController), "RemovePlayerFromCurrentRound", new string[] { "NetworkObject" }, nameof(P018), nameof(Q018)),
        new(typeof(BlackjackGameController), "TryStartGame", new string[] {  }, nameof(P019), nameof(Q019)),
        new(typeof(BlackjackGameController), "ToggleLocalPlayerReady", new string[] {  }, nameof(P020), nameof(Q020)),
        new(typeof(BlackjackGameController), "RpcWriter___Observers_StartGame_2166136261", new string[] {  }, nameof(P021), nameof(Q021)),
        new(typeof(BlackjackGameController), "RpcLogic___StartGame_2166136261", new string[] {  }, nameof(P022), nameof(Q022)),
        new(typeof(BlackjackGameController), "RpcReader___Observers_StartGame_2166136261", new string[] { "PooledReader", "Channel" }, nameof(P023), nameof(Q023)),
        new(typeof(BlackjackGameController), "RpcWriter___Observers_NotifyPlayerScore_2864061566", new string[] { "NetworkObject", "Int32", "Boolean" }, nameof(P024), nameof(Q024)),
        new(typeof(BlackjackGameController), "RpcLogic___NotifyPlayerScore_2864061566", new string[] { "NetworkObject", "Int32", "Boolean" }, nameof(P025), nameof(Q025)),
        new(typeof(BlackjackGameController), "RpcReader___Observers_NotifyPlayerScore_2864061566", new string[] { "PooledReader", "Channel" }, nameof(P026), nameof(Q026)),
        new(typeof(BlackjackGameController), "RpcWriter___Observers_SetRoundEnded_1140765316", new string[] { "Boolean" }, nameof(P027), nameof(Q027)),
        new(typeof(BlackjackGameController), "RpcLogic___SetRoundEnded_1140765316", new string[] { "Boolean" }, nameof(P028), nameof(Q028)),
        new(typeof(BlackjackGameController), "RpcReader___Observers_SetRoundEnded_1140765316", new string[] { "PooledReader", "Channel" }, nameof(P029), nameof(Q029)),
        new(typeof(BlackjackGameController), "RpcWriter___Observers_AddCardToPlayerHand_2801973956", new string[] { "Int32", "String" }, nameof(P030), nameof(Q030)),
        new(typeof(BlackjackGameController), "RpcLogic___AddCardToPlayerHand_2801973956", new string[] { "Int32", "String" }, nameof(P031), nameof(Q031)),
        new(typeof(BlackjackGameController), "RpcReader___Observers_AddCardToPlayerHand_2801973956", new string[] { "PooledReader", "Channel" }, nameof(P032), nameof(Q032)),
        new(typeof(BlackjackGameController), "RpcWriter___Observers_AddCardToDealerHand_3615296227", new string[] { "String" }, nameof(P033), nameof(Q033)),
        new(typeof(BlackjackGameController), "RpcLogic___AddCardToDealerHand_3615296227", new string[] { "String" }, nameof(P034), nameof(Q034)),
        new(typeof(BlackjackGameController), "RpcReader___Observers_AddCardToDealerHand_3615296227", new string[] { "PooledReader", "Channel" }, nameof(P035), nameof(Q035)),
        new(typeof(BlackjackGameController), "RpcWriter___Observers_EndGame_2166136261", new string[] {  }, nameof(P036), nameof(Q036)),
        new(typeof(BlackjackGameController), "RpcLogic___EndGame_2166136261", new string[] {  }, nameof(P037), nameof(Q037)),
        new(typeof(BlackjackGameController), "RpcReader___Observers_EndGame_2166136261", new string[] { "PooledReader", "Channel" }, nameof(P038), nameof(Q038)),
        new(typeof(BlackjackGameController), "RpcWriter___Observers_AddPlayerToCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P039), nameof(Q039)),
        new(typeof(BlackjackGameController), "RpcLogic___AddPlayerToCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P040), nameof(Q040)),
        new(typeof(BlackjackGameController), "RpcReader___Observers_AddPlayerToCurrentRound_3323014238", new string[] { "PooledReader", "Channel" }, nameof(P041), nameof(Q041)),
        new(typeof(BlackjackGameController), "RpcWriter___Server_RequestRemovePlayerFromCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P042), nameof(Q042)),
        new(typeof(BlackjackGameController), "RpcLogic___RequestRemovePlayerFromCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P043), nameof(Q043)),
        new(typeof(BlackjackGameController), "RpcReader___Server_RequestRemovePlayerFromCurrentRound_3323014238", new string[] { "PooledReader", "Channel", "NetworkConnection" }, nameof(P044), nameof(Q044)),
        new(typeof(BlackjackGameController), "RpcWriter___Observers_RemovePlayerFromCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P045), nameof(Q045)),
        new(typeof(BlackjackGameController), "RpcLogic___RemovePlayerFromCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P046), nameof(Q046)),
        new(typeof(BlackjackGameController), "RpcReader___Observers_RemovePlayerFromCurrentRound_3323014238", new string[] { "PooledReader", "Channel" }, nameof(P047), nameof(Q047)),
        new(typeof(BlackjackGameController), "RpcWriter___Server_TryStartGame_2166136261", new string[] {  }, nameof(P048), nameof(Q048)),
        new(typeof(BlackjackGameController), "RpcLogic___TryStartGame_2166136261", new string[] {  }, nameof(P049), nameof(Q049)),
        new(typeof(BlackjackGameController), "RpcReader___Server_TryStartGame_2166136261", new string[] { "PooledReader", "Channel", "NetworkConnection" }, nameof(P050), nameof(Q050)),
        new(typeof(CardController), "SendCardValue", new string[] { "String", "ECardSuit", "ECardValue" }, nameof(P051), nameof(Q051)),
        new(typeof(CardController), "SetCardValue", new string[] { "String", "ECardSuit", "ECardValue" }, nameof(P052), nameof(Q052)),
        new(typeof(CardController), "SendCardFaceUp", new string[] { "String", "Boolean" }, nameof(P053), nameof(Q053)),
        new(typeof(CardController), "SetCardFaceUp", new string[] { "String", "Boolean" }, nameof(P054), nameof(Q054)),
        new(typeof(CardController), "RpcWriter___Server_SendCardValue_3709737967", new string[] { "String", "ECardSuit", "ECardValue" }, nameof(P055), nameof(Q055)),
        new(typeof(CardController), "RpcLogic___SendCardValue_3709737967", new string[] { "String", "ECardSuit", "ECardValue" }, nameof(P056), nameof(Q056)),
        new(typeof(CardController), "RpcReader___Server_SendCardValue_3709737967", new string[] { "PooledReader", "Channel", "NetworkConnection" }, nameof(P057), nameof(Q057)),
        new(typeof(CardController), "RpcWriter___Observers_SetCardValue_3709737967", new string[] { "String", "ECardSuit", "ECardValue" }, nameof(P058), nameof(Q058)),
        new(typeof(CardController), "RpcLogic___SetCardValue_3709737967", new string[] { "String", "ECardSuit", "ECardValue" }, nameof(P059), nameof(Q059)),
        new(typeof(CardController), "RpcReader___Observers_SetCardValue_3709737967", new string[] { "PooledReader", "Channel" }, nameof(P060), nameof(Q060)),
        new(typeof(CardController), "RpcWriter___Server_SendCardFaceUp_310431262", new string[] { "String", "Boolean" }, nameof(P061), nameof(Q061)),
        new(typeof(CardController), "RpcLogic___SendCardFaceUp_310431262", new string[] { "String", "Boolean" }, nameof(P062), nameof(Q062)),
        new(typeof(CardController), "RpcReader___Server_SendCardFaceUp_310431262", new string[] { "PooledReader", "Channel", "NetworkConnection" }, nameof(P063), nameof(Q063)),
        new(typeof(CardController), "RpcWriter___Observers_SetCardFaceUp_310431262", new string[] { "String", "Boolean" }, nameof(P064), nameof(Q064)),
        new(typeof(CardController), "RpcLogic___SetCardFaceUp_310431262", new string[] { "String", "Boolean" }, nameof(P065), nameof(Q065)),
        new(typeof(CardController), "RpcReader___Observers_SetCardFaceUp_310431262", new string[] { "PooledReader", "Channel" }, nameof(P066), nameof(Q066)),
        new(typeof(PlayingCard), "SetCard", new string[] { "ECardSuit", "ECardValue", "Boolean" }, nameof(P067), nameof(Q067)),
        new(typeof(PlayingCard), "ClearCard", new string[] {  }, nameof(P068), nameof(Q068)),
        new(typeof(PlayingCard), "SetFaceUp", new string[] { "Boolean", "Boolean" }, nameof(P069), nameof(Q069)),
        new(typeof(RTBGameController), "Open", new string[] {  }, nameof(P070), nameof(Q070)),
        new(typeof(RTBGameController), "OnClose", new string[] {  }, nameof(P071), nameof(Q071)),
        new(typeof(RTBGameController), "Exit", new string[] { "ExitAction" }, nameof(P072), nameof(Q072)),
        new(typeof(RTBGameController), "SetStage", new string[] { "EStage" }, nameof(P073), nameof(Q073)),
        new(typeof(RTBGameController), "RunRound", new string[] { "EStage" }, nameof(P074), nameof(Q074)),
        new(typeof(RTBGameController), "SetBetMultiplier", new string[] { "Single" }, nameof(P075), nameof(Q075)),
        new(typeof(RTBGameController), "EndGame", new string[] {  }, nameof(P076), nameof(Q076)),
        new(typeof(RTBGameController), "RemoveLocalPlayerFromGame", new string[] { "Boolean", "Single" }, nameof(P077), nameof(Q077)),
        new(typeof(RTBGameController), "GetAnswerIndex", new string[] { "EStage", "CardData" }, nameof(P078), nameof(Q078)),
        new(typeof(RTBGameController), "NotifyAnswer", new string[] { "Single" }, nameof(P079), nameof(Q079)),
        new(typeof(RTBGameController), "QuestionDone", new string[] {  }, nameof(P080), nameof(Q080)),
        new(typeof(RTBGameController), "ResetCards", new string[] {  }, nameof(P081), nameof(Q081)),
        new(typeof(RTBGameController), "AddPlayerToCurrentRound", new string[] { "NetworkObject" }, nameof(P082), nameof(Q082)),
        new(typeof(RTBGameController), "RequestRemovePlayerFromCurrentRound", new string[] { "NetworkObject" }, nameof(P083), nameof(Q083)),
        new(typeof(RTBGameController), "RemovePlayerFromCurrentRound", new string[] { "NetworkObject" }, nameof(P084), nameof(Q084)),
        new(typeof(RTBGameController), "PullCardFromDeck", new string[] {  }, nameof(P085), nameof(Q085)),
        new(typeof(RTBGameController), "SetLocalPlayerAnswer", new string[] { "Single" }, nameof(P086), nameof(Q086)),
        new(typeof(RTBGameController), "ToggleLocalPlayerReady", new string[] {  }, nameof(P087), nameof(Q087)),
        new(typeof(RTBGameController), "TryNextStage", new string[] {  }, nameof(P088), nameof(Q088)),
        new(typeof(RTBGameController), "GetCardNumberValue", new string[] { "CardData" }, nameof(P089), nameof(Q089)),
        new(typeof(RTBGameController), "GetNetBetMultiplier", new string[] { "EStage" }, nameof(P090), nameof(Q090)),
        new(typeof(RTBGameController), "RpcWriter___Observers_SetStage_2502303021", new string[] { "EStage" }, nameof(P091), nameof(Q091)),
        new(typeof(RTBGameController), "RpcLogic___SetStage_2502303021", new string[] { "EStage" }, nameof(P092), nameof(Q092)),
        new(typeof(RTBGameController), "RpcReader___Observers_SetStage_2502303021", new string[] { "PooledReader", "Channel" }, nameof(P093), nameof(Q093)),
        new(typeof(RTBGameController), "RpcWriter___Observers_SetBetMultiplier_431000436", new string[] { "Single" }, nameof(P094), nameof(Q094)),
        new(typeof(RTBGameController), "RpcLogic___SetBetMultiplier_431000436", new string[] { "Single" }, nameof(P095), nameof(Q095)),
        new(typeof(RTBGameController), "RpcReader___Observers_SetBetMultiplier_431000436", new string[] { "PooledReader", "Channel" }, nameof(P096), nameof(Q096)),
        new(typeof(RTBGameController), "RpcWriter___Observers_EndGame_2166136261", new string[] {  }, nameof(P097), nameof(Q097)),
        new(typeof(RTBGameController), "RpcLogic___EndGame_2166136261", new string[] {  }, nameof(P098), nameof(Q098)),
        new(typeof(RTBGameController), "RpcReader___Observers_EndGame_2166136261", new string[] { "PooledReader", "Channel" }, nameof(P099), nameof(Q099)),
        new(typeof(RTBGameController), "RpcWriter___Observers_NotifyAnswer_431000436", new string[] { "Single" }, nameof(P100), nameof(Q100)),
        new(typeof(RTBGameController), "RpcLogic___NotifyAnswer_431000436", new string[] { "Single" }, nameof(P101), nameof(Q101)),
        new(typeof(RTBGameController), "RpcReader___Observers_NotifyAnswer_431000436", new string[] { "PooledReader", "Channel" }, nameof(P102), nameof(Q102)),
        new(typeof(RTBGameController), "RpcWriter___Observers_QuestionDone_2166136261", new string[] {  }, nameof(P103), nameof(Q103)),
        new(typeof(RTBGameController), "RpcLogic___QuestionDone_2166136261", new string[] {  }, nameof(P104), nameof(Q104)),
        new(typeof(RTBGameController), "RpcReader___Observers_QuestionDone_2166136261", new string[] { "PooledReader", "Channel" }, nameof(P105), nameof(Q105)),
        new(typeof(RTBGameController), "RpcWriter___Observers_AddPlayerToCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P106), nameof(Q106)),
        new(typeof(RTBGameController), "RpcLogic___AddPlayerToCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P107), nameof(Q107)),
        new(typeof(RTBGameController), "RpcReader___Observers_AddPlayerToCurrentRound_3323014238", new string[] { "PooledReader", "Channel" }, nameof(P108), nameof(Q108)),
        new(typeof(RTBGameController), "RpcWriter___Server_RequestRemovePlayerFromCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P109), nameof(Q109)),
        new(typeof(RTBGameController), "RpcLogic___RequestRemovePlayerFromCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P110), nameof(Q110)),
        new(typeof(RTBGameController), "RpcReader___Server_RequestRemovePlayerFromCurrentRound_3323014238", new string[] { "PooledReader", "Channel", "NetworkConnection" }, nameof(P111), nameof(Q111)),
        new(typeof(RTBGameController), "RpcWriter___Observers_RemovePlayerFromCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P112), nameof(Q112)),
        new(typeof(RTBGameController), "RpcLogic___RemovePlayerFromCurrentRound_3323014238", new string[] { "NetworkObject" }, nameof(P113), nameof(Q113)),
        new(typeof(RTBGameController), "RpcReader___Observers_RemovePlayerFromCurrentRound_3323014238", new string[] { "PooledReader", "Channel" }, nameof(P114), nameof(Q114)),
        new(typeof(RTBGameController), "RpcWriter___Server_TryNextStage_2166136261", new string[] {  }, nameof(P115), nameof(Q115)),
        new(typeof(RTBGameController), "RpcLogic___TryNextStage_2166136261", new string[] {  }, nameof(P116), nameof(Q116)),
        new(typeof(RTBGameController), "RpcReader___Server_TryNextStage_2166136261", new string[] { "PooledReader", "Channel", "NetworkConnection" }, nameof(P117), nameof(Q117)),
        new(typeof(BlackjackInterface), "Open", new string[] { "BlackjackGameController" }, nameof(P118), nameof(Q118)),
        new(typeof(BlackjackInterface), "Close", new string[] {  }, nameof(P119), nameof(Q119)),
        new(typeof(BlackjackInterface), "LocalPlayerReadyForInput", new string[] {  }, nameof(P120), nameof(Q120)),
        new(typeof(BlackjackInterface), "HitClicked", new string[] {  }, nameof(P121), nameof(Q121)),
        new(typeof(BlackjackInterface), "StandClicked", new string[] {  }, nameof(P122), nameof(Q122)),
        new(typeof(BlackjackInterface), "LocalPlayerExitRound", new string[] {  }, nameof(P123), nameof(Q123)),
        new(typeof(BlackjackInterface), "ReadyButtonClicked", new string[] {  }, nameof(P124), nameof(Q124)),
        new(typeof(BlackjackInterface), "OnLocalPlayerBust", new string[] {  }, nameof(P125), nameof(Q125)),
        new(typeof(BlackjackInterface), "OnLocalPlayerRoundCompleted", new string[] { "EPayoutType" }, nameof(P126), nameof(Q126)),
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

    public static void Install(HarmonyLib.Harmony harmony, Action<string> info, Action<string> warn)
    {
        int ok = 0, failed = 0;
        string dir = Path.GetDirectoryName(TraceLog.FilePath)!;
        bool blackjack = !File.Exists(Path.Combine(dir, "disable-blackjack-trace.txt"));
        bool rtb = !File.Exists(Path.Combine(dir, "disable-rtb-trace.txt"));
        if (!blackjack) info("Blackjack diagnostics disabled by disable-blackjack-trace.txt");
        if (!rtb) info("Ride the Bus diagnostics disabled by disable-rtb-trace.txt");
        if (rtb) info("RTB GetNetBetMultiplier hook excluded (0.3.5 crash isolation)");
        foreach (var spec in Specs)
        {
            // Conservative allowlist: avoid generated RPCs and card-reset paths.
            if (!Enabled(spec, blackjack, rtb)) continue;
            try
            {
                var methods = spec.Owner.GetMethods(Flags).Where(m => m.Name == spec.Name &&
                    m.GetParameters().Select(p => p.ParameterType.Name).SequenceEqual(spec.ParameterNames)).ToArray();
                if (methods.Length != 1) throw new MissingMethodException($"{methods.Length} matches");
                harmony.Patch(methods[0], new HarmonyMethod(typeof(CardTrace).GetMethod(spec.Prefix, HookFlags)!),
                    new HarmonyMethod(typeof(CardTrace).GetMethod(spec.Postfix, HookFlags)!));
                ok++;
                info("Card hook OK: " + spec.Owner.Name + "." + spec.Name + "(" + string.Join(",", spec.ParameterNames) + ")");
            }
            catch (Exception ex)
            {
                failed++;
                warn("Card hook unavailable: " + spec.Owner.Name + "." + spec.Name + ": " + ex.GetType().Name + ": " + ex.Message);
            }
        }
        // Coroutine instrumentation is intentionally disabled in this hotfix.
        info($"Card diagnostics ready: {ok}/{ok + failed} hooks (reduced Blackjack allowlist; read-only; RPC/shared card/coroutine hooks disabled).");
    }

    private static bool Enabled(Spec spec, bool blackjack, bool rtb) =>
        (blackjack && ((spec.Owner == typeof(BlackjackInterface) &&
            (spec.Name is "LocalPlayerReadyForInput" or "HitClicked" or "StandClicked")) ||
            (spec.Owner == typeof(BlackjackGameController) && (spec.Name is "DrawCard" or "GetHandScore")))) ||
        (rtb && (spec.Owner == typeof(RTBInterface) ||
            (spec.Owner == typeof(RTBGameController) && (spec.Name is "PullCardFromDeck" or "GetAnswerIndex" or "GetCardNumberValue"))));

    private static string[] CoroutineNames => new[] {
        "Il2CppScheduleOne.Casino.BlackjackGameController+__c__DisplayClass64_0+ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObSiInObInObInInUnique",
        "Il2CppScheduleOne.Casino.RTBGameController+__c__DisplayClass44_0+ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObPlObObUnique"
    };
    private static string CoroutineLabel(MethodBase method) =>
        (method.DeclaringType?.FullName?.Contains("BlackjackGameController") == true ? "BlackjackGameController.GameRoutine" : "RTBGameController.RoundRoutine") + ".MoveNext";
    public static void CoroutinePre(MethodBase __originalMethod, out long __state)
    {
        __state = 0;
        try { __state = TraceLog.Enter(CoroutineLabel(__originalMethod)); } catch { }
    }
    public static void CoroutinePost(MethodBase __originalMethod, long __state, bool __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, CoroutineLabel(__originalMethod), "continue=" + __result); } catch { }
    }
    private static string Pointer(Il2CppObjectBase? obj)
    {
        try { return obj == null ? "null" : obj.Pointer.ToInt64().ToString("X", CultureInfo.InvariantCulture); }
        catch { return "unavailable"; }
    }
    private static string Scalar(object? value)
    {
        if (value is string s) return s.Length <= 160 ? s : s.Substring(0,160);
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "null";
    }
    private static string Card(PlayingCard? card)
    {
        try { return card == null ? "null" : $"{card.Suit}/{card.Value}/faceUp={card.IsFaceUp}/ptr={Pointer(card)}"; }
        catch (Exception ex) { return "card_read_error=" + ex.GetType().Name; }
    }
    private static string Data(PlayingCard.CardData card) => $"{card.Suit}/{card.Value}";

    public static void P000(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.Open()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q000(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.Open()", ""); } catch { }
    }
    public static void P001(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.OnClose()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q001(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.OnClose()", ""); } catch { }
    }
    public static void P002(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.Exit(ExitAction)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q002(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.Exit(ExitAction)", ""); } catch { }
    }
    public static void P003(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.StartGame()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q003(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.StartGame()", ""); } catch { }
    }
    public static void P004(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0, int __1, bool __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.NotifyPlayerScore(NetworkObject,int,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0) + ";" + "arg1=" + Scalar(__1) + ";" + "arg2=" + Scalar(__2)); } catch { }
    }
    public static void Q004(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.NotifyPlayerScore(NetworkObject,int,bool)", ""); } catch { }
    }
    public static void P005(out long __state, BlackjackGameController __instance, bool __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.SetRoundEnded(bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q005(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.SetRoundEnded(bool)", ""); } catch { }
    }
    public static void P006(out long __state, BlackjackGameController __instance, int __0, PlayingCard __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.AddCardToPlayerHand(int,PlayingCard)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Card(__1)); } catch { }
    }
    public static void Q006(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.AddCardToPlayerHand(int,PlayingCard)", ""); } catch { }
    }
    public static void P007(out long __state, BlackjackGameController __instance, int __0, string __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.AddCardToPlayerHand(int,string)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q007(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.AddCardToPlayerHand(int,string)", ""); } catch { }
    }
    public static void P008(out long __state, BlackjackGameController __instance, string __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.AddCardToDealerHand(string)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q008(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.AddCardToDealerHand(string)", ""); } catch { }
    }
    public static void P009(out long __state, BlackjackGameController __instance, bool __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.GetHandScore(List`1<PlayingCard>,bool)", "instance=" + Pointer(__instance) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q009(long __state, int __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.GetHandScore(List`1<PlayingCard>,bool)", "result=" + Scalar(__result)); } catch { }
    }
    public static void P010(out long __state, BlackjackGameController __instance, PlayingCard __0, bool __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.GetCardValue(PlayingCard,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Card(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q010(long __state, int __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.GetCardValue(PlayingCard,bool)", "result=" + Scalar(__result)); } catch { }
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
    public static void P012(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.ResetCards()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q012(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.ResetCards()", ""); } catch { }
    }
    public static void P013(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.EndGame()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q013(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.EndGame()", ""); } catch { }
    }
    public static void P014(out long __state, BlackjackGameController __instance, BlackjackGameController.EPayoutType __0, float __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RemoveLocalPlayerFromGame(EPayoutType,float)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q014(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RemoveLocalPlayerFromGame(EPayoutType,float)", ""); } catch { }
    }
    public static void P015(out long __state, BlackjackGameController __instance, float __0, BlackjackGameController.EPayoutType __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.GetPayout(float,EPayoutType)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q015(long __state, float __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.GetPayout(float,EPayoutType)", "result=" + Scalar(__result)); } catch { }
    }
    public static void P016(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.AddPlayerToCurrentRound(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q016(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.AddPlayerToCurrentRound(NetworkObject)", ""); } catch { }
    }
    public static void P017(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RequestRemovePlayerFromCurrentRound(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q017(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RequestRemovePlayerFromCurrentRound(NetworkObject)", ""); } catch { }
    }
    public static void P018(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RemovePlayerFromCurrentRound(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q018(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RemovePlayerFromCurrentRound(NetworkObject)", ""); } catch { }
    }
    public static void P019(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.TryStartGame()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q019(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.TryStartGame()", ""); } catch { }
    }
    public static void P020(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.ToggleLocalPlayerReady()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q020(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.ToggleLocalPlayerReady()", ""); } catch { }
    }
    public static void P021(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcWriter___Observers_StartGame_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q021(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcWriter___Observers_StartGame_2166136261()", ""); } catch { }
    }
    public static void P022(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcLogic___StartGame_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q022(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcLogic___StartGame_2166136261()", ""); } catch { }
    }
    public static void P023(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcReader___Observers_StartGame_2166136261(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q023(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcReader___Observers_StartGame_2166136261(PooledReader,Channel)", ""); } catch { }
    }
    public static void P024(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0, int __1, bool __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcWriter___Observers_NotifyPlayerScore_2864061566(NetworkObject,int,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0) + ";" + "arg1=" + Scalar(__1) + ";" + "arg2=" + Scalar(__2)); } catch { }
    }
    public static void Q024(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcWriter___Observers_NotifyPlayerScore_2864061566(NetworkObject,int,bool)", ""); } catch { }
    }
    public static void P025(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0, int __1, bool __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcLogic___NotifyPlayerScore_2864061566(NetworkObject,int,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0) + ";" + "arg1=" + Scalar(__1) + ";" + "arg2=" + Scalar(__2)); } catch { }
    }
    public static void Q025(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcLogic___NotifyPlayerScore_2864061566(NetworkObject,int,bool)", ""); } catch { }
    }
    public static void P026(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcReader___Observers_NotifyPlayerScore_2864061566(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q026(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcReader___Observers_NotifyPlayerScore_2864061566(PooledReader,Channel)", ""); } catch { }
    }
    public static void P027(out long __state, BlackjackGameController __instance, bool __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcWriter___Observers_SetRoundEnded_1140765316(bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q027(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcWriter___Observers_SetRoundEnded_1140765316(bool)", ""); } catch { }
    }
    public static void P028(out long __state, BlackjackGameController __instance, bool __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcLogic___SetRoundEnded_1140765316(bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q028(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcLogic___SetRoundEnded_1140765316(bool)", ""); } catch { }
    }
    public static void P029(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcReader___Observers_SetRoundEnded_1140765316(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q029(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcReader___Observers_SetRoundEnded_1140765316(PooledReader,Channel)", ""); } catch { }
    }
    public static void P030(out long __state, BlackjackGameController __instance, int __0, string __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcWriter___Observers_AddCardToPlayerHand_2801973956(int,string)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q030(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcWriter___Observers_AddCardToPlayerHand_2801973956(int,string)", ""); } catch { }
    }
    public static void P031(out long __state, BlackjackGameController __instance, int __0, string __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcLogic___AddCardToPlayerHand_2801973956(int,string)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q031(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcLogic___AddCardToPlayerHand_2801973956(int,string)", ""); } catch { }
    }
    public static void P032(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcReader___Observers_AddCardToPlayerHand_2801973956(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q032(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcReader___Observers_AddCardToPlayerHand_2801973956(PooledReader,Channel)", ""); } catch { }
    }
    public static void P033(out long __state, BlackjackGameController __instance, string __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcWriter___Observers_AddCardToDealerHand_3615296227(string)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q033(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcWriter___Observers_AddCardToDealerHand_3615296227(string)", ""); } catch { }
    }
    public static void P034(out long __state, BlackjackGameController __instance, string __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcLogic___AddCardToDealerHand_3615296227(string)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q034(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcLogic___AddCardToDealerHand_3615296227(string)", ""); } catch { }
    }
    public static void P035(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcReader___Observers_AddCardToDealerHand_3615296227(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q035(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcReader___Observers_AddCardToDealerHand_3615296227(PooledReader,Channel)", ""); } catch { }
    }
    public static void P036(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcWriter___Observers_EndGame_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q036(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcWriter___Observers_EndGame_2166136261()", ""); } catch { }
    }
    public static void P037(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcLogic___EndGame_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q037(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcLogic___EndGame_2166136261()", ""); } catch { }
    }
    public static void P038(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcReader___Observers_EndGame_2166136261(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q038(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcReader___Observers_EndGame_2166136261(PooledReader,Channel)", ""); } catch { }
    }
    public static void P039(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcWriter___Observers_AddPlayerToCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q039(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcWriter___Observers_AddPlayerToCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P040(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcLogic___AddPlayerToCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q040(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcLogic___AddPlayerToCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P041(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcReader___Observers_AddPlayerToCurrentRound_3323014238(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q041(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcReader___Observers_AddPlayerToCurrentRound_3323014238(PooledReader,Channel)", ""); } catch { }
    }
    public static void P042(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcWriter___Server_RequestRemovePlayerFromCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q042(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcWriter___Server_RequestRemovePlayerFromCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P043(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcLogic___RequestRemovePlayerFromCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q043(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcLogic___RequestRemovePlayerFromCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P044(out long __state, BlackjackGameController __instance, Il2CppFishNet.Connection.NetworkConnection __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcReader___Server_RequestRemovePlayerFromCurrentRound_3323014238(PooledReader,Channel,NetworkConnection)", "instance=" + Pointer(__instance) + ";" + "arg2=" + Pointer(__2)); } catch { }
    }
    public static void Q044(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcReader___Server_RequestRemovePlayerFromCurrentRound_3323014238(PooledReader,Channel,NetworkConnection)", ""); } catch { }
    }
    public static void P045(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcWriter___Observers_RemovePlayerFromCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q045(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcWriter___Observers_RemovePlayerFromCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P046(out long __state, BlackjackGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcLogic___RemovePlayerFromCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q046(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcLogic___RemovePlayerFromCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P047(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcReader___Observers_RemovePlayerFromCurrentRound_3323014238(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q047(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcReader___Observers_RemovePlayerFromCurrentRound_3323014238(PooledReader,Channel)", ""); } catch { }
    }
    public static void P048(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcWriter___Server_TryStartGame_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q048(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcWriter___Server_TryStartGame_2166136261()", ""); } catch { }
    }
    public static void P049(out long __state, BlackjackGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcLogic___TryStartGame_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q049(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcLogic___TryStartGame_2166136261()", ""); } catch { }
    }
    public static void P050(out long __state, BlackjackGameController __instance, Il2CppFishNet.Connection.NetworkConnection __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackGameController.RpcReader___Server_TryStartGame_2166136261(PooledReader,Channel,NetworkConnection)", "instance=" + Pointer(__instance) + ";" + "arg2=" + Pointer(__2)); } catch { }
    }
    public static void Q050(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackGameController.RpcReader___Server_TryStartGame_2166136261(PooledReader,Channel,NetworkConnection)", ""); } catch { }
    }
    public static void P051(out long __state, CardController __instance, string __0, PlayingCard.ECardSuit __1, PlayingCard.ECardValue __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.SendCardValue(string,ECardSuit,ECardValue)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1) + ";" + "arg2=" + Scalar(__2)); } catch { }
    }
    public static void Q051(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.SendCardValue(string,ECardSuit,ECardValue)", ""); } catch { }
    }
    public static void P052(out long __state, CardController __instance, string __0, PlayingCard.ECardSuit __1, PlayingCard.ECardValue __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.SetCardValue(string,ECardSuit,ECardValue)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1) + ";" + "arg2=" + Scalar(__2)); } catch { }
    }
    public static void Q052(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.SetCardValue(string,ECardSuit,ECardValue)", ""); } catch { }
    }
    public static void P053(out long __state, CardController __instance, string __0, bool __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.SendCardFaceUp(string,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q053(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.SendCardFaceUp(string,bool)", ""); } catch { }
    }
    public static void P054(out long __state, CardController __instance, string __0, bool __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.SetCardFaceUp(string,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q054(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.SetCardFaceUp(string,bool)", ""); } catch { }
    }
    public static void P055(out long __state, CardController __instance, string __0, PlayingCard.ECardSuit __1, PlayingCard.ECardValue __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcWriter___Server_SendCardValue_3709737967(string,ECardSuit,ECardValue)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1) + ";" + "arg2=" + Scalar(__2)); } catch { }
    }
    public static void Q055(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcWriter___Server_SendCardValue_3709737967(string,ECardSuit,ECardValue)", ""); } catch { }
    }
    public static void P056(out long __state, CardController __instance, string __0, PlayingCard.ECardSuit __1, PlayingCard.ECardValue __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcLogic___SendCardValue_3709737967(string,ECardSuit,ECardValue)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1) + ";" + "arg2=" + Scalar(__2)); } catch { }
    }
    public static void Q056(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcLogic___SendCardValue_3709737967(string,ECardSuit,ECardValue)", ""); } catch { }
    }
    public static void P057(out long __state, CardController __instance, Il2CppFishNet.Connection.NetworkConnection __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcReader___Server_SendCardValue_3709737967(PooledReader,Channel,NetworkConnection)", "instance=" + Pointer(__instance) + ";" + "arg2=" + Pointer(__2)); } catch { }
    }
    public static void Q057(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcReader___Server_SendCardValue_3709737967(PooledReader,Channel,NetworkConnection)", ""); } catch { }
    }
    public static void P058(out long __state, CardController __instance, string __0, PlayingCard.ECardSuit __1, PlayingCard.ECardValue __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcWriter___Observers_SetCardValue_3709737967(string,ECardSuit,ECardValue)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1) + ";" + "arg2=" + Scalar(__2)); } catch { }
    }
    public static void Q058(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcWriter___Observers_SetCardValue_3709737967(string,ECardSuit,ECardValue)", ""); } catch { }
    }
    public static void P059(out long __state, CardController __instance, string __0, PlayingCard.ECardSuit __1, PlayingCard.ECardValue __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcLogic___SetCardValue_3709737967(string,ECardSuit,ECardValue)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1) + ";" + "arg2=" + Scalar(__2)); } catch { }
    }
    public static void Q059(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcLogic___SetCardValue_3709737967(string,ECardSuit,ECardValue)", ""); } catch { }
    }
    public static void P060(out long __state, CardController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcReader___Observers_SetCardValue_3709737967(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q060(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcReader___Observers_SetCardValue_3709737967(PooledReader,Channel)", ""); } catch { }
    }
    public static void P061(out long __state, CardController __instance, string __0, bool __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcWriter___Server_SendCardFaceUp_310431262(string,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q061(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcWriter___Server_SendCardFaceUp_310431262(string,bool)", ""); } catch { }
    }
    public static void P062(out long __state, CardController __instance, string __0, bool __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcLogic___SendCardFaceUp_310431262(string,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q062(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcLogic___SendCardFaceUp_310431262(string,bool)", ""); } catch { }
    }
    public static void P063(out long __state, CardController __instance, Il2CppFishNet.Connection.NetworkConnection __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcReader___Server_SendCardFaceUp_310431262(PooledReader,Channel,NetworkConnection)", "instance=" + Pointer(__instance) + ";" + "arg2=" + Pointer(__2)); } catch { }
    }
    public static void Q063(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcReader___Server_SendCardFaceUp_310431262(PooledReader,Channel,NetworkConnection)", ""); } catch { }
    }
    public static void P064(out long __state, CardController __instance, string __0, bool __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcWriter___Observers_SetCardFaceUp_310431262(string,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q064(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcWriter___Observers_SetCardFaceUp_310431262(string,bool)", ""); } catch { }
    }
    public static void P065(out long __state, CardController __instance, string __0, bool __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcLogic___SetCardFaceUp_310431262(string,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q065(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcLogic___SetCardFaceUp_310431262(string,bool)", ""); } catch { }
    }
    public static void P066(out long __state, CardController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("CardController.RpcReader___Observers_SetCardFaceUp_310431262(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q066(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "CardController.RpcReader___Observers_SetCardFaceUp_310431262(PooledReader,Channel)", ""); } catch { }
    }
    public static void P067(out long __state, PlayingCard __instance, PlayingCard.ECardSuit __0, PlayingCard.ECardValue __1, bool __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("PlayingCard.SetCard(ECardSuit,ECardValue,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1) + ";" + "arg2=" + Scalar(__2)); } catch { }
    }
    public static void Q067(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "PlayingCard.SetCard(ECardSuit,ECardValue,bool)", ""); } catch { }
    }
    public static void P068(out long __state, PlayingCard __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("PlayingCard.ClearCard()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q068(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "PlayingCard.ClearCard()", ""); } catch { }
    }
    public static void P069(out long __state, PlayingCard __instance, bool __0, bool __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("PlayingCard.SetFaceUp(bool,bool)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q069(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "PlayingCard.SetFaceUp(bool,bool)", ""); } catch { }
    }
    public static void P070(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.Open()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q070(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.Open()", ""); } catch { }
    }
    public static void P071(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.OnClose()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q071(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.OnClose()", ""); } catch { }
    }
    public static void P072(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.Exit(ExitAction)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q072(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.Exit(ExitAction)", ""); } catch { }
    }
    public static void P073(out long __state, RTBGameController __instance, RTBGameController.EStage __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.SetStage(EStage)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q073(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.SetStage(EStage)", ""); } catch { }
    }
    public static void P074(out long __state, RTBGameController __instance, RTBGameController.EStage __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RunRound(EStage)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q074(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RunRound(EStage)", ""); } catch { }
    }
    public static void P075(out long __state, RTBGameController __instance, float __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.SetBetMultiplier(float)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q075(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.SetBetMultiplier(float)", ""); } catch { }
    }
    public static void P076(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.EndGame()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q076(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.EndGame()", ""); } catch { }
    }
    public static void P077(out long __state, RTBGameController __instance, bool __0, float __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RemoveLocalPlayerFromGame(bool,float)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Scalar(__1)); } catch { }
    }
    public static void Q077(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RemoveLocalPlayerFromGame(bool,float)", ""); } catch { }
    }
    public static void P078(out long __state, RTBGameController __instance, RTBGameController.EStage __0, PlayingCard.CardData __1)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.GetAnswerIndex(EStage,CardData)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0) + ";" + "arg1=" + Data(__1)); } catch { }
    }
    public static void Q078(long __state, float __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.GetAnswerIndex(EStage,CardData)", "result=" + Scalar(__result)); } catch { }
    }
    public static void P079(out long __state, RTBGameController __instance, float __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.NotifyAnswer(float)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q079(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.NotifyAnswer(float)", ""); } catch { }
    }
    public static void P080(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.QuestionDone()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q080(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.QuestionDone()", ""); } catch { }
    }
    public static void P081(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.ResetCards()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q081(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.ResetCards()", ""); } catch { }
    }
    public static void P082(out long __state, RTBGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.AddPlayerToCurrentRound(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q082(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.AddPlayerToCurrentRound(NetworkObject)", ""); } catch { }
    }
    public static void P083(out long __state, RTBGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RequestRemovePlayerFromCurrentRound(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q083(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RequestRemovePlayerFromCurrentRound(NetworkObject)", ""); } catch { }
    }
    public static void P084(out long __state, RTBGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RemovePlayerFromCurrentRound(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q084(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RemovePlayerFromCurrentRound(NetworkObject)", ""); } catch { }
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
    public static void P086(out long __state, RTBGameController __instance, float __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.SetLocalPlayerAnswer(float)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q086(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.SetLocalPlayerAnswer(float)", ""); } catch { }
    }
    public static void P087(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.ToggleLocalPlayerReady()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q087(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.ToggleLocalPlayerReady()", ""); } catch { }
    }
    public static void P088(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.TryNextStage()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q088(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.TryNextStage()", ""); } catch { }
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
    public static void P090(out long __state, RTBGameController.EStage __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.GetNetBetMultiplier(EStage)", "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q090(long __state, float __result)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.GetNetBetMultiplier(EStage)", "result=" + Scalar(__result)); } catch { }
    }
    public static void P091(out long __state, RTBGameController __instance, RTBGameController.EStage __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcWriter___Observers_SetStage_2502303021(EStage)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q091(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcWriter___Observers_SetStage_2502303021(EStage)", ""); } catch { }
    }
    public static void P092(out long __state, RTBGameController __instance, RTBGameController.EStage __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcLogic___SetStage_2502303021(EStage)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q092(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcLogic___SetStage_2502303021(EStage)", ""); } catch { }
    }
    public static void P093(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcReader___Observers_SetStage_2502303021(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q093(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcReader___Observers_SetStage_2502303021(PooledReader,Channel)", ""); } catch { }
    }
    public static void P094(out long __state, RTBGameController __instance, float __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcWriter___Observers_SetBetMultiplier_431000436(float)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q094(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcWriter___Observers_SetBetMultiplier_431000436(float)", ""); } catch { }
    }
    public static void P095(out long __state, RTBGameController __instance, float __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcLogic___SetBetMultiplier_431000436(float)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q095(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcLogic___SetBetMultiplier_431000436(float)", ""); } catch { }
    }
    public static void P096(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcReader___Observers_SetBetMultiplier_431000436(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q096(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcReader___Observers_SetBetMultiplier_431000436(PooledReader,Channel)", ""); } catch { }
    }
    public static void P097(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcWriter___Observers_EndGame_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q097(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcWriter___Observers_EndGame_2166136261()", ""); } catch { }
    }
    public static void P098(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcLogic___EndGame_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q098(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcLogic___EndGame_2166136261()", ""); } catch { }
    }
    public static void P099(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcReader___Observers_EndGame_2166136261(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q099(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcReader___Observers_EndGame_2166136261(PooledReader,Channel)", ""); } catch { }
    }
    public static void P100(out long __state, RTBGameController __instance, float __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcWriter___Observers_NotifyAnswer_431000436(float)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q100(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcWriter___Observers_NotifyAnswer_431000436(float)", ""); } catch { }
    }
    public static void P101(out long __state, RTBGameController __instance, float __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcLogic___NotifyAnswer_431000436(float)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q101(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcLogic___NotifyAnswer_431000436(float)", ""); } catch { }
    }
    public static void P102(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcReader___Observers_NotifyAnswer_431000436(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q102(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcReader___Observers_NotifyAnswer_431000436(PooledReader,Channel)", ""); } catch { }
    }
    public static void P103(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcWriter___Observers_QuestionDone_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q103(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcWriter___Observers_QuestionDone_2166136261()", ""); } catch { }
    }
    public static void P104(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcLogic___QuestionDone_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q104(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcLogic___QuestionDone_2166136261()", ""); } catch { }
    }
    public static void P105(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcReader___Observers_QuestionDone_2166136261(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q105(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcReader___Observers_QuestionDone_2166136261(PooledReader,Channel)", ""); } catch { }
    }
    public static void P106(out long __state, RTBGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcWriter___Observers_AddPlayerToCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q106(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcWriter___Observers_AddPlayerToCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P107(out long __state, RTBGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcLogic___AddPlayerToCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q107(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcLogic___AddPlayerToCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P108(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcReader___Observers_AddPlayerToCurrentRound_3323014238(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q108(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcReader___Observers_AddPlayerToCurrentRound_3323014238(PooledReader,Channel)", ""); } catch { }
    }
    public static void P109(out long __state, RTBGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcWriter___Server_RequestRemovePlayerFromCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q109(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcWriter___Server_RequestRemovePlayerFromCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P110(out long __state, RTBGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcLogic___RequestRemovePlayerFromCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q110(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcLogic___RequestRemovePlayerFromCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P111(out long __state, RTBGameController __instance, Il2CppFishNet.Connection.NetworkConnection __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcReader___Server_RequestRemovePlayerFromCurrentRound_3323014238(PooledReader,Channel,NetworkConnection)", "instance=" + Pointer(__instance) + ";" + "arg2=" + Pointer(__2)); } catch { }
    }
    public static void Q111(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcReader___Server_RequestRemovePlayerFromCurrentRound_3323014238(PooledReader,Channel,NetworkConnection)", ""); } catch { }
    }
    public static void P112(out long __state, RTBGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcWriter___Observers_RemovePlayerFromCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q112(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcWriter___Observers_RemovePlayerFromCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P113(out long __state, RTBGameController __instance, Il2CppFishNet.Object.NetworkObject __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcLogic___RemovePlayerFromCurrentRound_3323014238(NetworkObject)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Pointer(__0)); } catch { }
    }
    public static void Q113(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcLogic___RemovePlayerFromCurrentRound_3323014238(NetworkObject)", ""); } catch { }
    }
    public static void P114(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcReader___Observers_RemovePlayerFromCurrentRound_3323014238(PooledReader,Channel)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q114(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcReader___Observers_RemovePlayerFromCurrentRound_3323014238(PooledReader,Channel)", ""); } catch { }
    }
    public static void P115(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcWriter___Server_TryNextStage_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q115(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcWriter___Server_TryNextStage_2166136261()", ""); } catch { }
    }
    public static void P116(out long __state, RTBGameController __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcLogic___TryNextStage_2166136261()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q116(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcLogic___TryNextStage_2166136261()", ""); } catch { }
    }
    public static void P117(out long __state, RTBGameController __instance, Il2CppFishNet.Connection.NetworkConnection __2)
    {
        __state = 0;
        try { __state = TraceLog.Enter("RTBGameController.RpcReader___Server_TryNextStage_2166136261(PooledReader,Channel,NetworkConnection)", "instance=" + Pointer(__instance) + ";" + "arg2=" + Pointer(__2)); } catch { }
    }
    public static void Q117(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "RTBGameController.RpcReader___Server_TryNextStage_2166136261(PooledReader,Channel,NetworkConnection)", ""); } catch { }
    }
    public static void P118(out long __state, BlackjackInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackInterface.Open(BlackjackGameController)", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q118(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackInterface.Open(BlackjackGameController)", ""); } catch { }
    }
    public static void P119(out long __state, BlackjackInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackInterface.Close()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q119(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackInterface.Close()", ""); } catch { }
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
    public static void P123(out long __state, BlackjackInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackInterface.LocalPlayerExitRound()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q123(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackInterface.LocalPlayerExitRound()", ""); } catch { }
    }
    public static void P124(out long __state, BlackjackInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackInterface.ReadyButtonClicked()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q124(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackInterface.ReadyButtonClicked()", ""); } catch { }
    }
    public static void P125(out long __state, BlackjackInterface __instance)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackInterface.OnLocalPlayerBust()", "instance=" + Pointer(__instance)); } catch { }
    }
    public static void Q125(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackInterface.OnLocalPlayerBust()", ""); } catch { }
    }
    public static void P126(out long __state, BlackjackInterface __instance, BlackjackGameController.EPayoutType __0)
    {
        __state = 0;
        try { __state = TraceLog.Enter("BlackjackInterface.OnLocalPlayerRoundCompleted(EPayoutType)", "instance=" + Pointer(__instance) + ";" + "arg0=" + Scalar(__0)); } catch { }
    }
    public static void Q126(long __state)
    {
        try { if (__state != 0) TraceLog.Exit(__state, "BlackjackInterface.OnLocalPlayerRoundCompleted(EPayoutType)", ""); } catch { }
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
