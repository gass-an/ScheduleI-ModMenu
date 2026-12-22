using ScheduleI.ModMenu.Casino.Slots;
using ScheduleI.ModMenu.Diagnostics;
using ScheduleI.ModMenu.Configuration;
using ScheduleI.ModMenu.Core;
using ScheduleI.ModMenu.Player;
using ScheduleI.ModMenu.World;
using SlotMode = ScheduleI.ModMenu.Casino.Slots.CasinoModes.Mode;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

// Reference sequences from the unsigned Xorshift128 step in Tools/Analyze.py.
Check(SlotRules.Predict(1, 2, 3, 4).SequenceEqual(new[] { 3, 1, 4 }), "RNG");
Check(SlotRules.Predict(uint.MaxValue, 0x80000000, 123, 456).SequenceEqual(new[] { 0, 4, 1 }), "RNG high bits");
try
{
    SlotRules.Predict(0, 0, 0, 0);
    throw new Exception("Zero state accepted");
}
catch (InvalidOperationException) { }

for (int i = 0; i < 216; i++)
{
    int[] symbols = { i / 36, i / 6 % 6, i % 6 };
    bool win = symbols.All(n => n <= 3) || symbols.Distinct().Count() == 1;
    Check(SlotRules.Wins(symbols) == win, $"Win {i}");
    Check(SlotRules.IsTripleSeven(symbols, 5) == (i == 215), $"Jackpot {i}");
}

Check(CsvFormat.Header == "seq,call_id,time_us,frame,thread,method,phase,rng_s0,rng_s1,rng_s2,rng_s3,detail", "CSV header");
Check(CsvFormat.Escape("a,\"b\"\r\nc") == "\"a,\"\"b\"\"  c\"", "CSV escaping");

string positionFile = Path.Combine(Path.GetTempPath(), "mod-menu-position-" + Guid.NewGuid().ToString("N") + ".txt");
try
{
    Check(!WindowPosition.TryLoad(positionFile, out _, out _), "Missing position");
    WindowPosition.Save(positionFile, 123.5f, 44.25f);
    Check(WindowPosition.TryLoad(positionFile, out float x, out float y) && x == 123.5f && y == 44.25f, "Position round trip");
    File.WriteAllText(positionFile, "NaN;44");
    Check(!WindowPosition.TryLoad(positionFile, out _, out _), "Non-finite position");
    File.WriteAllText(positionFile, "invalid");
    Check(!WindowPosition.TryLoad(positionFile, out _, out _), "Malformed position");
}
finally { if (File.Exists(positionFile)) File.Delete(positionFile); }

string shortcutFile = Path.Combine(Path.GetTempPath(), $"mod-menu-shortcuts-{Guid.NewGuid():N}.txt");
var bindings = new ShortcutBindings(new[] { "A", "B", "MouseBack", "MouseForward", "F8", "Escape" });
var captures = new List<(string Button, GameplayAction? Conflict)>();
GameplayAction? Press(string id, int frame = 0, bool open = false, bool focused = true) =>
    bindings.Poll(open, focused, frame, key => key == id, (button, conflict) => captures.Add((button, conflict)));
