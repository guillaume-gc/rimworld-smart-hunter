using RimWorld;
using Verse;

namespace SmartHunter;

// The defs of the mod's Defs folder. The game fills these fields by name.
[DefOf]
public static class SmartHunterDefOf
{
    public static HediffDef SmartHunter_FatalCut;
    public static JobDef SmartHunter_SmartSlaughter;
    public static ThingDef SmartHunter_SlaughterSpot;

    static SmartHunterDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SmartHunterDefOf));
}
