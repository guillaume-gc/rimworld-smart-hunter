using HarmonyLib;
using RimWorld;
using Verse;

namespace SmartHunter;

// The game keeps no record of a slaughter in its history, but recognizes one by the job that the handler is doing when the
// animal dies. This mod's job is another one, and it is usually over when an animal dies from a fatal cut: the handler would
// be recorded as the killer of a colony animal.
[HarmonyPatch(typeof(TaleUtility), nameof(TaleUtility.Notify_PawnDied))]
public static class TaleUtility_NotifyPawnDied_Patch
{
    // A prefix that skips the original method, because a record is hard to remove once it is made.
    // Harmony matches these parameters by name: they cannot be renamed.
    public static bool Prefix(Pawn victim, DamageInfo? dinfo) =>
        dinfo?.Def != DamageDefOf.ExecutionCut
        || !(SafeSlaughter.HasFatalCut(victim)
            || (dinfo.Value.Instigator as Pawn)?.jobs?.curDriver is JobDriver_SmartSlaughter);
}
