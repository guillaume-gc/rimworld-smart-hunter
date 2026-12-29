using System.Collections.Generic;
using SmartHunter.Logic;
using RimWorld;
using Verse;
using Verse.AI;

namespace SmartHunter;

// Connects the killing spot decision in SmartHunter.Logic to the game: the spots where handlers bring exploding animals.
public static class KillingSpot
{
    // The closest available spot for this animal, or null with the reason when it has to wait. Null without a reason when
    // the animal is killed where it stands: it does not use a spot, or the handler cannot bring it to any.
    public static Thing Find(Pawn handler, Pawn animal, out SlaughterRefusal refusal)
    {
        refusal = SlaughterRefusal.None;
        if (!KillingSpotDecision.UsesKillingSpot(
                SafeSlaughter.UsesFatalCut(animal),
                releasesGas: animal.RaceProps.DeathActionWorker is DeathActionWorker_ToxCloud))
        {
            return null;
        }

        List<Thing> spots = animal.Map.listerThings.ThingsOfDef(SmartHunterDefOf.SmartHunter_KillingSpot);
        var search = new KillingSpotSearch<Thing>();
        for (int i = 0; i < spots.Count; i++)
        {
            Thing spot = spots[i];
            if (CanBringTo(spot, handler, animal))
            {
                search.Add(spot, spot.Position.DistanceTo(animal.Position), Refusal(spot, handler, animal));
            }
        }

        refusal = search.Refusal;
        return search.Spot;
    }

    // Why the handler cannot kill this animal on this spot now, if there is a reason.
    public static SlaughterRefusal Refusal(Thing spot, Pawn handler, Pawn animal) =>
        KillingSpotDecision.Refusal(new Situation(spot, handler, animal));

    // An animal on a rope cannot cross the fences that it cannot cross alone.
    private static bool CanBringTo(Thing spot, Pawn handler, Pawn animal) =>
        !spot.IsForbidden(handler)
        && animal.Map.reachability.CanReach(
            animal.Position, spot, PathEndMode.OnCell, TraverseParms.For(handler).WithFenceblockedOf(animal));

    private static bool HoldsCorpse(Thing spot)
    {
        List<Thing> things = spot.Map.thingGrid.ThingsListAt(spot.Position);
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i] is Corpse)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNearFire(Thing spot)
    {
        List<Thing> fires = spot.Map.listerThings.ThingsOfDef(ThingDefOf.Fire);
        for (int i = 0; i < fires.Count; i++)
        {
            if (fires[i].Position.InHorDistOf(spot.Position, KillingSpotDecision.BlastRadius))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNearExplodingAnimal(Thing spot, Pawn animal)
    {
        IReadOnlyList<Pawn> pawns = spot.Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn other = pawns[i];

            // The safe distance is the longest of the two: this quickly excludes almost every creature.
            if (other != animal
                && other.Position.InHorDistOf(spot.Position, SlaughterDecision.SafeDistance)
                && KillingSpotDecision.IsTooClose(
                    other.Position.DistanceTo(spot.Position), SafeSlaughter.IsExploding(other), SafeSlaughter.HasFatalCut(other)))
            {
                return true;
            }
        }

        return false;
    }

    private readonly struct Situation(Thing spot, Pawn handler, Pawn animal) : IKillingSpotSituation
    {
        // A forced slaughter does not take the spot from another handler either.
        public bool IsReserved => !handler.CanReserve(spot);

        public bool HoldsCorpse => KillingSpot.HoldsCorpse(spot);

        public bool IsNearFire => KillingSpot.IsNearFire(spot);

        public bool IsNearExplodingAnimal => KillingSpot.IsNearExplodingAnimal(spot, animal);
    }
}
