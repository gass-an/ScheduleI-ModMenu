using UnityEngine;

namespace ScheduleI.ModMenu.Configuration;

internal static class ModSettings
{
    public const string DataFolder = "ScheduleI-ModMenu";
    public const string DisableBlackjack = "disable-blackjack-trace.txt";
    public const string DisableRideTheBus = "disable-rtb-trace.txt";
    public const string DisableMoney = "disable-money-trace.txt";
    public const string WindowPositionFile = "menu-position.txt";
    public const string ShortcutsFile = "shortcuts.txt";
    public const string MovementFile = "movement.txt";
    public const int MaxPendingRows = 20000;
    public const int FlushesPerSecond = 2;

    public const KeyCode ToggleMenuKey = KeyCode.F8;
}
