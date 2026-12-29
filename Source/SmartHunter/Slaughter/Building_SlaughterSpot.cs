using System.Linq;
using SmartHunter.Logic;
using RimWorld;
using Verse;

namespace SmartHunter;

// The spot that the player places, with the animals that it accepts: all of them at first.
public class Building_SlaughterSpot : Building
{
    private ThingFilter acceptedAnimals = new();

    public ThingFilter AcceptedAnimals => acceptedAnimals;

    public bool Accepts(Pawn animal) => acceptedAnimals.Allows(animal.def);

    // How many of the accepted animals can start a fire by exploding.
    public int AcceptedFireAnimalCount
    {
        get
        {
            int count = 0;
            foreach (ThingDef def in SlaughterSpot.FireAnimals)
            {
                if (acceptedAnimals.Allows(def))
                {
                    count++;
                }
            }

            return count;
        }
    }

    // Not called when a save is loaded.
    public override void PostMake()
    {
        base.PostMake();
        acceptedAnimals.CopyAllowancesFrom(SlaughterSpot.EveryAnimal);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref acceptedAnimals, "acceptedAnimals");
    }

    public void AcceptOnlyFireAnimals()
    {
        acceptedAnimals.SetDisallowAll();
        foreach (ThingDef def in SlaughterSpot.FireAnimals)
        {
            acceptedAnimals.SetAllow(def, allow: true);
        }
    }

    // Tells the player what makes this place dangerous for the exploding animals that it accepts. To be called when the spot
    // is placed, and when the player adds some.
    public void WarnAboutExplosions()
    {
        if (AcceptedFireAnimalCount == 0)
        {
            return;
        }

        if (IsInPenOfFireAnimals())
        {
            Warn("SmartHunter.SlaughterSpot.InPen".Translate());
        }

        if (IsNearSomethingFlammable())
        {
            Warn("SmartHunter.SlaughterSpot.NearFlammable".Translate());
        }
    }

    private void Warn(TaggedString text) =>
        Messages.Message(text, this, MessageTypeDefOf.CautionInput, historical: false);

    private bool IsInPenOfFireAnimals()
    {
        Region region = this.GetRegion();
        foreach (Building marker in Map.listerBuildings.allBuildingsAnimalPenMarkers)
        {
            PenMarkerState pen = marker.TryGetComp<CompAnimalPenMarker>()?.PenState;
            if (region != null && pen is { Enclosed: true } && pen.ContainsConnectedRegion(region))
            {
                return Map.mapPawns.AllPawnsSpawned.Any(animal =>
                    SlaughterSpot.FireAnimals.Contains(animal.def) && pen.ContainsConnectedRegion(animal.GetRegion()));
            }
        }

        return false;
    }

    // Walls stop the explosion.
    private bool IsNearSomethingFlammable()
    {
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(Position, SlaughterSpotDecision.BlastRadius, useCenter: true))
        {
            if (cell.InBounds(Map)
                && FireUtility.ChanceToStartFireIn(cell, Map) > 0f
                && GenSight.LineOfSight(Position, cell, Map, skipFirstCell: true))
            {
                return true;
            }
        }

        return false;
    }
}
