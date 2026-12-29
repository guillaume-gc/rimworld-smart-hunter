using System;
using HarmonyLib;
using SmartHunter.Logic;
using RimWorld;
using Verse;
using Verse.AI;

namespace SmartHunter;

// Keeps handlers away from an animal that already has a fatal cut. Makes an animal wait for a killing
// spot, when the setting is on.
[HarmonyPatch(typeof(WorkGiver_Slaughter), nameof(WorkGiver_Slaughter.HasJobOnThing))]
public static class WorkGiver_Slaughter_HasJobOnThing_Patch
{
    // Harmony matches these parameters by name: they cannot be renamed.
    public static void Postfix(Pawn pawn, Thing t, bool forced, ref bool __result)
    {
        if (!__result || t is not Pawn animal)
        {
            return;
        }

        // Even when the setting is off: it was turned off in the meantime.
        SlaughterRefusal refusal = SlaughterRefusal.AlreadyCut;
        if (!SafeSlaughter.HasFatalCut(animal))
        {
            SlaughterSpot.Find(pawn, animal, out refusal);
        }

        if (refusal == SlaughterRefusal.None)
        {
            return;
        }

        __result = false;

        // Only the right-click menu shows the reason, and it always asks with forced on.
        if (forced)
        {
            JobFailReason.Is(ReasonKey(refusal).Translate());
        }
    }

    private static string ReasonKey(SlaughterRefusal refusal) => refusal switch
    {
        SlaughterRefusal.AlreadyCut => "SmartHunter.Slaughter.AlreadyCut",
        SlaughterRefusal.SpotReserved => "SmartHunter.Slaughter.SpotReserved",
        SlaughterRefusal.SpotHoldsCorpse => "SmartHunter.Slaughter.SpotHoldsCorpse",
        SlaughterRefusal.SpotNearFire => "SmartHunter.Slaughter.SpotNearFire",
        _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, null),
    };
}

// Slaughters exploding animals with a fatal cut, and brings animals to a slaughter spot if one accepts them. Any other
// slaughter stays the vanilla one.
[HarmonyPatch(typeof(WorkGiver_Slaughter), nameof(WorkGiver_Slaughter.JobOnThing))]
public static class WorkGiver_Slaughter_JobOnThing_Patch
{
    public static void Postfix(Pawn pawn, Thing t, ref Job __result)
    {
        // Another mod can have replaced the job: leave it alone then.
        if (__result?.def != JobDefOf.Slaughter || t is not Pawn animal)
        {
            return;
        }

        Building_SlaughterSpot spot = SlaughterSpot.Find(pawn, animal, out SlaughterRefusal refusal);
        if (refusal != SlaughterRefusal.None)
        {
            // Only when another mod asks for the job without checking first that there is one.
            __result = null;
            return;
        }

        if (spot == null && !SafeSlaughter.UsesFatalCut(animal))
        {
            return;
        }

        __result.def = SmartHunterDefOf.SmartHunter_SmartSlaughter;
        if (spot != null)
        {
            JobDriver_SmartSlaughter.UseSpot(__result, spot);
        }
    }
}