try
{
    bindings.Load(shortcutFile);
    Check(bindings.Empty && Press("A") == null, "No default shortcuts");
    Check(!bindings.TryBind(GameplayAction.ToggleFly, "F8", out _)
        && !bindings.TryBind(GameplayAction.ToggleFly, "Escape", out _), "Menu keys reserved");
    Check(bindings.TryBind(GameplayAction.ToggleFly, "A", out _)
        && bindings.TryBind(GameplayAction.ToggleNoclip, "MouseBack", out _)
        && bindings.TryBind(GameplayAction.ResetTime, "MouseForward", out _), "Keyboard and side buttons");
    Check(!bindings.TryBind(GameplayAction.ToggleFly, "MouseBack", out var duplicate)
        && duplicate == GameplayAction.ToggleNoclip && bindings[GameplayAction.ToggleFly] == "A",
        "Duplicate keeps both previous shortcuts");
    bindings.Save(shortcutFile);
    bindings.Remove(GameplayAction.ToggleFly);
    bindings.Load(shortcutFile);
    Check(Press("A") == GameplayAction.ToggleFly && Press("MouseBack") == GameplayAction.ToggleNoclip
        && Press("MouseForward") == GameplayAction.ResetTime, "Shortcut round trip");
    Check(Press("A", open: true) == null && Press("A", focused: false) == null, "Menu and focus gates");

    var solo = new SessionAccess();
    solo.Update(1, false);
    var player = new MovementSettings();
    void Dispatch(string button, int frame, bool open = false)
    {
        if (Press(button, frame, open) is GameplayAction action)
            GameplayActions.Run(action, solo, player, null);
    }
    Dispatch("A", 1, open: true);
    Check(player.Mode == MovementMode.Walk, "No flight shortcut while the menu is open");
    Dispatch("A", 2);
    Check(player.Mode == MovementMode.Fly && player.FlightStep(0, 1, false, false, 0.125f).forward > 0,
        "Keyboard shortcut enables forward flight after closing the menu");
    Dispatch("MouseBack", 3);
    Check(player.Mode == MovementMode.Noclip && player.FlightStep(1, 0, true, false, 0.125f) is { right: > 0, up: > 0 },
        "Mouse shortcut switches to noclip with horizontal and vertical motion");
    Dispatch("MouseBack", 4);
    Check(player.Mode == MovementMode.Walk, "Second mouse press restores walking");

    bindings.BeginCapture(GameplayAction.WalkUp, 1);
    Check(Press("MouseBack", 1, open: true) == null && captures.Count == 0 && bindings.BlockMenuClick(1),
        "Opening click ignored");
    Check(Press("A", 2, open: true) == null && captures.Single() == ("A", GameplayAction.ToggleFly)
        && bindings[GameplayAction.WalkUp] == null && bindings.Capturing == null, "Capture detects existing shortcut");
    bindings.BeginCapture(GameplayAction.ToggleNoclip, 3);
    Check(Press("B", 4, open: true) == null && bindings.BlockMenuClick(4) && Press("B", 4) == null
        && captures.Count == 2 && bindings[GameplayAction.ToggleNoclip] == "B", "Consume captured button");
    Check(!bindings.BlockMenuClick(5) && Press("B", 5) == GameplayAction.ToggleNoclip, "Next press allowed");
    bindings.BeginCapture(GameplayAction.ResetPlayer, 6);
    Check(Press("A", 7, open: true, focused: false) == null && bindings.Capturing == null
        && bindings[GameplayAction.ResetPlayer] == null, "Focus loss cancels capture");
    bindings.BeginCapture(GameplayAction.ResetPlayer, 8);
    Check(Press("A", 9) == null && bindings.Capturing == null && captures.Count == 2, "Closing cancels capture");
    bindings.Remove(GameplayAction.ToggleNoclip);
    bindings.TryBind(GameplayAction.ToggleFly, "B", out _);
    bindings.Save(shortcutFile);
    File.AppendAllLines(shortcutFile, new[] { "WalkUp=B", "WalkDown=Escape", "JumpUp=F8", "TimeUp=Invalid",
        "ResetTime=A", "1=A", "Unknown=A", "Fly", "FlightDown=MouseBack" });
    bindings.Load(shortcutFile);
    Check(bindings[GameplayAction.ToggleNoclip] == null && Press("A") == null
        && bindings[GameplayAction.ToggleFly] == "B" && bindings[GameplayAction.ResetTime] == "MouseForward"
        && bindings[GameplayAction.FlightDown] == "MouseBack", "Removed, replaced and recovered shortcuts");
    Check(bindings[GameplayAction.WalkUp] == null && bindings[GameplayAction.WalkDown] == null
        && bindings[GameplayAction.JumpUp] == null && bindings[GameplayAction.TimeUp] == null, "Invalid bindings ignored");

    bindings = new ShortcutBindings(new[] { "A", "B", "MouseLeft", "MouseBack", "MouseForward", "F8", "Escape" });
    Check(bindings.TryBind(GameplayAction.ToggleMenu, "MouseBack", out _)
        && bindings.TryBind(GameplayAction.CasinoNormal, "A", out _)
        && bindings.TryBind(GameplayAction.CasinoGains, "B", out _)
        && bindings.TryBind(GameplayAction.CasinoJackpot, "MouseForward", out _)
        && bindings.TryBind(GameplayAction.ToggleCasinoTarget, "MouseLeft", out _), "Menu and casino bindings");
    Check(!bindings.TryBind(GameplayAction.ToggleMenu, "F8", out _)
        && !bindings.TryBind(GameplayAction.ToggleMenu, "Escape", out _)
        && !bindings.TryBind(GameplayAction.ToggleMenu, "B", out var reserved) && reserved == GameplayAction.CasinoGains,
        "Reserved menu keys and conflicts");
    bindings.Save(shortcutFile);
    bindings.Remove(GameplayAction.ToggleMenu);
    bindings.Load(shortcutFile);
    Check(Press("MouseBack", 10) == GameplayAction.ToggleMenu && bindings.BlockMenuClick(10)
        && Press("MouseBack", 10, true) == null && Press("MouseBack", 11, true) == GameplayAction.ToggleMenu,
        "Custom menu opens and closes once per press");
    Check(Press("MouseForward", 12, true) == null && Press("MouseBack", 13, focused: false) == null,
        "Casino disabled in menu, menu shortcut disabled without focus");
    bindings.BeginCapture(GameplayAction.CasinoNormal, 14);
    Check(Press("MouseBack", 15, true) == null && captures.Last() == ("MouseBack", GameplayAction.ToggleMenu)
        && bindings[GameplayAction.CasinoNormal] == "A", "Capture takes priority over custom menu button");
    bindings.BeginCapture(GameplayAction.ToggleMenu, 16);
    Check(Press("MouseBack", 17, true) == null && bindings.BlockMenuClick(17) && Press("MouseBack", 17) == null,
        "Rebinding the menu does not toggle it");

    SlotMode mode = SlotMode.Normal;
    void CasinoPress(string button, int frame)
    {
        var action = Press(button, frame) ?? throw new Exception("Missing casino shortcut");
        mode = CasinoModes.SelectMode(mode, action) ?? mode;
    }
    CasinoPress("MouseLeft", 18);
    Check(mode == SlotMode.Normal, "Target unavailable in normal mode");
    CasinoPress("B", 19);
    Check(mode == SlotMode.Me, "Gains defaults to local host");
    CasinoPress("MouseLeft", 20);
    CasinoPress("MouseForward", 21);
    Check(mode == SlotMode.JackpotEveryone, "Jackpot keeps the target");
    CasinoPress("MouseLeft", 22);
    Check(mode == SlotMode.JackpotMe, "Toggle keeps jackpot");
    CasinoPress("A", 23);
    Check(mode == SlotMode.Normal && CasinoModes.SelectMode(mode, GameplayAction.ToggleMenu) == null,
        "Normal mode, unrelated shortcut ignored");
}
finally
{
    File.Delete(shortcutFile);
    File.Delete(shortcutFile + ".tmp");
}

