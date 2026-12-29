using System.Collections.Generic;
using SmartHunter.Logic;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace SmartHunter;

// Slaughters an animal as the vanilla game does, with two differences. If a slaughter spot accepts the animal, the handler
// brings it there first. An exploding animal gets a fatal cut instead of being killed. The handler then gets away, and
// stays away until it is dead: the game's own reaction only makes a colonist run, who can then come back, and does nothing
// while they follow an order.
//
// The game unties at once an animal led by a colonist whose job is not a JobDriver_RopeToDestination: this is why this class
// is one, although it replaces all its steps, which are made to lead several animals and to leave them there.
public class JobDriver_SmartSlaughter : JobDriver_RopeToDestination
{
    private const TargetIndex Animal = TargetIndex.A;

    // Not set when the animal is killed where it stands. An animal on a rope follows the handler to this target of the job.
    private const TargetIndex Spot = DestCellInd;

    // The cell to run to is a target of the job, so that the game saves it.
    private const TargetIndex SafeCell = TargetIndex.C;

    // How often a handler who waits too close looks for another cell: as often as the game's own reaction.
    private const int TicksBetweenEscapes = 30;

    private Pawn Victim => (Pawn)job.GetTarget(Animal).Thing;

    private bool UsesSpot => job.GetTarget(Spot).IsValid;

    private IntVec3 SpotCell => job.GetTarget(Spot).Cell;

    private bool IsGettingAway => job.GetTarget(SafeCell).IsValid;

    public static void UseSpot(Job job, Building_SlaughterSpot spot)
    {
        job.SetTarget(Spot, spot);

        // To carry an animal that is already downed.
        job.count = 1;
    }

    // Whether this creature is already running or staying away from this animal, as the last steps of its slaughter.
    public static bool IsGettingAwayFrom(Pawn animal, Pawn handler) =>
        handler.jobs?.curDriver is JobDriver_SmartSlaughter { IsGettingAway: true } driver && driver.Victim == animal;

    // Otherwise, a handler who waits would seem stuck.
    public override string GetReport() =>
        IsGettingAway ? "SmartHunter.Slaughter.GettingAway".Translate(Victim.LabelShort) : base.GetReport();

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(Victim, job, errorOnFailed: errorOnFailed)
        && (!UsesSpot || pawn.Reserve(job.GetTarget(Spot), job, errorOnFailed: errorOnFailed));

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnAggroMentalState(Animal);

        // Cancelling the slaughter after the cut changes nothing: the animal still explodes.
        this.FailOn(() => !IsGettingAway && (IsAnimalLost() || IsSpotLost()));
        AddFinishAction(_ => pawn.roping?.DropRopes());

        // The same steps whatever the situation, because the game saves the number of the current one.
        Toil goToAnimal = Toils_Goto.GotoThing(Animal, PathEndMode.Touch);
        Toil goToDownedAnimal = Toils_Goto.GotoThing(Animal, PathEndMode.Touch);
        yield return Toils_Jump.JumpIf(goToAnimal, () => !UsesSpot || Victim.Position == SpotCell);
        yield return Toils_Jump.JumpIf(goToDownedAnimal, () => Victim.Downed);

        yield return Toils_Rope.GotoRopeAttachmentInteractionCell(Animal);
        yield return Toils_Rope.RopePawn(Animal);
        yield return LeadToSpot();
        yield return WaitForAnimalOnSpot();
        yield return StepAside();
        yield return Toils_Jump.Jump(goToAnimal);

        yield return goToDownedAnimal;
        yield return Toils_Haul.StartCarryThing(Animal);
        yield return Toils_Haul.CarryHauledThingToCell(Spot);
        yield return Toils_General.Do(PutDownOnSpot);

