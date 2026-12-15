using UnityEngine;

namespace ScheduleI.ModMenu.UI;

// Les styles et textures sont créés dans OnGUI, puis réutilisés à chaque rendu.
internal static class MenuTheme
{
    private static readonly List<Texture2D> Textures = new();

    public static GUIStyle Panel { get; private set; } = null!;
    public static GUIStyle Header { get; private set; } = null!;
    public static GUIStyle Card { get; private set; } = null!;
    public static GUIStyle Footer { get; private set; } = null!;
    public static GUIStyle Button { get; private set; } = null!;
    public static GUIStyle SelectedButton { get; private set; } = null!;
    public static GUIStyle DisabledButton { get; private set; } = null!;
    public static GUIStyle CloseButton { get; private set; } = null!;
    public static GUIStyle Title { get; private set; } = null!;
    public static GUIStyle Version { get; private set; } = null!;
    public static GUIStyle Section { get; private set; } = null!;
    public static GUIStyle Body { get; private set; } = null!;
    public static GUIStyle Muted { get; private set; } = null!;
    public static GUIStyle Counter { get; private set; } = null!;
    public static GUIStyle Status { get; private set; } = null!;

    public static void Ensure()
    {
        if (Panel != null) return;
        try
        {
            Texture2D panel = Solid(16, 24, 20, 248);
            Texture2D header = Solid(22, 39, 30, 255);
            Texture2D card = Solid(27, 43, 34, 255);
            Texture2D footer = Solid(20, 34, 27, 255);
            Texture2D idle = Solid(39, 58, 47, 255);
            Texture2D hover = Solid(53, 82, 64, 255);
            Texture2D pressed = Solid(37, 119, 74, 255);
            Texture2D selected = Solid(50, 151, 96, 255);
            Texture2D selectedHover = Solid(64, 171, 111, 255);
            Texture2D disabled = Solid(31, 41, 35, 255);

            Panel = Box(panel);
            Header = Box(header);
            Card = Box(card);
            Footer = Box(footer);
            Button = MakeButton(idle, hover, pressed, new Color(0.88f, 0.95f, 0.90f));
            SelectedButton = MakeButton(selected, selectedHover, pressed, new Color(0.06f, 0.14f, 0.09f));
            DisabledButton = MakeButton(disabled, disabled, disabled, new Color(0.49f, 0.59f, 0.52f));
            CloseButton = MakeButton(idle, hover, pressed, new Color(0.88f, 0.95f, 0.90f));

            Title = Label(16, new Color(0.91f, 0.97f, 0.92f), FontStyle.Bold);
            Version = Label(11, new Color(0.54f, 0.80f, 0.62f));
            Section = Label(11, new Color(0.55f, 0.76f, 0.62f), FontStyle.Bold);
            Body = Label(12, new Color(0.87f, 0.94f, 0.89f));
            Muted = Label(11, new Color(0.61f, 0.72f, 0.64f));
            Counter = Label(17, new Color(0.38f, 0.83f, 0.54f), FontStyle.Bold);
            Status = Label(11, new Color(0.74f, 0.87f, 0.78f));
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public static void Dispose()
    {
        Panel = Header = Card = Footer = null!;
        Button = SelectedButton = DisabledButton = CloseButton = null!;
        Title = Version = Section = Body = Muted = Counter = Status = null!;
        foreach (Texture2D texture in Textures)
        {
            if (texture != null) UnityEngine.Object.Destroy(texture);
        }
        Textures.Clear();
    }

    private static Texture2D Solid(byte r, byte g, byte b, byte a)
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        Textures.Add(texture);
        texture.SetPixel(0, 0, new Color(r / 255f, g / 255f, b / 255f, a / 255f));
        texture.Apply(false, true);
        return texture;
    }

    private static GUIStyle Box(Texture2D background)
    {
        var style = new GUIStyle(GUI.skin.box);
        style.border = new RectOffset(0, 0, 0, 0);
        style.normal.background = background;
        return style;
    }

    private static GUIStyle MakeButton(Texture2D normal, Texture2D hover, Texture2D active, Color text)
    {
        var style = new GUIStyle(GUI.skin.button);
        style.border = new RectOffset(0, 0, 0, 0);
        style.fontSize = 12;
        style.alignment = TextAnchor.MiddleCenter;
        SetState(style.normal, normal, text);
        SetState(style.hover, hover, text);
        SetState(style.active, active, text);
        SetState(style.focused, normal, text);
        SetState(style.onNormal, normal, text);
        SetState(style.onHover, hover, text);
        SetState(style.onActive, active, text);
        SetState(style.onFocused, normal, text);
        return style;
    }

    private static void SetState(GUIStyleState state, Texture2D background, Color text)
    {
        state.background = background;
        state.textColor = text;
    }

    private static GUIStyle Label(int size, Color color, FontStyle weight = FontStyle.Normal)
    {
        var style = new GUIStyle(GUI.skin.label);
        style.fontSize = size;
        style.fontStyle = weight;
        style.normal.textColor = color;
        style.alignment = TextAnchor.MiddleLeft;
        style.wordWrap = false;
        style.clipping = TextClipping.Clip;
        return style;
    }
}