string movementFile = Path.Combine(Path.GetTempPath(), $"mod-menu-movement-{Guid.NewGuid():N}.txt");
try
{
    MovementSettings LoadMovement()
    {
        var settings = new MovementSettings();
        MovementPreferences.Initialize(movementFile, settings, message => throw new Exception(message));
        return settings;
    }
    var preferences = LoadMovement();
    Check(!preferences.Modified && !File.Exists(movementFile), "Missing preferences use defaults");
    preferences.Mode = MovementMode.Noclip;
    preferences.SetWalk(1.75f);
    preferences.SetFlight(16);
    preferences.SetJump(2.25f);
    var saved = File.ReadAllText(movementFile);
    Check(saved.Contains("WalkMultiplier=1.75") && !saved.Contains("Noclip"), "Invariant, numeric preferences only");
    preferences.Mode = MovementMode.Walk;
    var nextSession = LoadMovement();
    Check(nextSession.Mode == MovementMode.Walk && nextSession.WalkMultiplier == 1.75f
        && nextSession.FlightSpeed == 16 && nextSession.Jump.Multiplier == 2.25f, "Restore in walk mode");
    var host = new SessionAccess();
    host.Update(1, false);
    GameplayActions.Run(GameplayAction.JumpUp, host, nextSession, null);
    Check(LoadMovement().Jump.Multiplier == 2.5f, "Save shortcut adjustment");
    GameplayActions.Run(GameplayAction.ResetPlayer, host, nextSession, null);
    Check(!LoadMovement().Modified, "Explicit reset also restores saved defaults");
    File.WriteAllLines(movementFile, new[] { "WalkMultiplier=NaN", "FlightSpeed=200", "JumpMultiplier=1.5",
        "Mode=Fly", "invalid", "WalkMultiplier=1,25", "JumpMultiplier=Infinity" });
    var recovered = LoadMovement();
    Check(recovered.Mode == MovementMode.Walk && recovered.WalkMultiplier == 1
        && recovered.FlightSpeed == MovementSettings.MaxFlight && recovered.Jump.Multiplier == 1.5f,
        "Ignore malformed preferences and bound valid values independently");
}
finally
{
    File.Delete(movementFile);
    File.Delete(movementFile + ".tmp");
}

