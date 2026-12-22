using ScheduleI.ModMenu.Core;

namespace ScheduleI.ModMenu.Casino.Slots;

internal static partial class CasinoModes
{
    internal enum Mode { Normal, Me, Everyone, JackpotMe, JackpotEveryone }

    private static bool IsMe(Mode value) => value is Mode.Me or Mode.JackpotMe;
    internal static bool IsJackpot(Mode value) => value is Mode.JackpotMe or Mode.JackpotEveryone;
    internal static bool IsEveryone(Mode value) => value is Mode.Everyone or Mode.JackpotEveryone;

    internal static Mode? SelectMode(Mode current, GameplayAction action) => action switch
    {
        GameplayAction.CasinoNormal => Mode.Normal,
        GameplayAction.CasinoGains => IsEveryone(current) ? Mode.Everyone : Mode.Me,
        GameplayAction.CasinoJackpot => IsEveryone(current) ? Mode.JackpotEveryone : Mode.JackpotMe,
        GameplayAction.ToggleCasinoTarget => current switch
        {
            Mode.Me => Mode.Everyone,
            Mode.Everyone => Mode.Me,
            Mode.JackpotMe => Mode.JackpotEveryone,
            Mode.JackpotEveryone => Mode.JackpotMe,
            _ => null
        },
        _ => null
    };
}
