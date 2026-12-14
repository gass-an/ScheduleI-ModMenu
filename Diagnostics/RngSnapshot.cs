namespace ScheduleI.ModMenu.Diagnostics;

internal static class RngSnapshot
{
    public static string Capture()
    {
        var s = UnityEngine.Random.state;
        return $"{unchecked((uint)s.s0):X8},{unchecked((uint)s.s1):X8},{unchecked((uint)s.s2):X8},{unchecked((uint)s.s3):X8}";
    }
}