var access = new SessionAccess();
access.SetConsent(true);
Check(!access.CanEdit, "Guest cannot grant authority");
access.Update(1, false);
Check(access.CanEdit && !access.IsCoop, "Solo host");
access.Update(2, false);
Check(access.IsCoop && !access.CanEdit, "Guest joined, consent required");
access.SetConsent(true);
access.Update(2, true);
Check(access.CanEdit, "Confirmed party");
access.Update(2, false);
Check(!access.CanEdit, "Guest replaced between frames");
access.SetConsent(true);
access.Update(3, false);
Check(!access.CanEdit, "New guest requires consent");
access.Update(2, false);
access.SetConsent(true);
access.SetConsent(false);
Check(!access.CanEdit, "Consent revoked");
access.SetConsent(true);
access.Update(0, false);
Check(!access.CanEdit, "Disconnected");
access.Update(2, true);
Check(!access.CanEdit, "No consent across sessions");

var controls = new MovementSettings();
var clock = new ClockRate();
clock.Observe(1.5f);
void Run(GameplayAction action) => GameplayActions.Run(action, access, controls, clock);
foreach (var action in Enum.GetValues<GameplayAction>())
{
    Run(action);
    Check(controls.Mode == MovementMode.Walk && controls.WalkMultiplier == 1
        && controls.FlightSpeed == MovementSettings.DefaultFlight && !controls.Jump.Active
        && clock.Value == 1.5f, $"No action without consent: {action}");
}
access.SetConsent(true);
Run(GameplayAction.ToggleFly);
Check(controls.Mode == MovementMode.Fly, "Fly shortcut");
Run(GameplayAction.ToggleNoclip);
Check(controls.Mode == MovementMode.Noclip, "Switch directly to noclip");
Run(GameplayAction.ToggleNoclip);
Check(controls.Mode == MovementMode.Walk, "Exit noclip");
Run(GameplayAction.WalkUp);
Run(GameplayAction.FlightUp);
Run(GameplayAction.JumpUp);
Check(controls.WalkMultiplier == 1.25f && controls.FlightSpeed == 9 && controls.Jump.Multiplier == 1.25f,
    "Increase movement settings");
Run(GameplayAction.WalkDown);
Run(GameplayAction.FlightDown);
Run(GameplayAction.JumpDown);
Check(controls.WalkMultiplier == 1 && controls.FlightSpeed == 8 && controls.Jump.Multiplier == 1,
    "Decrease movement settings");
