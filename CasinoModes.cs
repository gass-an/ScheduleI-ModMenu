using System.Reflection;
using Il2CppScheduleOne.Casino;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using URandom = UnityEngine.Random;

namespace CasinoRngDebugger;

// Only operates on the fictional slot machines in a private test game.
internal static class CasinoModes
{
    internal enum Mode { Normal, Me, Everyone, JackpotMe, JackpotEveryone }
    private static Mode mode = Mode.Normal;
    private static bool visible = true, guiFailed, inputFailed;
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
    private static void Say(string text) { try { log?.Invoke(text); } catch { } }
    private static bool IsServer(SlotMachine machine) => ServerProperty?.GetValue(machine) is true;
    private static bool MainThread => Environment.CurrentManagedThreadId == mainThread;
    private static void SetMode(Mode value)
    {
        if ((IsMe(value) && !MeReady) || (IsEveryone(value) && !EveryoneReady))
        { last = "Mode indisponible : hook ou autorite serveur"; return; }
        mode = value;
        last = "Mode : " + ModeName(value);
        Say(last);
    }
    private static string ModeName(Mode value) => value switch { Mode.Me => "Moi (gains forces)", Mode.Everyone => "Tous (gains forces)", Mode.JackpotMe => "Jackpot Moi", Mode.JackpotEveryone => "Jackpot Tous", _ => "Normal" };

    public static void Update()
    {
        if (local != null && local.Frame != Time.frameCount) local = null;
        if (current != null && current.Frame != Time.frameCount)
        {
            current = null;
            SetMode(Mode.Normal);
            Say("Scope de tirage incomplet : retour au mode normal.");
        }
        if (inputFailed) return;
        try
        {
            if (Input.GetKeyDown(KeyCode.F8)) visible = !visible;
            if (Input.GetKeyDown(KeyCode.F6)) SetMode(Mode.Normal);
            if (Input.GetKeyDown(KeyCode.F7)) SetMode(Mode.Me);
            if (Input.GetKeyDown(KeyCode.F9)) SetMode(Mode.Everyone);
            if (Input.GetKeyDown(KeyCode.F10)) SetMode(Mode.JackpotMe);
            if (Input.GetKeyDown(KeyCode.F11)) SetMode(Mode.JackpotEveryone);
        }
        catch (Exception ex) { inputFailed = true; Say("Raccourcis indisponibles : " + ex.Message); }
    }

    public static void Draw()
    {
        if (!visible || guiFailed) return;
        try
        {
            float x = Math.Max(8f, Screen.width - 382f), y = 16f;
            GUI.Box(new Rect(x,y,366,254), "Casino - Safe Spin / Jackpot v0.3.5");
            GUI.Label(new Rect(x+12,y+25,342,22), "Mode : " + ModeName(mode));
            if (GUI.Button(new Rect(x+12,y+51,108,29), "Normal [F6]")) SetMode(Mode.Normal);
            if (GUI.Button(new Rect(x+126,y+51,108,29), "Moi [F7]")) SetMode(Mode.Me);
            if (GUI.Button(new Rect(x+240,y+51,114,29), "Tous [F9]")) SetMode(Mode.Everyone);
            if (GUI.Button(new Rect(x+12,y+86,168,30), "Jackpot Moi [F10]")) SetMode(Mode.JackpotMe);
            if (GUI.Button(new Rect(x+186,y+86,168,30), "Jackpot Tous [F11]")) SetMode(Mode.JackpotEveryone);
            GUI.Label(new Rect(x+12,y+120,342,22), $"Corrections gains : Moi {localAdjusted} / Tous {allAdjusted}");
            GUI.Label(new Rect(x+12,y+142,342,22), $"Corrections jackpots : Moi {localJackpots} / Tous {allJackpots}");
            GUI.Label(new Rect(x+12,y+164,342,22), last);
            GUI.Label(new Rect(x+12,y+190,342,22), "F8 : afficher / masquer");
            GUI.Label(new Rect(x+12,y+215,342,22), "Hote/solo ; coop avec accord");
        }
        catch (Exception ex) { guiFailed = true; Say("Interface indisponible : " + ex.Message); }
    }

    // The game uses a global Xorshift128. Copy the four words, never write Random.state.
    private static int[] Predict()
    {
        var s = URandom.state;
        uint x=unchecked((uint)s.s0), y=unchecked((uint)s.s1), z=unchecked((uint)s.s2), w=unchecked((uint)s.s3);
        if ((x|y|z|w)==0) throw new InvalidOperationException("RNG state is zero");
        var result = new int[3];
        for (int i=0; i<3; i++)
        {
            uint t=x^(x<<11); x=y; y=z; z=w; w=w^(w>>19)^t^(t>>8);
            result[i]=(int)(w%6u);
        }
        return result;
    }
    // Validated mini-win: all three symbols are fruits (0..3). Bell/Seven triples also win.
    private static bool Wins(int[] a) => (a[0]<4 && a[1]<4 && a[2]<4) || (a[0]==a[1] && a[1]==a[2]);
    private const int Seven = (int)SlotMachine.ESymbol.Seven;
    private static bool IsTripleSeven(int[] a) => a[0]==Seven && a[1]==Seven && a[2]==Seven;
    private static bool NeedsCorrection(Mode selected, int[] a) => IsJackpot(selected) ? !IsTripleSeven(a) : !Wins(a);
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

