using HarmonyLib;
using Verse;

namespace SmartHunter;

// Stops hauling urgently the corpses that rot before they are hauled. See UrgentHauling. The game only calls this method
// when a corpse goes from one stage of rot to another, not at each step of its rot.
[HarmonyPatch(typeof(Corpse), nameof(Corpse.RotStageChanged))]
public static class Corpse_RotStageChanged_Patch
{
    // Harmony does not apply this patch when this returns false.
    public static bool Prepare() => UrgentHauling.IsActive;

    public static void Postfix(Corpse __instance) => UrgentHauling.UnmarkIfRotten(__instance);
}
