using System.Collections.Generic;
using SmartHunter.Logic;
using RimWorld;
using Verse;

namespace SmartHunter;

// The wound given to an exploding animal. Its def downs the animal. This class kills it a little later, and makes everyone
// nearby run away until then. It is not an injury for the game, because an injury reduces the meat and leather.
public class Hediff_FatalCut : Hediff
{
    // From the cut to the death: 10 in-game minutes, 7 seconds at normal speed.
    private const int TicksUntilDeath = GenDate.TicksPerHour / 6;

    // Everyone runs away from the animal for as long as it is there: this only warns those who arrive later.
    private const int WarningIntervalTicks = 60;

    private int ticksLeft = TicksUntilDeath;

    // Starts at 0, so that the first warning comes right after the cut.
    private int ticksBeforeWarning;

    private Pawn handler;

    public override string LabelInBrackets => ticksLeft.ToStringTicksToPeriod();

    public static void Give(Pawn animal, Pawn handler)
    {
        var fatalCut = (Hediff_FatalCut)HediffMaker.MakeHediff(SmartHunterDefOf.SmartHunter_FatalCut, animal);
        fatalCut.handler = handler;
        animal.health.AddHediff(fatalCut);
    }

    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        ticksLeft -= delta;
        if (ticksLeft <= 0)
        {
            KillAnimal();
            return;
        }

        ticksBeforeWarning -= delta;
        if (ticksBeforeWarning <= 0)
        {
            ticksBeforeWarning = WarningIntervalTicks;
            WarnNearbyPawns();
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref ticksLeft, "ticksLeft", TicksUntilDeath);
        Scribe_References.Look(ref handler, "handler");
    }

    // The game's own slaughter, only later: the death has the same effects as in the vanilla game, such as those of
    // ideologies, and sends no letter. It needs a living handler and an animal on the map.
    private void KillAnimal()
    {
        if (pawn.Spawned && handler is { Dead: false, Destroyed: false })
        {
            ExecutionUtility.DoExecutionByCut(handler, pawn);
        }
        else
        {
            pawn.Kill(null, this);
        }
    }

    // The game's reaction to a grenade: it reads knownExploder every 30 ticks, and makes the colonist run. Its own warning
    // only reaches 4.5 cells, less than the explosion of a boomalope.
    private void WarnNearbyPawns()
    {
        if (!pawn.Spawned)
        {
            return;
        }

        IReadOnlyList<Pawn> pawns = pawn.Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn other = pawns[i];
            if (other.RaceProps.Humanlike && other.mindState != null
                && SlaughterDecision.ShouldWarn(
                    other.Position.DistanceTo(pawn.Position),
                    KnownDangerDistance(other),
                    JobDriver_SlaughterByFatalCut.IsGettingAwayFrom(pawn, other))
                && !other.HostileTo(Faction.OfPlayer)
                && GenSight.LineOfSight(pawn.Position, other.Position, pawn.Map, skipFirstCell: true))
            {
                other.mindState.knownExploder = pawn;
            }
        }
    }

    private static float KnownDangerDistance(Pawn other) =>
        other.mindState.knownExploder is { Spawned: true } knownDanger
            ? other.Position.DistanceTo(knownDanger.Position)
            : float.PositiveInfinity;
}
