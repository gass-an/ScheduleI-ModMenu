using System.Reflection;
using HarmonyLib;
using ScheduleI.ModMenu.Casino.Blackjack;
using ScheduleI.ModMenu.Casino.RideTheBus;
using ScheduleI.ModMenu.Configuration;
using ScheduleI.ModMenu.Diagnostics;

namespace ScheduleI.ModMenu.Casino;

internal sealed record CardSpec(Type Owner, string Name, string[] ParameterNames, string Prefix, string Postfix);

// Blackjack and Ride the Bus: observation only. No writes, no skipped originals,
// no changes to arguments, results, cards, player balances or RNG state.
internal static class CardTrace
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
    private const BindingFlags HookFlags = BindingFlags.Public | BindingFlags.Static;

    public static void Install(HarmonyLib.Harmony harmony, Action<string> info, Action<string> warn)
    {
        int ok = 0, failed = 0;
        string dir = Path.GetDirectoryName(TraceLog.FilePath)!;
        bool blackjack = !File.Exists(Path.Combine(dir, ModSettings.DisableBlackjack));
        bool rtb = !File.Exists(Path.Combine(dir, ModSettings.DisableRideTheBus));
        if (!blackjack) info("Blackjack diagnostics disabled by disable-blackjack-trace.txt");
        if (!rtb) info("Ride the Bus diagnostics disabled by disable-rtb-trace.txt");
        if (rtb) info("RTB GetNetBetMultiplier hook excluded (0.3.5 crash isolation)");

        // Preserve controller-before-interface ordering. Only explicitly listed methods are patched.
        if (blackjack) Register(typeof(BlackjackHooks), BlackjackHooks.Controller);
        if (rtb) Register(typeof(RideTheBusHooks), RideTheBusHooks.Controller);
        if (blackjack) Register(typeof(BlackjackHooks), BlackjackHooks.Interface);
        if (rtb) Register(typeof(RideTheBusHooks), RideTheBusHooks.Interface);
        info($"Card diagnostics ready: {ok}/{ok + failed} hooks (reduced Blackjack allowlist; read-only; RPC/shared card/coroutine hooks disabled).");

        void Register(Type hooks, CardSpec[] specs)
        {
            foreach (var spec in specs)
            {
                try
                {
                    var methods = spec.Owner.GetMethods(Flags).Where(m => m.Name == spec.Name &&
                        m.GetParameters().Select(p => p.ParameterType.Name).SequenceEqual(spec.ParameterNames)).ToArray();
                    if (methods.Length != 1) throw new MissingMethodException($"{methods.Length} matches");
                    harmony.Patch(methods[0], new HarmonyMethod(hooks.GetMethod(spec.Prefix, HookFlags)!),
                        new HarmonyMethod(hooks.GetMethod(spec.Postfix, HookFlags)!));
                    ok++;
                    info("Card hook OK: " + spec.Owner.Name + "." + spec.Name + "(" + string.Join(",", spec.ParameterNames) + ")");
                }
                catch (Exception ex)
                {
                    failed++;
                    warn("Card hook unavailable: " + spec.Owner.Name + "." + spec.Name + ": " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }
    }
}
