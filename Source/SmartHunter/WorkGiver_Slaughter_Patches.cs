using System;
using HarmonyLib;
using SmartHunter.Logic;
using RimWorld;
using Verse;
using Verse.AI;

namespace SmartHunter;

// Keeps handlers away from an animal that has a fatal cut, and from those next to it. Makes exploding animals wait while no
// killing spot is available.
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

        SlaughterRefusal refusal = SafeSlaughter.Refusal(animal);
        if (refusal == SlaughterRefusal.None)
        {
            KillingSpot.Find(pawn, animal, out refusal);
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
        SlaughterRefusal.NearFatalCut => "SmartHunter.Slaughter.NearFatalCut",
        SlaughterRefusal.SpotReserved => "SmartHunter.Slaughter.SpotReserved",
        SlaughterRefusal.SpotHoldsCorpse => "SmartHunter.Slaughter.SpotHoldsCorpse",
        SlaughterRefusal.SpotNearFire => "SmartHunter.Slaughter.SpotNearFire",
        SlaughterRefusal.SpotNearExplodingAnimal => "SmartHunter.Slaughter.SpotNearExplodingAnimal",
        _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, null),
    };
}

// Slaughters exploding animals with a fatal cut, on a killing spot if there is one.
[HarmonyPatch(typeof(WorkGiver_Slaughter), nameof(WorkGiver_Slaughter.JobOnThing))]
public static class WorkGiver_Slaughter_JobOnThing_Patch
{
    public static void Postfix(Pawn pawn, Thing t, ref Job __result)
    {
        // Another mod can have replaced the job: leave it alone then.
        if (__result?.def != JobDefOf.Slaughter || t is not Pawn animal || !SafeSlaughter.UsesFatalCut(animal))
        {
            return;
        }

        Thing spot = KillingSpot.Find(pawn, animal, out SlaughterRefusal refusal);
        if (refusal != SlaughterRefusal.None)
        {
            // Only when another mod asks for the job without checking first that there is one.
            __result = null;
            return;
        }

        __result.def = SmartHunterDefOf.SmartHunter_SlaughterByFatalCut;
        if (spot != null)
        {
            JobDriver_SlaughterByFatalCut.UseSpot(__result, spot);
        }
    }
}