Run(GameplayAction.JumpDown);
Run(GameplayAction.ToggleFly);
Run(GameplayAction.ResetPlayer);
Check(!controls.Jump.Active && controls.Mode == MovementMode.Walk, "Reset player shortcut");
Run(GameplayAction.ToggleFreeze);
Run(GameplayAction.TimeUp);
Check(clock.Value == 0 && clock.Speed == 1.75f, "Frozen speed shortcut");
Run(GameplayAction.ToggleFreeze);
Run(GameplayAction.TimeDown);
Run(GameplayAction.TimeDown);
Check(clock.Value == 1.25f, "Resume and decrease time");
Run(GameplayAction.ResetTime);
Check(clock.Value == 1.5f, "Restore initial time rate");
GameplayActions.Run(GameplayAction.ToggleFreeze, access, controls, null);
GameplayActions.Run(GameplayAction.JumpUp, access, null, clock);
Check(clock.Value == 1.5f && !controls.Jump.Active, "Unavailable action ignored");
access.Update(2, false);
Run(GameplayAction.ToggleFreeze);
Run(GameplayAction.ToggleFly);
Check(!clock.Frozen && controls.Mode == MovementMode.Walk, "Replacement invalidates shortcuts");

var capsule = ExitCapsule.Create(0.35f, 1.85f, 0.04f, 1, 1, 1);
Check(capsule.Radius == 0.35f && Math.Abs(capsule.Bottom + 0.535f) < 0.0001f
    && Math.Abs(capsule.Top - 0.575f) < 0.0001f, "Player capsule and floor clearance");
Check(ExitCapsule.Create(0.5f, 2, 0.1f, -1, 0.5f, 2) == new ExitCapsule(1, 0, 0), "Short capsule");
Check(ExitCapsule.Create(0.5f, 2, 0, -2, -2, 1) == new ExitCapsule(1, -1, 1), "Scaled capsule");

var movement = new MovementSettings();
Check(movement.FlightStep(1, 0, true, false, 1) == default, "Flight off by default");
movement.SetWalk(float.NaN);
movement.SetFlight(float.PositiveInfinity);
Check(movement.WalkMultiplier == 1 && movement.FlightSpeed == MovementSettings.DefaultFlight, "Invalid speed");
movement.SetWalk(-1);
movement.SetFlight(100);
Check(movement.WalkMultiplier == MovementSettings.MinWalk && movement.FlightSpeed == MovementSettings.MaxFlight, "Speed bounds");
movement.SetWalk(100);
movement.SetFlight(0);
Check(movement.WalkMultiplier == MovementSettings.MaxWalk && movement.FlightSpeed == MovementSettings.MinFlight, "Opposite bounds");
movement.Mode = MovementMode.Fly;
movement.SetFlight(10);
var (right, up, forward) = movement.FlightStep(1, 1, true, false, 0.2f);
Check(Math.Abs(right * right + up * up + forward * forward - 4) < 0.0001f, "No diagonal speed bonus");
Check(right > 0 && right == up && up == forward, "Flight axes");
Check(movement.FlightStep(0, 0.5f, true, true, 0.2f) == (0f, 0f, 1f), "Analog and opposite inputs");
movement.Mode = MovementMode.Noclip;
Check(movement.FlightStep(0, 0, false, true, 0.1f) == (0f, -1f, 0f), "Noclip descent");
Check(movement.FlightStep(0, 1, true, false, 0) == default, "Paused movement");
var jump = movement.Jump;
Check(jump.Multiplier == 1 && !jump.Active, "Default jump");
jump.Set(0);
Check(jump.Multiplier == 0.25f, "Minimum jump");
jump.Set(20);
Check(jump.Multiplier == 5, "Maximum jump");
jump.Set(float.NaN);
Check(!jump.Active, "Invalid jump");
float impulse = 1.5f;
for (int step = 1; step <= 20; step++)
{
    jump.Set(step * 0.25f);
    jump.Apply(impulse, value => impulse = value);
    Check(Math.Abs(MathF.Pow(impulse / 1.5f, 2) - step * 0.25f) < 0.00001f, "Height to impulse");
    jump.Apply(impulse, _ => throw new Exception("Repeated jump write"));
}
movement.Reset();
jump.Apply(impulse, value => impulse = value);
Check(impulse == 1.5f && !jump.Active, "Reset original jump");
jump.Set(4);
jump.Apply(impulse, value => impulse = value);
jump.Set(1);
jump.Apply(2f, _ => throw new Exception("External jump overwritten"));
Check(!jump.Active, "External jump wins");
foreach (bool written in new[] { false, true })
{
    impulse = 1.5f;
    jump.Set(4);
    jump.Apply(impulse, value => impulse = value);
    jump.Set(1);
    try
    {
        jump.Apply(impulse, value =>
        {
            if (written) impulse = value;
            throw new IOException("Simulated write failure");
        });
    }
    catch (IOException) { }
    Check(jump.Active, "Retain jump state for cleanup");
    jump.Apply(impulse, value => impulse = value);
    Check(impulse == 1.5f && !jump.Active, "Retry jump restoration");
}
Check(movement.Mode == MovementMode.Walk && movement.WalkMultiplier == 1
    && movement.FlightSpeed == MovementSettings.DefaultFlight, "Movement reset");

