using SmartHunter.Logic;
using RimWorld;
using Verse;

namespace SmartHunter;

// Connects the slaughter decision in SmartHunter.Logic to the game's pawns.
public static class SafeSlaughter
{
    public static bool UsesFatalCut(Pawn animal) =>
        SlaughterDecision.UsesFatalCut(SmartHunterMod.Settings.SlaughterSafely, IsExploding(animal.RaceProps));

    // The game's own mark, which also keeps hunters at a distance: it covers the animals of other mods
    // too. It includes toxalopes, which release toxic gas instead of exploding.
    public static bool IsExploding(RaceProperties race) => race.DeathActionWorker is { DangerousInMelee: true };

    public static bool HasFatalCut(Pawn animal) =>
        animal.health.hediffSet.HasHediff(SmartHunterDefOf.SmartHunter_FatalCut);
}
