namespace ScheduleI.ModMenu.Diagnostics;

internal static class CsvFormat
{
    internal const string Header = "seq,call_id,time_us,frame,thread,method,phase,rng_s0,rng_s1,rng_s2,rng_s3,detail";

    internal static string Escape(string text) => "\"" + text.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
}