foreach (var mode in Enum.GetValues<MovementMode>())
{
    movement.Mode = mode;
    movement.SetWalk(2);
    movement.SetFlight(14);
    jump.Set(4);
    impulse = 1.5f;
    jump.Apply(impulse, value => impulse = value);
    Check(impulse == 3, "Apply selected jump");
    jump.Apply(impulse, value => impulse = value, suspended: true);
    Check(impulse == 1.5f && !jump.Applied && movement.Modified && jump.Multiplier == 4
        && movement.Mode == mode && movement.WalkMultiplier == 2 && movement.FlightSpeed == 14,
        $"Suspension preserves {mode} and all multipliers");
    impulse = 1.25f;
    jump.Apply(impulse, _ => throw new Exception("Write while suspended"), suspended: true);
    jump.Apply(impulse, value => impulse = value);
    Check(impulse == 2.5f, "Reapply jump using the new character's base");
    jump.Apply(0.75f, _ => throw new Exception("External jump overwritten during suspension"), suspended: true);
    Check(!jump.Applied && jump.Multiplier == 4, "Retain requested height after an external change");
    movement.Reset();
    Check(!movement.Modified && !jump.Active, "Explicit reset cancels pending resumption");
}
foreach (var mode in new[] { MovementMode.Fly, MovementMode.Noclip })
{
    movement.Mode = mode;
    Check(movement.Modified, $"Monitor {mode} even at default speeds");
    movement.Reset();
}
movement.SetFlight(16);
Check(movement.Modified, "Monitor a flight speed selected while walking");
movement.Reset();
jump.Set(4);
impulse = 1;
jump.Apply(impulse, value => impulse = value);
try { jump.Apply(impulse, _ => throw new IOException(), suspended: true); }
catch (IOException) { }
Check(jump.Applied && jump.Multiplier == 4, "Interrupted suspension retains restoration state");
jump.Apply(impulse, value => impulse = value, suspended: true);
Check(!jump.Applied && impulse == 1 && jump.Multiplier == 4, "Retry temporary restoration");
movement.Reset();

