using System.Globalization;

namespace ScheduleI.ModMenu.Configuration;

internal static class WindowPosition
{
    public static bool TryLoad(string path, out float x, out float y)
    {
        x = y = 0;
        if (!File.Exists(path)) return false;
        try
        {
            string[] parts = File.ReadAllText(path).Split(';');
            return parts.Length == 2
                && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                && float.IsFinite(x) && float.IsFinite(y);
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    public static void Save(string path, float x, float y)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, x.ToString("R", CultureInfo.InvariantCulture) + ";" + y.ToString("R", CultureInfo.InvariantCulture));
    }
}
