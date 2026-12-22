using ScheduleI.ModMenu.Core;
using ScheduleI.ModMenu.Player;
using ScheduleI.ModMenu.World;
using UnityEngine;

namespace ScheduleI.ModMenu.UI;

internal static class GameplayTabs
{
    private const float Gap = 6f, PlayerHeight = 314f, WorldHeight = 460f, MinWidth = 480f;
    private static readonly int[] TimeSteps = { -60, -10, -1, 1, 10, 60 };
    private static readonly string[] StepLabels = { "-1 h", "-10 min", "-1 min", "+1 min", "+10 min", "+1 h" };
    private static Vector2 playerScroll, worldScroll;

    public static void Draw(Rect area, bool world)
    {
        if (area.height < 1 || area.width < 1) return;
        float height = world ? WorldHeight : PlayerHeight;
        ref Vector2 scroll = ref (world ? ref worldScroll : ref playerScroll);
        bool compact = area.height < height || area.width < MinWidth;
        float width = compact ? Math.Max(MinWidth, area.width - 20f) : area.width;
        if (compact)
            scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, width, height),
                false, false, GUI.skin.horizontalScrollbar, GUI.skin.verticalScrollbar, GUI.skin.scrollView);
        float x = compact ? 0 : area.x;
        float y = compact ? 0 : area.y;
        try
        {
            var access = GameplaySession.Access;
            if (world)
            {
                DrawClock(x, y, width);
                DrawWeather(x, y + (WorldClock.CanEdit ? 274 : 104), width);
            }
            else if (access.CanEdit && PlayerControls.Available) DrawPlayer(x, y, width);
            else if (access.CanEdit && PlayerControls.Settings.Modified)
            {
                Label(x, y, width, "Déplacement suspendu. Reprise automatique dès que possible.", MenuTheme.Body);
                if (Button(x, y + 40, width, "Rétablir le déplacement d’origine"))
                    GameplaySession.Run(GameplayAction.ResetPlayer);
            }
            else Label(x, y, width, access.CanEdit ? "Revenez à pied pour régler le déplacement."
                : "Le déplacement concerne uniquement le joueur local de l’hôte.", MenuTheme.Body);

            DrawAccess(x, y + height - 32, width);
        }
        finally { if (compact) GUI.EndScrollView(true); }
    }

    private static void DrawPlayer(float x, float y, float width)
    {
        var settings = PlayerControls.Settings;
        Label(x, y, width, "DÉPLACEMENT", MenuTheme.Section);
        float third = (width - 2 * Gap) / 3;
        if (Button(x, y + 28, third, "Marche", settings.Mode == MovementMode.Walk))
            settings.Mode = MovementMode.Walk;
        if (Button(x + third + Gap, y + 28, third, "Vol", settings.Mode == MovementMode.Fly))
            settings.Mode = MovementMode.Fly;
        if (Button(x + 2 * (third + Gap), y + 28, third, "Noclip", settings.Mode == MovementMode.Noclip))
            settings.Mode = MovementMode.Noclip;
        Label(x, y + 60, width, PlayerControls.ExitBlocked
            ? "Sortie bloquée. Déplacez-vous vers un espace libre et réessayez."
            : "En vol ou noclip, sauter pour monter et s’accroupir pour descendre.", MenuTheme.Muted);

        ValueRow(x, y + 92, width, "VITESSE AU SOL", settings.WalkMultiplier,
            GameplayAction.WalkDown, GameplayAction.WalkUp, () => settings.SetWalk(1f));
        ValueRow(x, y + 143, width, "VOL ET NOCLIP", settings.FlightSpeed,
            GameplayAction.FlightDown, GameplayAction.FlightUp,
            () => settings.SetFlight(MovementSettings.DefaultFlight), flight: true);
        ValueRow(x, y + 194, width, "HAUTEUR DU SAUT", settings.Jump.Multiplier,
            GameplayAction.JumpDown, GameplayAction.JumpUp, () => settings.SetJump(1f));

        if (Button(x, y + 246, width, "Rétablir le déplacement d’origine"))
            GameplaySession.Run(GameplayAction.ResetPlayer);
    }

    public static void DrawAccess(float x, float y, float width)
    {
        var access = GameplaySession.Access;
        if (access.IsCoop)
        {
            string consent = access.CanEdit ? "Coopération privée confirmée   •   Retirer l’accord"
                : "Je confirme une partie privée avec l’accord de tous";
            if (Button(x, y, width, consent, access.CanEdit))
                access.SetConsent(!access.CanEdit);
        }
        else Label(x, y, width, GameplaySession.Status, MenuTheme.Muted);
    }

    private static void DrawWeather(float x, float y, float width)
    {
        GUI.Box(new Rect(x, y, width, 40), "", MenuTheme.Card);
        Label(x + 12, y + 4, 80, "MÉTÉO", MenuTheme.Section);
        Label(x + 92, y + 4, width - 104, WorldWeather.Current, MenuTheme.Body);
        if (!WorldWeather.CanEdit || WorldWeather.Selection is not { Selected: string id } selection)
        {
            if (!GameplaySession.Access.CanEdit)
                Label(x, y + 44, width, "Météo en lecture seule.", MenuTheme.Muted);
            return;
        }

        if (Button(x, y + 48, 42, "<")) selection.Cycle(-1);
        Label(x + 56, y + 48, width - 112, WeatherSelection.Label(id), MenuTheme.Body);
        if (Button(x + width - 42, y + 48, 42, ">")) selection.Cycle(1);
        float half = (width - Gap) / 2;
        if (Button(x, y + 86, half, "Appliquer la séquence", true)) WorldWeather.Request(natural: false);
        if (WorldWeather.CanRestoreNatural)
        {
            if (Button(x + half + Gap, y + 86, half, "Cycle naturel")) WorldWeather.Request(natural: true);
        }
        else GUI.Box(new Rect(x + half + Gap, y + 86, half, 32), "Cycle naturel", MenuTheme.DisabledButton);
        Label(x, y + 118, width, "La séquence évolue avec l’heure. Le jeu reprend la main au réveil.", MenuTheme.Muted);
    }

    private static void DrawClock(float x, float y, float width)
    {
        float half = (width - Gap) / 2;
        ClockCard(x, y, half, "HEURE", WorldClock.Current);
        if (!WorldClock.CanEdit)
        {
            Label(x, y + 60, width, "Horloge en lecture seule.", MenuTheme.Muted);
            return;
        }
        ClockCard(x + half + Gap, y, half, "CIBLE", WorldClock.Target);
        float step = (width - Gap * (TimeSteps.Length - 1)) / TimeSteps.Length;
        for (int i = 0; i < TimeSteps.Length; i++)
            if (Button(x + i * (step + Gap), y + 54, step, StepLabels[i]))
                WorldClock.Shift(TimeSteps[i]);

        float third = (width - 2 * Gap) / 3;
        if (Button(x, y + 94, third, "Heure actuelle")) WorldClock.UseCurrent();
        if (Button(x + third + Gap, y + 94, third, "Appliquer", true))
            WorldClock.RequestTime(WorldClock.Target);
        float undoX = x + 2 * (third + Gap);
        if (WorldClock.Previous is int previous)
        {
            if (Button(undoX, y + 94, third, "Revenir à " + ClockRules.Format(previous)))
                WorldClock.RequestTime(previous);
        }
        else GUI.Box(new Rect(undoX, y + 94, third, 32), "Heure précédente", MenuTheme.DisabledButton);

        var rate = WorldClock.Rate;
        ValueRow(x, y + 140, width, rate.Frozen ? "À LA REPRISE" : "ÉCOULEMENT",
            rate.Speed, GameplayAction.TimeDown, GameplayAction.TimeUp, () => rate.SetSpeed(1f));
        if (Button(x, y + 198, half, rate.Frozen ? "Reprendre" : "Figer l’heure", rate.Frozen))
            GameplaySession.Run(GameplayAction.ToggleFreeze);
        if (Button(x + half + Gap, y + 198, half, "Rétablir le rythme initial"))
            GameplaySession.Run(GameplayAction.ResetTime);
        string hint = ClockRules.IsEndOfNight(WorldClock.Target) || ClockRules.IsEndOfNight(WorldClock.Current)
            ? "En fin de nuit, le jeu peut suspendre l’horloge jusqu’au sommeil."
            : "Le réglage de l’heure conserve le jour en cours.";
        Label(x, y + 238, width, hint, MenuTheme.Muted);
    }

    private static void ClockCard(float x, float y, float width, string title, int value)
    {
        GUI.Box(new Rect(x, y, width, 44), "", MenuTheme.Card);
        Label(x + 12, y + 6, width - 100, title, MenuTheme.Section);
        Label(x + width - 76, y + 6, 72, ClockRules.Format(value), MenuTheme.Counter);
    }

    private static void ValueRow(float x, float y, float width, string title, float value,
        GameplayAction decrease, GameplayAction increase, Action reset, bool flight = false)
    {
        GUI.Box(new Rect(x, y, width, 48), "", MenuTheme.Card);
        Label(x + 12, y + 8, width - 300, title, MenuTheme.Section);
        string display = flight ? $"{value:0} m/s" : $"×{value:0.##}";
        Label(x + width - 278, y + 8, 84, display, MenuTheme.Counter);
        if (Button(x + width - 190, y + 8, 44, "-")) GameplaySession.Run(decrease);
        if (Button(x + width - 140, y + 8, 44, "+")) GameplaySession.Run(increase);
        if (Button(x + width - 90, y + 8, 82, flight ? $"{MovementSettings.DefaultFlight:0} m/s" : "×1"))
            reset();
    }

    private static bool Button(float x, float y, float width, string title, bool selected = false) =>
        GUI.Button(new Rect(x, y, width, 32), title, selected ? MenuTheme.SelectedButton : MenuTheme.Button);

    private static void Label(float x, float y, float width, string text, GUIStyle style) =>
        GUI.Label(new Rect(x, y, width, 32), text, style);
}
