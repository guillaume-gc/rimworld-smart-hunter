using System.Collections.Generic;
using SmartHunter.Logic;
using RimWorld;
using Verse;

namespace SmartHunter;

// Connects the slaughter decision in SmartHunter.Logic to the game's pawns.
public static class SafeSlaughter
{
    public static bool UsesFatalCut(Pawn animal) =>
        SlaughterDecision.UsesFatalCut(SmartHunterMod.Settings.SlaughterSafely, IsExploding(animal));

    public static SlaughterRefusal Refusal(Pawn animal) =>
        SlaughterDecision.Refusal(new Situation(animal), SmartHunterMod.Settings.SlaughterSafely);

    // The game's own mark, which also keeps hunters at a distance: it covers the animals of other mods
    // too. It includes toxalopes, which release toxic gas instead of exploding.
    public static bool IsExploding(Pawn animal) => animal.RaceProps.DeathActionWorker is { DangerousInMelee: true };

    public static bool HasFatalCut(Pawn animal) =>
        animal.health.hediffSet.HasHediff(SmartHunterDefOf.SmartHunter_FatalCut);

    private static bool IsNearFatalCut(Pawn animal)
    {
        IReadOnlyList<Pawn> pawns = animal.Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn other = pawns[i];

            // A fatal cut always downs the animal: this quickly excludes almost every creature.
            if (other.Downed && other != animal
                && other.Position.InHorDistOf(animal.Position, SlaughterDecision.SafeDistance)
                && HasFatalCut(other))
            {
                return true;
            }
        }

        return false;
    }

    private readonly struct Situation(Pawn animal) : ISlaughterSituation
    {
        public bool HasFatalCut => SafeSlaughter.HasFatalCut(animal);

        public bool IsNearFatalCut => SafeSlaughter.IsNearFatalCut(animal);
    }
}
