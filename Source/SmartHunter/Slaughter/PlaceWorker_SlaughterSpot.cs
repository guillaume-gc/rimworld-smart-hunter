using Verse;

namespace SmartHunter;

// Warns the player who places a slaughter spot where an explosion would be dangerous. The spot is still placed.
public class PlaceWorker_SlaughterSpot : PlaceWorker
{
    // Called once, when the spot has just been placed.
    public override void PostPlace(Map map, BuildableDef def, IntVec3 loc, Rot4 rot) =>
        loc.GetFirstThing<Building_SlaughterSpot>(map)?.WarnAboutExplosions();
}
