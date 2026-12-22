namespace ScheduleI.ModMenu.World;

internal sealed class WeatherSelection
{
    private readonly string[] ids;
    private int index;
    public string? Selected => ids.Length == 0 ? null : ids[index];
    public int Count => ids.Length;

    public WeatherSelection(IEnumerable<string> sequences, string? current)
    {
        ids = sequences.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToArray();
        index = Math.Max(0, Array.IndexOf(ids, current));
    }

    public void Cycle(int direction)
    {
        if (Count > 0) index = (index + Math.Sign(direction) + Count) % Count;
    }

    // Les libellés traduisent les identifiants de la scène. Ils ne définissent pas les choix.
    public static string Label(string id) => id.ToLowerInvariant() switch
    {
        "clear" => "Ciel dégagé",
        "foggy" => "Brouillard",
        "overcast" => "Ciel couvert",
        "lightrain" => "Pluie légère",
        "heavyrain" => "Forte pluie",
        "bloodmoonheavyrain" => "Forte pluie (lune rouge)",
        "debug" => "Pluie de lune rouge (test)",
        "tutorial" => "Tutoriel",
        "default" => "Séquence par défaut",
        "cleartolightrain" => "Ciel dégagé puis pluie légère",
        "foggytoclear" => "Brouillard puis éclaircies",
        "foggytoheavyrain" => "Brouillard puis forte pluie",
        "foggytoovercast" => "Brouillard puis ciel couvert",
        "lightraintoovercast" => "Pluie légère et ciel couvert",
        "lightraintoclear" => "Pluie légère puis éclaircies",
        "lightraintoheavyrain" => "Pluie légère puis forte pluie",
        _ => id
    };

    public static string Describe(string active, string? neighbour, float blend)
    {
        if (string.IsNullOrWhiteSpace(neighbour) || active == neighbour || !float.IsFinite(blend) || blend <= 0)
            return Label(active);
        if (blend >= 1) return Label(neighbour);
        return $"{Label(active)} / {Label(neighbour)} ({blend:P0})";
    }
}
