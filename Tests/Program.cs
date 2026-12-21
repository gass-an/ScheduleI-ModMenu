using ScheduleI.ModMenu.Casino.Slots;
using ScheduleI.ModMenu.Diagnostics;
using ScheduleI.ModMenu.Configuration;
using ScheduleI.ModMenu.Core;
using ScheduleI.ModMenu.Player;
using ScheduleI.ModMenu.World;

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
movement.Reset();
Check(movement.Mode == MovementMode.Walk && movement.WalkMultiplier == 1
    && movement.FlightSpeed == MovementSettings.DefaultFlight, "Movement reset");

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
Console.WriteLine("OK - RNG, 216 combinations, CSV, menu position, session, movement, noclip capsule, 1440 minutes, clock rate");
