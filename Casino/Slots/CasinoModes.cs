using ScheduleI.ModMenu.Diagnostics;
using System.Reflection;
using Il2CppScheduleOne.Casino;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using URandom = UnityEngine.Random;

namespace ScheduleI.ModMenu.Casino.Slots;

// Only operates on the fictional slot machines in a private test game.
internal static class CasinoModes
{
    internal enum Mode { Normal, Me, Everyone, JackpotMe, JackpotEveryone }
    private static Mode mode = Mode.Normal;
    private static readonly HashSet<string> Installed = new();
    private static readonly PropertyInfo? ServerProperty = typeof(SlotMachine).GetProperty(
        "IsServerInitialized", BindingFlags.Public | BindingFlags.Instance);
    private static Action<string>? log;
    private static int mainThread;
    private static int localAdjusted, allAdjusted, localJackpots, allJackpots;
    private static string last = "Aucune interaction";
    [ThreadStatic] private static Spin? current;
    [ThreadStatic] private static LocalInteraction? local;
    private sealed class LocalInteraction
    {
        public long Id;
        public int Frame;
        public IntPtr Machine;
        public LocalInteraction? Parent;
    }

    private sealed class Spin
    {
        public long Id;
        public int Frame, Count;
        public bool Replace, Corrected;
        public IntPtr Machine;
        public Mode SelectedMode;
        public int[] Predicted = Array.Empty<int>();
        public Spin? Parent;
    }

    private static bool IsMe(Mode value) => value == Mode.Me || value == Mode.JackpotMe;
    private static bool IsJackpot(Mode value) => value == Mode.JackpotMe || value == Mode.JackpotEveryone;
    private static bool IsEveryone(Mode value) => value == Mode.Everyone || value == Mode.JackpotEveryone;
    public static void MarkHook(string name) => Installed.Add(name);
    private static bool MeReady => EveryoneReady && Installed.Contains("HandleInteracted");
    private static bool EveryoneReady => ServerProperty != null && Installed.Contains("RpcLogic___SendStartSpin_2681120339") && Installed.Contains("GetRandomSymbol") && Installed.Contains("RpcLogic___StartSpin_2659526290");
    public static void Initialize(Action<string> logger)
    {
        log = logger;
        mainThread = Environment.CurrentManagedThreadId;
        mode = Mode.Normal;
        Say($"Casino modes: Normal par defaut. Moi disponible={MeReady}; Tous disponible={EveryoneReady}. F6/F7/F9 gains, F10/F11 jackpots, F8 menu.");
    }
    internal static void Say(string text) { try { log?.Invoke(text); } catch { } }
    private static bool IsServer(SlotMachine machine) => ServerProperty?.GetValue(machine) is true;
    private static bool MainThread => Environment.CurrentManagedThreadId == mainThread;
    internal static void SetMode(Mode value)
    {
        if ((IsMe(value) && !MeReady) || (IsEveryone(value) && !EveryoneReady))
        { last = "Mode indisponible : hook ou autorite serveur"; return; }
        mode = value;
        last = "Mode : " + ModeName(value);
        Say(last);
    }
    internal static string ModeName(Mode value) => value switch { Mode.Me => "Moi (gains forces)", Mode.Everyone => "Tous (gains forces)", Mode.JackpotMe => "Jackpot Moi", Mode.JackpotEveryone => "Jackpot Tous", _ => "Normal" };

    public static void Update()
    {
        if (local != null && local.Frame != Time.frameCount) local = null;
        if (current != null && current.Frame != Time.frameCount)
        {
            current = null;
            SetMode(Mode.Normal);
            Say("Scope de tirage incomplet : retour au mode normal.");
        }
    }

    internal static Mode CurrentMode => mode;
    internal static string Last => last;
    internal static int LocalAdjusted => localAdjusted;
    internal static int AllAdjusted => allAdjusted;
    internal static int LocalJackpots => localJackpots;
    internal static int AllJackpots => allJackpots;

    // The game uses a global Xorshift128. Copy the four words, never write Random.state.
    private static int[] Predict()
    {
        var s = URandom.state;
        return SlotRules.Predict(unchecked((uint)s.s0), unchecked((uint)s.s1),
            unchecked((uint)s.s2), unchecked((uint)s.s3));
    }
    private const int Seven = (int)SlotMachine.ESymbol.Seven;
    private static bool NeedsCorrection(Mode selected, int[] a) => IsJackpot(selected) ? !SlotRules.IsTripleSeven(a, Seven) : !SlotRules.Wins(a);
    private static SlotMachine.ESymbol Replacement(Mode selected, int i) => (SlotMachine.ESymbol)(IsJackpot(selected) ? Seven : i);
    private static string Show(int[] a) => string.Join("/", a.Select(v => ((SlotMachine.ESymbol)v).ToString()));
    private static void Fail(Exception ex)
    {
        mode=Mode.Normal; current=null; local=null; last="Erreur : retour Normal"; Say("Casino modes disabled: " + ex);
    }

