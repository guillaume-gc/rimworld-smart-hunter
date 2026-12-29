using System.Collections.Generic;
using SmartHunter.Logic;
using RimWorld;
using Verse;

namespace SmartHunter;

// Warns the player who places a killing spot where it would be dangerous or often unavailable. The spot is still placed.
public class PlaceWorker_KillingSpot : PlaceWorker
{
    // Called once, when the spot has just been placed.
    public override void PostPlace(Map map, BuildableDef def, IntVec3 loc, Rot4 rot)
    {
        if (IsNearExplodingAnimals(map, loc))
        {
            Warn("SmartHunter.KillingSpot.NearAnimals".Translate(), map, loc);
        }

        if (IsNearSomethingFlammable(map, loc))
        {
            Warn("SmartHunter.KillingSpot.NearFlammable".Translate(), map, loc);
        }
    }

    private static void Warn(TaggedString text, Map map, IntVec3 cell) =>
        Messages.Message(text, new TargetInfo(cell, map), MessageTypeDefOf.CautionInput, historical: false);

    // Within range of the explosion, or in the same pen: they can then come closer at any time.
    private static bool IsNearExplodingAnimals(Map map, IntVec3 cell)
    {
        PenMarkerState pen = EnclosedPenAt(map, cell);
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn animal = pawns[i];
            if (SafeSlaughter.IsExploding(animal)
                && (animal.Position.InHorDistOf(cell, KillingSpotDecision.BlastRadius)
                    || (pen != null && pen.ContainsConnectedRegion(animal.GetRegion()))))
            {
                return true;
            }
        }

        return false;
    }

    // Null when the cell is not in an enclosed pen.
    private static PenMarkerState EnclosedPenAt(Map map, IntVec3 cell)
    {
        Region region = cell.GetRegion(map);
        foreach (Building marker in map.listerBuildings.allBuildingsAnimalPenMarkers)
        {
            PenMarkerState pen = marker.TryGetComp<CompAnimalPenMarker>()?.PenState;
            if (region != null && pen is { Enclosed: true } && pen.ContainsConnectedRegion(region))
            {
                return pen;
            }
        }

        return null;
    }

    // Walls stop the explosion.
    private static bool IsNearSomethingFlammable(Map map, IntVec3 center)
    {
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, KillingSpotDecision.BlastRadius, useCenter: true))
        {
            if (cell.InBounds(map)
                && FireUtility.ChanceToStartFireIn(cell, map) > 0f
                && GenSight.LineOfSight(center, cell, map, skipFirstCell: true))
            {
                return true;
            }
        }

        return false;
    }
}
