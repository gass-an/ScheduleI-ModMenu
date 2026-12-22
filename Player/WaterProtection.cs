using Il2CppScheduleOne.Map;
using UnityEngine;

namespace ScheduleI.ModMenu.Player;

internal static class WaterProtection
{
    private static CapsuleCollider? capsule;
    private static readonly List<Collider> ignored = new();

    public static void Apply(CapsuleCollider localCapsule)
    {
        if (capsule == localCapsule) return;
        Restore();
        capsule = localCapsule;

        // WaterCollider.OnTriggerEnter compare le collider entrant à Player.CapCol.
        // Les volumes de la carte ne sont pas tous sur la couche Water.
        foreach (var water in UnityEngine.Object.FindObjectsByType<WaterCollider>(FindObjectsSortMode.None))
        {
            foreach (var trigger in water.GetComponents<Collider>())
            {
                if (trigger == null || !trigger.isTrigger || !trigger.enabled
                    || Physics.GetIgnoreCollision(localCapsule, trigger)) continue;
                ignored.Add(trigger);
                Physics.IgnoreCollision(localCapsule, trigger, true);
            }
        }
    }

    public static void Restore()
    {
        // Une erreur sur un volume ne doit pas bloquer les autres. Seules
        // les paires en échec restent à traiter au prochain essai.
        Exception? failure = null;
        for (int i = ignored.Count - 1; i >= 0; i--)
        {
            var trigger = ignored[i];
            try
            {
                if (capsule != null && trigger != null && Physics.GetIgnoreCollision(capsule, trigger))
                    Physics.IgnoreCollision(capsule, trigger, false);
                ignored.RemoveAt(i);
            }
            catch (Exception ex) { failure ??= ex; }
        }
        if (failure != null) throw new InvalidOperationException("Restauration des contacts avec l’eau.", failure);
        capsule = null;
    }

    public static void Forget()
    {
        ignored.Clear();
        capsule = null;
    }
}
