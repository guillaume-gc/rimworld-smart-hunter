using RimWorld;
using Verse;

namespace SmartHunter;

// The defs of the mod's Defs folder. The game fills these fields by name.
[DefOf]
public static class SmartHunterDefOf
{
    public static HediffDef SmartHunter_FatalCut;
    public static JobDef SmartHunter_SlaughterByFatalCut;
    public static ThingDef SmartHunter_KillingSpot;

    static SmartHunterDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SmartHunterDefOf));
}