        yield return goToAnimal;
        yield return Toils_General.WaitWith(Animal, JobDriver_Slaughter.SlaughterDuration, useProgressBar: true);
        yield return Toils_General.Do(CutAnimal);
        Toil getAway = GetAway();
        yield return getAway;
        yield return StayAway(getAway);
    }

    // Gone, or no longer to be slaughtered. The game never counts an animal that is being carried as one to slaughter.
    private bool IsAnimalLost() =>
        Victim.Spawned
            ? !job.ignoreDesignations && !Victim.ShouldBeSlaughtered()
            : pawn.carryTracker.CarriedThing != Victim;

    private bool IsSpotLost() => UsesSpot && !(job.GetTarget(Spot).Thing is Building_SlaughterSpot { Spawned: true } spot && spot.Accepts(Victim));

    // At the animal's pace, as the game does. The rope breaks when the animal cannot follow: the job then ends.
    private Toil LeadToSpot()
    {
        Toil toil = Toils_Goto.Goto(Spot, PathEndMode.OnCell);
        toil.AddPreInitAction(() => locomotionUrgencySameAs = Victim);
        toil.AddFinishAction(() => locomotionUrgencySameAs = null);
        toil.FailOn(() => !pawn.roping.IsRopingOthers);
        return toil;
    }

    // Once the handler is on the spot, the animal comes to the same cell.
    private Toil WaitForAnimalOnSpot()
    {
        Toil toil = ToilMaker.MakeToil(nameof(WaitForAnimalOnSpot));
        toil.tickIntervalAction = _ =>
        {
            if (Victim.Position == SpotCell)
            {
                ReadyForNextToil();
            }
        };
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        toil.FailOn(() => !pawn.roping.IsRopingOthers);
        return toil;
    }

    // Leaves the spot to the animal, which stays there. The handler can then run straight away from it.
    private Toil StepAside()
    {
        Toil toil = ToilMaker.MakeToil(nameof(StepAside));
        toil.initAction = () =>
        {
            PawnUtility.ForceWait(Victim, JobDriver_Slaughter.SlaughterDuration, pawn);
            foreach (IntVec3 direction in GenAdj.CardinalDirections)
            {
                IntVec3 cell = SpotCell + direction;
                if (cell.InBounds(Map) && cell.Standable(Map) && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly))
                {
                    pawn.pather.StartPath(cell, PathEndMode.OnCell);
                    return;
                }
            }

            ReadyForNextToil();
        };
        toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
        return toil;
    }

    private void PutDownOnSpot()
    {
        if (!pawn.carryTracker.TryDropCarriedThing(SpotCell, ThingPlaceMode.Direct, out _))
        {
            EndJobWith(JobCondition.Incompletable);
        }
    }

    private void CutAnimal()
    {
        pawn.records.Increment(RecordDefOf.AnimalsSlaughtered);
        if (!SafeSlaughter.UsesFatalCut(Victim))
        {
            ExecutionUtility.DoExecutionByCut(pawn, Victim);
            EndJobWith(JobCondition.Succeeded);
            return;
        }

        Victim.health.DropBloodFilth();
        SoundDefOf.Execute_Cut.PlayOneShot(Victim);
        Hediff_FatalCut.Give(Victim, pawn);
        pawn.roping?.DropRopes();
    }

    private Toil GetAway()
    {
        Toil toil = ToilMaker.MakeToil(nameof(GetAway));
        toil.initAction = () =>
        {
            // The job also ends here when there is nowhere to run.
            if (!IsAboutToExplode()
                || !RCellFinder.TryFindDirectFleeDestination(
                    Victim.Position, SlaughterDecision.SafeDistance, pawn, out IntVec3 safeCell))
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }

            job.SetTarget(SafeCell, safeCell);
            job.locomotionUrgency = LocomotionUrgency.Sprint;
            pawn.pather.StartPath(safeCell, PathEndMode.OnCell);
        };
        toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
        return toil;
    }

    // The job ends with this step. The cell reached can be within the blast, when the game found none farther in sight.
    private Toil StayAway(Toil getAway)
    {
        Toil toil = ToilMaker.MakeToil(nameof(StayAway));
        toil.tickIntervalAction = delta =>
        {
            if (!IsAboutToExplode())
            {
                ReadyForNextToil();
            }
            else if (pawn.IsHashIntervalTick(TicksBetweenEscapes, delta) && IsInBlast())
            {
                JumpToToil(getAway);
            }
        };
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        return toil;
    }

    private bool IsAboutToExplode() => Victim.Spawned && SafeSlaughter.HasFatalCut(Victim);

    // Walls stop the explosion.
    private bool IsInBlast() =>
        SlaughterDecision.IsWithinBlastRadius(pawn.Position.DistanceTo(Victim.Position))
        && GenSight.LineOfSight(Victim.Position, pawn.Position, Map, skipFirstCell: true);

    // The game only calls these from the steps that this class replaces.
    protected override bool HasRopeeArrived(Pawn ropee, bool roperWaitingAtDest) => ropee.Position == SpotCell;

    protected override void ProcessArrivedRopee(Pawn ropee)
    {
    }

    protected override bool ShouldOpportunisticallyRopeAnimal(Pawn animal) => false;
}