var weather = new WeatherSelection(new[] { "clear", "foggy", "foggy", "", "heavyrain" }, "foggy");
Check(weather.Count == 3 && weather.Selected == "foggy", "Select the current native weather sequence");
weather.Cycle(1);
Check(weather.Selected == "heavyrain", "Next weather sequence");
weather.Cycle(1);
Check(weather.Selected == "clear", "Wrap weather choices");
weather.Cycle(-1);
Check(weather.Selected == "heavyrain", "Previous weather sequence");
var tutorial = new WeatherSelection(new[] { "tutorial" }, "clear");
tutorial.Cycle(-1);
Check(tutorial.Count == 1 && tutorial.Selected == "tutorial", "Only the scene's sequences are offered");
var emptyWeather = new WeatherSelection(Array.Empty<string>(), null);
emptyWeather.Cycle(1);
Check(emptyWeather.Selected == null, "No invented weather when the scene has no sequences");
Check(WeatherSelection.Describe("Clear", "Foggy", 0.5f).Contains("Brouillard")
    && WeatherSelection.Describe("Clear", "Foggy", 0) == "Ciel dégagé"
    && WeatherSelection.Describe("Clear", "Foggy", 1) == "Brouillard"
    && WeatherSelection.Describe("Other", null, 0) == "Other", "Observe active and neighbouring profiles");

Check(ClockRules.Format(7) == "00:07" && ClockRules.Format(2359) == "23:59", "HH:mm");
Check(!ClockRules.IsEndOfNight(359) && ClockRules.IsEndOfNight(400)
    && ClockRules.IsEndOfNight(600) && !ClockRules.IsEndOfNight(601), "Night boundaries");
foreach (int invalid in new[] { -1, 60, 1260, 2360, 2400 })
    Check(!ClockRules.IsValid(invalid) && ClockRules.Format(invalid) == "--:--", "Invalid time");
int[] steps = { -60, -10, -1, 1, 10, 60 };
for (int minute = 0; minute < 1440; minute++)
{
    int time = minute / 60 * 100 + minute % 60;
    int next = (minute + 1) % 1440;
    Check(ClockRules.IsValid(time) && ClockRules.Shift(time, 1) == next / 60 * 100 + next % 60, $"Minute {time}");
    foreach (int step in steps)
        Check(ClockRules.Shift(ClockRules.Shift(time, step), -step) == time, $"Round trip {time}, {step}");
}
Check(ClockRules.Shift(0, -1) == 2359 && ClockRules.Shift(2350, 20) == 10, "Midnight");

var rate = new ClockRate();
rate.Observe(1.5f);
Check(!rate.Active, "Observed rate does not request a write");
rate.SetSpeed(3);
Check(rate.Active, "Pending rate survives menu close");
rate.MarkApplied();
rate.ToggleFreeze();
Check(rate.Frozen && rate.Value == 0, "Frozen clock");
rate.MarkApplied();
rate.Observe(0);
Check(rate.RestoreValue(0) == 1.5f && rate.RestoreValue(2) == null, "Restore only our own changes");
Check(rate.RestoreValue(0) == 1.5f && rate.RestoreValue(1.5f) == null, "Retry after failed or completed write");
rate.ToggleFreeze();
Check(rate.Value == 3, "Resume selected rate");
rate.ToggleFreeze();
rate.SetSpeed(0.5f);
Check(rate.Value == 0, "Edit while frozen");
rate.ToggleFreeze();
Check(rate.Value == 0.5f, "Resume edited rate");
rate.Reset();
Check(rate.Value == 1.5f && rate.Active, "Original non-default rate pending");
rate.MarkApplied();
Check(!rate.Active, "Restored rate no longer needs monitoring");
rate.Observe(2);
rate.SetSpeed(float.NaN);
Check(rate.Value == 2 && rate.RestoreValue(2) == null, "External rate wins");
rate.SetSpeed(-1);
Check(rate.Value == ClockRate.Min, "Time lower bound");
rate.SetSpeed(100);
Check(rate.Value == ClockRate.Max, "Time upper bound");
rate.Observe(0);
rate.ToggleFreeze();
Check(rate.Value == 1, "Resume originally paused clock");
rate.MarkApplied();
Check(rate.RestoreValue(1) == 0, "Restore original pause");
Console.WriteLine("OK - RNG, 216 combinations, CSV, menu, shortcuts, casino, session, preferences, movement, suspension, jump, noclip capsule, 1440 minutes, clock rate, weather");