    // Track the synchronous local interaction on the host. Never cancel the game method.
    public static void BeginLocal(SlotMachine machine, long id)
    {
        if (!IsMe(mode) || !MeReady || !MainThread) return;
        try
        {
            if (!IsServer(machine)) { last="Hote requis"; return; }
            local=new LocalInteraction { Id=id, Frame=Time.frameCount, Machine=machine.Pointer, Parent=local };
        }
        catch (Exception ex) { Fail(ex); }
    }
    public static void EndLocal(long id)
    {
        if (local != null && local.Id == id) local=local.Parent;
    }

    // Gain and jackpot modes select spins, but Me modes only select the host's synchronous
    // local interaction with this exact machine. Delayed/remote requests remain normal.
    public static void BeginServerSpin(SlotMachine machine, long id, int bet)
    {
        if (mode == Mode.Normal || !EveryoneReady || !MainThread || bet <= 0) return;
        try
        {
            if (!IsServer(machine)) { last="Hote requis"; return; }
            if (IsMe(mode) && (!MeReady || local == null || local.Frame != Time.frameCount || local.Machine != machine.Pointer)) return;
            var predicted=Predict();
            current=new Spin { Id=id, Frame=Time.frameCount, Machine=machine.Pointer, SelectedMode=mode, Predicted=predicted, Replace=NeedsCorrection(mode, predicted), Parent=current };
            long trace=TraceLog.Enter("SpinMode", "mode="+mode+";predicted="+Show(predicted)+";replace="+current.Replace);
            TraceLog.Exit(trace,"SpinMode");
        }
        catch (Exception ex) { Fail(ex); }
    }
    public static void AdjustSymbol(ref SlotMachine.ESymbol result)
    {
        var s=current;
        if (s==null || !MainThread || s.Count>=3) return;
        try
        {
            int i=s.Count++;
            if ((int)result != s.Predicted[i])
            {
                // Unexpected RNG sequencing: log it. Do not assume future winning predictions.
                Say($"RNG mismatch on server spin {s.Id}, symbol {i}: expected {s.Predicted[i]}, actual {(int)result}");
                if (!IsJackpot(s.SelectedMode)) { mode=Mode.Normal; last="Prediction divergente : Normal"; }
            }
            if (s.Replace || IsJackpot(s.SelectedMode))
            {
                var desired=Replacement(s.SelectedMode, i);
                if (result != desired) { result=desired; s.Corrected=true; }
            }
        }
        catch (Exception ex) { Fail(ex); }
    }
    // Verify the final array on whichever synchronous start/serialization hooks
    // are actually reached. This is a fallback if the observed sequence differed.
    public static void CheckCombination(SlotMachine machine, Il2CppStructArray<SlotMachine.ESymbol>? symbols)
    {
        var s=current;
        if (s==null || !MainThread || symbols==null) return;
        try
        {
            if (s.Machine != machine.Pointer || symbols.Length != 3) return;
            int[] actual = { (int)symbols[0], (int)symbols[1], (int)symbols[2] };
            if (!NeedsCorrection(s.SelectedMode, actual)) return;
            for (int i=0; i<3; i++) symbols[i]=Replacement(s.SelectedMode, i);
            s.Corrected=true;
            Say("Final array corrected: " + s.Id + "; previous=" + Show(actual));
        }
        catch (Exception ex) { Fail(ex); }
    }
    public static void EndServerSpin(long id)
    {
        var s=current;
        if (s==null || s.Id!=id) return;
        current=s.Parent;
        if (s.Corrected)
        {
            if (s.SelectedMode == Mode.JackpotMe) localJackpots++;
            else if (s.SelectedMode == Mode.JackpotEveryone) allJackpots++;
            else if (s.SelectedMode == Mode.Me) localAdjusted++;
            else allAdjusted++;
            last=IsJackpot(s.SelectedMode) ? "Jackpot corrige : Seven/Seven/Seven" : "Gain corrige : Cherry/Lemon/Grape";
            Say("Server spin corrected: " + id + "; mode=" + s.SelectedMode + "; natural=" + Show(s.Predicted));
        }
        if (s.Count!=0 && s.Count!=3)
        {
            mode=Mode.Normal; last="Tirage incomplet : Normal";
            Say("Incomplete symbol sequence: " + s.Count);
        }
    }
    public static void Reset() { mode=Mode.Normal; current=null; local=null; }
}
