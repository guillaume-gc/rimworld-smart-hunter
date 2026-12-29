using System.Collections.Generic;
using System.Linq;
using SmartHunter.Logic;
using RimWorld;
using Verse;
using Verse.AI;

namespace SmartHunter;

// Connects the slaughter spot decision in SmartHunter.Logic to the game: finds the spot where a handler brings an animal.
public static class SlaughterSpot
{
    // Every animal that a spot can accept: those listed in its tab.
    public static readonly ThingFilter EveryAnimal = FilterOf(DefDatabase<ThingDef>.AllDefs.Where(def =>
        def.race is { Animal: true } && def.IsWithinCategory(ThingCategoryDefOf.Animals)));

    // Those whose explosion burns what is around them, unlike the toxic gas of toxalopes.
    public static readonly List<ThingDef> FireAnimals = EveryAnimal.AllowedThingDefs
        .Where(def => SafeSlaughter.IsExploding(def.race) && def.race.DeathActionWorker is not DeathActionWorker_ToxCloud)
        .ToList();

    // The closest available spot that accepts this animal. Without one, null: the animal is killed where it stands, unless
    // there is a reason to wait.
    public static Building_SlaughterSpot Find(Pawn handler, Pawn animal, out SlaughterRefusal refusal)
    {
        List<Thing> spots = animal.Map.listerThings.ThingsOfDef(SmartHunterDefOf.SmartHunter_SlaughterSpot);
        var search = new SlaughterSpotSearch<Building_SlaughterSpot>();
        for (int i = 0; i < spots.Count; i++)
        {
            if (spots[i] is Building_SlaughterSpot spot && spot.Accepts(animal) && CanBringTo(spot, handler, animal))
            {
                search.Add(spot, spot.Position.DistanceTo(animal.Position), Refusal(spot, handler, animal));
            }
        }

        refusal = search.ReasonToWait(SmartHunterMod.Settings.WaitForSlaughterSpot);
        return search.Spot;
    }

    // Why the handler cannot kill this animal on this spot now, if there is a reason.
    private static SlaughterRefusal Refusal(Building_SlaughterSpot spot, Pawn handler, Pawn animal) =>
        SlaughterSpotDecision.Refusal(new Situation(spot, handler), SafeSlaughter.IsExploding(animal.RaceProps));

    private static ThingFilter FilterOf(IEnumerable<ThingDef> defs)
    {
        var filter = new ThingFilter();
        foreach (ThingDef def in defs)
        {
            filter.SetAllow(def, allow: true);
        }

        return filter;
    }

    // An animal on a rope cannot cross the fences that it cannot cross alone.
    private static bool CanBringTo(Thing spot, Pawn handler, Pawn animal) =>
        !spot.IsForbidden(handler)
        && animal.Map.reachability.CanReach(
            animal.Position, spot, PathEndMode.OnCell, TraverseParms.For(handler).WithFenceblockedOf(animal));

    // The handler who gave the fatal cut has already left the spot.
    private static bool HoldsDyingAnimal(Thing spot)
    {
        List<Thing> things = spot.Map.thingGrid.ThingsListAt(spot.Position);
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i] is Pawn animal && SafeSlaughter.HasFatalCut(animal))
            {
                return true;
            }
        }

        return false;
    }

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
            if (fires[i].Position.InHorDistOf(spot.Position, SlaughterSpotDecision.BlastRadius))
            {
                return true;
            }
        }

        return false;
    }

    private readonly struct Situation(Building_SlaughterSpot spot, Pawn handler) : ISlaughterSpotSituation
    {
        // A forced slaughter does not take the spot from another handler either.
        public bool IsReserved => !handler.CanReserve(spot) || HoldsDyingAnimal(spot);

        public bool HoldsCorpse => SlaughterSpot.HoldsCorpse(spot);

        public bool IsNearFire => SlaughterSpot.IsNearFire(spot);
    }
}
