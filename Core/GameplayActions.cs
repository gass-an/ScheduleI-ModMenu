using ScheduleI.ModMenu.Player;
using ScheduleI.ModMenu.World;

namespace ScheduleI.ModMenu.Core;

internal enum GameplayAction
{
    ToggleFly, ToggleNoclip, WalkUp, WalkDown, FlightUp, FlightDown,
    JumpUp, JumpDown, ResetPlayer, ToggleFreeze, TimeUp, TimeDown, ResetTime,
    CasinoNormal, CasinoGains, CasinoJackpot, ToggleCasinoTarget, ToggleMenu
}

internal static class GameplayActions
{
    public static void Run(GameplayAction action, SessionAccess access, MovementSettings? player, ClockRate? rate)
    {
        if (!access.CanEdit) return;
        if (player != null)
        {
            switch (action)
            {
                case GameplayAction.ToggleFly:
                case GameplayAction.ToggleNoclip:
                    var mode = action == GameplayAction.ToggleFly ? MovementMode.Fly : MovementMode.Noclip;
                    player.Mode = player.Mode == mode ? MovementMode.Walk : mode;
                    break;
                case GameplayAction.WalkUp: player.SetWalk(player.WalkMultiplier + MovementSettings.WalkStep); break;
                case GameplayAction.WalkDown: player.SetWalk(player.WalkMultiplier - MovementSettings.WalkStep); break;
                case GameplayAction.FlightUp: player.SetFlight(player.FlightSpeed + MovementSettings.FlightStepSize); break;
                case GameplayAction.FlightDown: player.SetFlight(player.FlightSpeed - MovementSettings.FlightStepSize); break;
                case GameplayAction.JumpUp: player.SetJump(player.Jump.Multiplier + JumpHeight.Step); break;
                case GameplayAction.JumpDown: player.SetJump(player.Jump.Multiplier - JumpHeight.Step); break;
                case GameplayAction.ResetPlayer: player.Reset(); break;
            }
        }
        if (rate == null) return;
        switch (action)
        {
            case GameplayAction.ToggleFreeze: rate.ToggleFreeze(); break;
            case GameplayAction.TimeUp: rate.SetSpeed(rate.Speed + ClockRate.Step); break;
            case GameplayAction.TimeDown: rate.SetSpeed(rate.Speed - ClockRate.Step); break;
            case GameplayAction.ResetTime: rate.Reset(); break;
        }
    }
}
