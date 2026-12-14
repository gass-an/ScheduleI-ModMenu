using UnityEngine;

namespace ScheduleI.ModMenu.Configuration;

internal static class ModSettings
{
    public const string DataFolder = "ScheduleI-ModMenu";
    public const string DisableBlackjack = "disable-blackjack-trace.txt";
    public const string DisableRideTheBus = "disable-rtb-trace.txt";
    public const string DisableMoney = "disable-money-trace.txt";
    public const int MaxPendingRows = 20000;
    public const int FlushesPerSecond = 2;

    public const KeyCode ToggleMenuKey = KeyCode.F8;
    public const KeyCode NormalKey = KeyCode.F6;
    public const KeyCode MeKey = KeyCode.F7;
    public const KeyCode EveryoneKey = KeyCode.F9;
    public const KeyCode JackpotMeKey = KeyCode.F10;
    public const KeyCode JackpotEveryoneKey = KeyCode.F11;
}
