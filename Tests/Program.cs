using ScheduleI.ModMenu.Casino.Slots;
using ScheduleI.ModMenu.Diagnostics;
using ScheduleI.ModMenu.Configuration;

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
Console.WriteLine("OK - RNG, 216 combinations, CSV, menu position");
