using System.Collections.Generic;
using System.Linq;
using SmartHunter.Logic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace SmartHunter.DevTools;

// What the tests of HuntingTests are made of: resetting the situation, setting up the hunters and spawning animals.
public static class HuntingTestTools
{
    // A muffalo can turn manhunter when hurt. An elk never does, and is about as large and as tough.
    private const string DangerousPreyKind = "Muffalo";
    private const string PeacefulPreyKind = "Elk";

    private const string Rifle = "Gun_BoltActionRifle";

    // In blood loss gained per day.
    private const float FastBleedRate = 0.6f;

    // An injury never takes more than this share of the torso's health, so that it cannot destroy it.
    private const float MaxTorsoDamageShare = 0.6f;

    // Prey are spawned at this distance from a hunter, in cells: near enough to be shot soon.
    private const float MinPreyDistance = 15f;
    private const int MaxPreyDistance = 30;

    // From a hunter too: the animals are then out of range of an explosion on the spot.
    private const int MaxSpotDistance = 8;

    // The animals spawned, and the weapons and wood given since the last reset. Not saved: after loading a save, the items
    // and the corpses of the animals stay in the game.
    private static readonly List<Pawn> SpawnedAnimals = [];
    private static readonly List<Thing> GivenItems = [];

    // The hour at which a new game starts.
    private const int StartHour = 6;

    public enum PreyState
    {
        Healthy,
        BleedingOut,
        DownedBleedingOut,
    }

    // How the spawned animal reacts to being hunted.
    public enum PreyTemper
    {
        // Never turns manhunter when hurt.
        Peaceful,

        // Can turn manhunter when hurt.
        Dangerous,

        // Of a dangerous kind, but kept from moving and from ever turning manhunter.
        Neutralized,

        // Already manhunter.
        Hostile,
    }

    // What the spawned animal is for the colony.
    public enum AnimalRole
    {
        DesignatedPrey,
        WildAnimal,

        // Of the colony, and marked for slaughter.
        SlaughteredAnimal,
    }

    // Removes what could keep a test from running: what the tools added, the wild animals, the slaughter spots, the fires, the
    // time of day, and the wounds, mental states and schedules of the colonists. Then applies the mod's default settings, without changing the
    // player's, and sets up the hunters. Returns false, after telling the player why, when there is no hunter.
    public static bool Reset(Map map, bool showResult = false)
    {
        foreach (Pawn animal in SpawnedAnimals)
        {
            DestroyIfPresent(animal.Dead ? animal.Corpse : animal);
        }

        foreach (Thing item in GivenItems)
        {
            DestroyIfPresent(item);
        }

        SpawnedAnimals.Clear();
        GivenItems.Clear();
        NeutralizedPrey.Clear();
        RemoveWildAnimals(map);
        DestroyAll(map, SmartHunterDefOf.SmartHunter_SlaughterSpot);

        // The explosion of an animal can start some. This includes the fires on creatures.
        DestroyAll(map, ThingDefOf.Fire);
        SetClockToMorning(map);
        foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned.ToList())
        {
            MakeAble(colonist);
            if (colonist.timetable != null)
            {
                // The game's default schedule.
                colonist.timetable = new Pawn_TimetableTracker(colonist);
            }
        }

        SmartHunterMod.UseTestSettings();
        return SetUpHunters(map, showResult);
    }

    public static IEnumerable<Pawn> Hunters(Map map) =>
        map.mapPawns.FreeColonistsSpawned.Where(colonist => !colonist.WorkTypeIsDisabled(WorkTypeDefOf.Hunting));

    // Places a slaughter spot between the hunters and the animals, and removes the plants around it, so that the fire is soon
    // out.
    public static void PlaceSlaughterSpot(Map map)
    {
        IntVec3 root = Hunters(map).FirstOrDefault()?.Position ?? map.Center;
        if (!CellFinder.TryFindRandomCellNear(root, map, MaxSpotDistance,
                cell => cell.DistanceTo(root) <= MaxSpotDistance
                        && cell.Standable(map) && !cell.Fogged(map) && cell.GetEdifice(map) == null
                        && map.reachability.CanReach(root, cell, PathEndMode.OnCell, TraverseMode.PassDoors, Danger.Deadly),
                out IntVec3 spotCell))
        {
            spotCell = root;
        }

        foreach (IntVec3 cell in GenRadial.RadialCellsAround(spotCell, SlaughterSpotDecision.BlastRadius, useCenter: true))
        {
            if (cell.InBounds(map))
            {
                cell.GetPlant(map)?.Destroy();
            }
        }

        Thing spot = ThingMaker.MakeThing(SmartHunterDefOf.SmartHunter_SlaughterSpot);
        spot.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(spot, spotCell, map);
    }

    // Next to the slaughter spot: something that an explosion could burn.
    public static void PlaceWoodNearSlaughterSpot(Map map)
    {
        Thing spot = map.listerThings.ThingsOfDef(SmartHunterDefOf.SmartHunter_SlaughterSpot).First();
        Thing wood = ThingMaker.MakeThing(ThingDefOf.WoodLog);
        GivenItems.Add(wood);
        GenPlace.TryPlaceThing(wood, spot.Position + IntVec3.East, map, ThingPlaceMode.Near);
    }

    // So that the hunters also slaughter without an order. After hunting, which the other tests need first.
    public static void EnableHandling(Map map)
    {
        foreach (Pawn hunter in Hunters(map))
        {
            if (!hunter.WorkTypeIsDisabled(WorkTypeDefOf.Handling))
            {
                hunter.workSettings?.SetPriority(WorkTypeDefOf.Handling, 2);
            }
        }
    }

    // Spawns an animal near a hunter.
    public static void SpawnAnimalNearHunters(
        Map map, PreyState state, PreyTemper temper, float hoursLeft, AnimalRole role, string kindName = null)
    {
        Pawn nearbyHunter = Hunters(map).FirstOrDefault();
        IntVec3 root = nearbyHunter?.Position ?? map.Center;
        if (!CellFinder.TryFindRandomCellNear(root, map, MaxPreyDistance,
                cell => cell.Standable(map) && !cell.Fogged(map) && cell.DistanceTo(root) >= MinPreyDistance
                        && (nearbyHunter == null || nearbyHunter.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)),
                out IntVec3 cellNearHunter))
        {
            cellNearHunter = root;
        }

        SpawnAnimal(map, cellNearHunter, state, temper, hoursLeft, role, kindName);
    }

    // Whether a hunter can slaughter the last animal spawned: some cannot handle animals, or refuse because of their
    // ideology. Tells the player when none can.
    public static bool CanBeSlaughtered(Map map)
    {
        Pawn animal = SpawnedAnimals.LastOrDefault();
        if (IsInCurrentGame(animal) && Hunters(map).Any(hunter => JobAllowedByTheGame(hunter, animal) != null))
        {
            return true;
        }

        Messages.Message("SmartHunter.TestTools.NoHandler".Translate(), MessageTypeDefOf.RejectInput, historical: false);
        return false;
    }

    // Orders a colonist to hunt or slaughter the last animal spawned, as the player does with the right-click menu, then
    // unpauses the game. Returns the colonist, or null when none can do it.
    public static Pawn OrderWorkOnAnimal(Map map)
    {
        Pawn animal = SpawnedAnimals.LastOrDefault();
        if (!IsInCurrentGame(animal) || !animal.Spawned)
        {
            return null;
        }

        foreach (Pawn colonist in Hunters(map).ToList())
        {
            Job job = JobAllowedByTheGame(colonist, animal, forced: true);
            if (job != null && colonist.jobs.TryTakeOrderedJobPrioritizedWork(job, job.workGiverDef.Worker, animal.Position))
            {
                Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
                return colonist;
            }
        }

        return null;
    }

    // As OrderWorkOnAnimal, then queues an order to equip a knife placed next to the animal, as the player does with Shift.
    public static bool OrderSlaughterThenKnife(Map map)
    {
        ThingDef knifeDef = DefDatabase<ThingDef>.GetNamedSilentFail("MeleeWeapon_Knife");
        Pawn handler = knifeDef == null ? null : OrderWorkOnAnimal(map);
        if (handler == null)
        {
            return false;
        }

        Thing knife = ThingMaker.MakeThing(knifeDef, GenStuff.DefaultStuffFor(knifeDef));
        GivenItems.Add(knife);
        GenPlace.TryPlaceThing(knife, SpawnedAnimals.Last().Position, map, ThingPlaceMode.Near);
        handler.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Equip, knife), requestQueueing: true);
        return true;
    }

    // Whether a colonist gave a fatal cut to the last animal spawned, and gets away before following a queued order.
    public static bool HandlerIsGettingAway()
    {
        Pawn animal = SpawnedAnimals.LastOrDefault();
        return IsInCurrentGame(animal) && animal.Spawned
            && Hunters(animal.Map).Any(handler => JobDriver_SmartSlaughter.IsGettingAwayFrom(animal, handler));
    }

    // Spawns an animal of the given kind, or else an elk when peaceful, or a muffalo.
    // hoursLeft is only used for an animal that is bleeding out: the time until it is downed, or until it dies when it is
    // already downed.
    public static void SpawnAnimal(
        Map map,
        IntVec3 cell,
        PreyState state,
        PreyTemper temper,
        float hoursLeft = 0f,
        AnimalRole role = AnimalRole.DesignatedPrey,
        string kindName = null)
    {
        if (!cell.InBounds(map))
        {
            return;
        }

        kindName ??= temper == PreyTemper.Peaceful ? PeacefulPreyKind : DangerousPreyKind;
        PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(kindName)
                           ?? DefDatabase<PawnKindDef>.AllDefs.First(def => def.RaceProps.Animal);
        Pawn animal = PawnGenerator.GeneratePawn(kind, FactionOf(role));
        GenSpawn.Spawn(animal, cell, map);
        SpawnedAnimals.Add(animal);

        switch (state)
        {
            case PreyState.BleedingOut:
                MakeBleedOut(animal, BleedingPrey.MinBloodLossToDown, hoursLeft);
                break;
            case PreyState.DownedBleedingOut:
                // Downed by its blood loss alone. An animal can die at random when it is downed: this flag of the game
                // prevents it.
                animal.health.forceDowned = true;
                MakeBleedOut(animal, BleedingPrey.LethalBloodLoss, hoursLeft);
                animal.health.forceDowned = false;
                break;
        }

        switch (temper)
        {
            case PreyTemper.Neutralized:
                NeutralizedPrey.Add(animal);
                break;
            case PreyTemper.Hostile:
                animal.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Manhunter, forced: true);
                break;
        }

        if (role == AnimalRole.DesignatedPrey && !animal.Dead)
        {
            map.designationManager.AddDesignation(new Designation(animal, DesignationDefOf.Hunt));
        }

        if (role == AnimalRole.SlaughteredAnimal)
        {
            map.designationManager.AddDesignation(new Designation(animal, DesignationDefOf.Slaughter));
        }

        Report(animal, role, state);
    }

    // Null for a wild animal.
    private static Faction FactionOf(AnimalRole role) =>
        role == AnimalRole.SlaughteredAnimal ? Faction.OfPlayer : null;

    // Removes the blood on the ground of the whole map, old or new, and tells the player how much there was.
    public static void CleanUpBlood(Map map)
    {
        HashSet<ThingDef> bloodDefs = BloodDefs();

        // A copy, because destroying filth removes it from the game's list.
        List<Thing> blood = map.listerThings.ThingsInGroup(ThingRequestGroup.Filth)
            .Where(filth => bloodDefs.Contains(filth.def))
            .ToList();
        foreach (Thing filth in blood)
        {
            filth.Destroy();
        }

        Messages.Message("SmartHunter.TestTools.BloodCleanedUp".Translate(blood.Count),
            MessageTypeDefOf.TaskCompletion, historical: false);
    }

    // The blood and blood smears of every creature of flesh. What mechanoids leave is not blood.
    private static HashSet<ThingDef> BloodDefs() =>
        DefDatabase<ThingDef>.AllDefs
            .Where(def => def.race is { IsFlesh: true })
            .SelectMany(def => new[] { def.race.BloodDef, def.race.BloodSmearDef })
            .Where(def => def != null)
            .ToHashSet();

    // Kills the last spawned animal without a killer, and makes the hunters look for work.
    // Returns false when it is too late.
    public static bool KillAnimal()
    {
        Pawn animal = SpawnedAnimals.LastOrDefault();
        if (!IsInCurrentGame(animal) || animal.Dead)
        {
            Messages.Message("SmartHunter.TestTools.TooLate".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }

        Map map = animal.Map;
        animal.Kill(null);
        SendHunters(map);
        return true;
    }

    // As KillAnimal, but the corpse is rotten at once, as the game does after toxic buildup: the higher it is, the more
    // likely, and always at its highest.
    public static bool KillAnimalByToxicBuildup()
    {
        Pawn animal = SpawnedAnimals.LastOrDefault();
        if (IsInCurrentGame(animal) && !animal.Dead)
        {
            // Added without the game's checks, which would kill the animal before KillAnimal does.
            Hediff toxicBuildup = HediffMaker.MakeHediff(HediffDefOf.ToxicBuildup, animal);
            toxicBuildup.Severity = 1f;
            animal.health.hediffSet.AddDirect(toxicBuildup);
        }

        return KillAnimal();
    }

    // Rots the corpse of the last spawned animal at once, wherever it is, whatever the temperature.
    public static bool RotCorpse()
    {
        Corpse corpse = SpawnedAnimals.LastOrDefault()?.Corpse;
        if (!IsInCurrentGame(corpse))
        {
            Messages.Message("SmartHunter.TestTools.TooLate".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }

        corpse.GetComp<CompRottable>()?.RotImmediately();
        return true;
    }

    // Whether the corpse of the last spawned animal is marked to be hauled urgently.
    public static bool CorpseIsMarked() =>
        SpawnedAnimals.LastOrDefault()?.Corpse is { } corpse && UrgentHauling.IsMarked(corpse);

    public static bool AnimalIsDead() => SpawnedAnimals.LastOrDefault() is { Dead: true };

    // Whether the game recorded that a colonist slaughtered an animal in the last ticks: ideoligions react to this record.
    public static bool WasRecordedAsSlaughter(int ticks) =>
        Find.HistoryEventsManager.GetRecentCountWithinTicks(HistoryEventDefOf.SlaughteredAnimal, ticks) > 0;

    // Whether there is a corpse that nothing marks, whatever the mark.
    public static bool CorpseHasNoMarkAtAll() =>
        SpawnedAnimals.LastOrDefault()?.Corpse is { MapHeld: { } map } corpse
        && !map.designationManager.AllDesignationsOn(corpse).Any();

    public static bool CorpseIsRotten() => SpawnedAnimals.LastOrDefault()?.Corpse?.GetRotStage() == RotStage.Rotting;

    // Whether a hunter has started to hunt the last spawned prey.
    public static bool PreyIsBeingHunted()
    {
        Pawn prey = SpawnedAnimals.LastOrDefault();
        return IsInCurrentGame(prey) && prey.Spawned && Hunters(prey.Map).Any(hunter =>
            hunter.CurJobDef == JobDefOf.Hunt && hunter.CurJob.targetA.Thing == prey);
    }

    // A drafted hunter cannot be ordered to hunt.
    public static void Undraft(Map map)
    {
        foreach (Pawn hunter in Hunters(map).ToList())
        {
            if (hunter.Drafted)
            {
                hunter.drafter.Drafted = false;
            }
        }
    }

    // Interrupts what the hunters are doing, and gives the last spawned prey to the first one allowed to hunt it. Left to
    // choose, a hunter could wander, relax or do other work first, depending on their schedule and work priorities.
    public static void SendHunters(Map map)
    {
        Pawn prey = SpawnedAnimals.LastOrDefault();
        foreach (Pawn hunter in Hunters(map).ToList())
        {
            // Several prey can be spawned in a row: a hunt in progress goes on, unless its prey was removed.
            bool isHunting = hunter.CurJobDef == JobDefOf.Hunt && hunter.CurJob.targetA.Thing is { Destroyed: false };
            if (isHunting)
            {
                continue;
            }

            if (hunter.Downed || hunter.InMentalState)
            {
                MakeAble(hunter);
            }

            if (hunter.Drafted)
            {
                hunter.drafter.Drafted = false;
            }

            Job hunt = IsInCurrentGame(prey) && prey.Spawned ? JobAllowedByTheGame(hunter, prey) : null;
            if (hunt != null)
            {
                hunter.jobs.StartJob(hunt, JobCondition.InterruptForced);
            }
            else if (hunter.CurJob != null)
            {
                hunter.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
        }
    }

    // Asks the game's own work giver, which this mod patches: null for a prey that has to be left, or that another hunter
    // already hunts. An animal marked for slaughter is slaughtered instead.
    // forced tells whether the player gives the order.
    private static Job JobAllowedByTheGame(Pawn colonist, Pawn animal, bool forced = false)
    {
        bool isSlaughter = animal.ShouldBeSlaughtered();
        WorkTypeDef workType = isSlaughter ? WorkTypeDefOf.Handling : WorkTypeDefOf.Hunting;
        if (colonist.WorkTypeIsDisabled(workType))
        {
            return null;
        }

        foreach (WorkGiverDef workGiverDef in workType.workGiversByPriority)
        {
            if (workGiverDef.Worker is WorkGiver_Scanner workGiver
                && (!isSlaughter || workGiver is WorkGiver_Slaughter)
                && !workGiver.ShouldSkip(colonist, forced)
                && workGiver.HasJobOnThing(colonist, animal, forced))
            {
                Job job = workGiver.JobOnThing(colonist, animal, forced);
                if (job != null)
                {
                    job.workGiverDef = workGiverDef;
                }

                return job;
            }
        }

        return null;
    }

    // Every hunter gets hunting enabled, the best shooting and melee skills so that they rarely miss, a weapon, ammunition
    // if an ammunition mod is used, and all their needs filled, so that they hunt instead of eating or sleeping.
    // Those without a ranged weapon get a rifle, and drop any other weapon they hold.
    private static bool SetUpHunters(Map map, bool showResult)
    {
        List<Pawn> hunters = Hunters(map).ToList();
        int unableToHunt = map.mapPawns.FreeColonistsSpawned.Count - hunters.Count;
        if (hunters.Count == 0)
        {
            Messages.Message(
                unableToHunt == 0
                    ? "SmartHunter.TestTools.NoColonist".Translate()
                    : "SmartHunter.TestTools.NoHunter".Translate(unableToHunt),
                MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }

        int weaponsGiven = 0;
        int weaponsRefilled = 0;
        foreach (Pawn hunter in hunters)
        {
            hunter.workSettings?.SetPriority(WorkTypeDefOf.Hunting, 1);
            MaximizeSkill(hunter, SkillDefOf.Shooting);
            MaximizeSkill(hunter, SkillDefOf.Melee);

            bool needsWeapon = hunter.equipment?.Primary?.def.IsRangedWeapon != true;
            if (needsWeapon && GiveWeapon(hunter, Rifle))
            {
                weaponsGiven++;
            }

            if (HunterAmmunition.Refill(hunter))
            {
                weaponsRefilled++;
            }

            FillNeeds(hunter);
        }

        if (showResult)
        {
            Messages.Message(
                "SmartHunter.TestTools.ResetDone".Translate(hunters.Count, weaponsGiven, weaponsRefilled, unableToHunt),
                MessageTypeDefOf.TaskCompletion, historical: false);
        }

        return true;
    }

    private static void MaximizeSkill(Pawn hunter, SkillDef skillDef)
    {
        SkillRecord skill = hunter.skills?.GetSkill(skillDef);
        if (skill != null)
        {
            skill.Level = SkillRecord.MaxLevel;
        }
    }

    private static bool GiveWeapon(Pawn hunter, string weaponDefName)
    {
        ThingDef weaponDef = DefDatabase<ThingDef>.GetNamed(weaponDefName);
        if (weaponDef == null || hunter.equipment == null)
        {
            return false;
        }

        var weapon = (ThingWithComps)ThingMaker.MakeThing(weaponDef, GenStuff.DefaultStuffFor(weaponDef));
        hunter.equipment.MakeRoomFor(weapon);
        hunter.equipment.AddEquipment(weapon);
        GivenItems.Add(weapon);
        return true;
    }

    // Fills every need: food, rest, recreation, and those that DLCs or other mods add.
    private static void FillNeeds(Pawn hunter)
    {
        if (hunter.needs == null)
        {
            return;
        }

        foreach (Need need in hunter.needs.AllNeeds)
        {
            need.CurLevelPercentage = 1f;
        }
    }

    // False for what was added before loading a save: it belongs to a game that is no longer played.
    private static bool IsInCurrentGame(Thing thing) =>
        thing is { Destroyed: false, MapHeld: not null } && Find.Maps.Contains(thing.MapHeld);

    // Sets the clock to 6 in the morning of the same day, so that starting many tests does not make days go by. It moves the
    // date of the game's start, not the ticks counted since: going back on these would leave cooldowns and cached values
    // in the future, and block them for hours.
    private static void SetClockToMorning(Map map)
    {
        TickManager tickManager = Find.TickManager;
        int ticksSinceMorning = GenLocalDate.DayTick(map) - StartHour * GenDate.TicksPerHour;
        int gameStartTick = tickManager.gameStartAbsTick - ticksSinceMorning;

        // The game takes 0 for "not set".
        tickManager.gameStartAbsTick = gameStartTick == 0 ? 1 : gameStartTick;
    }

    // Heals the colonist, and ends their mental state and stun.
    private static void MakeAble(Pawn colonist)
    {
        // Does not return the parts replaced by an artificial one.
        foreach (Hediff_MissingPart missingPart in colonist.health.hediffSet.GetMissingPartsCommonAncestors().ToList())
        {
            colonist.health.RestorePart(missingPart.Part);
        }

        // Wounds, illnesses, blood loss, addictions. The game marks what cannot be cured, such as the effects of genes.
        foreach (Hediff hediff in colonist.health.hediffSet.hediffs.ToList())
        {
            bool isCurable = hediff.def.isBad && hediff.def.everCurableByItem;
            bool isBodyPart = hediff.def.countsAsAddedPartOrImplant || hediff is Hediff_AddedPart or Hediff_MissingPart;

            // Removing one can remove others.
            if (isCurable && !isBodyPart && colonist.health.hediffSet.hediffs.Contains(hediff))
            {
                colonist.health.RemoveHediff(hediff);
            }
        }

        colonist.MentalState?.RecoverFromState();
        colonist.stances?.stunner?.StopStun();
    }

    // So that hunters have no other prey than the one of the test. This also removes the prey spawned before loading a
    // save. The animals of the colony, or of visitors, have a faction: they stay.
    private static void RemoveWildAnimals(Map map)
    {
        // A copy, because destroying an animal removes it from the game's list.
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
        {
            if (pawn.RaceProps.Animal && pawn.Faction == null)
            {
                DestroyIfPresent(pawn);
            }
        }
    }

    private static void DestroyAll(Map map, ThingDef def)
    {
        // A copy, because destroying a thing removes it from the game's list.
        foreach (Thing thing in map.listerThings.ThingsOfDef(def).ToList())
        {
            thing.Destroy();
        }
    }

    private static void DestroyIfPresent(Thing thing)
    {
        if (IsInCurrentGame(thing))
        {
            thing.Destroy();
        }
    }

    // Bleeds fast, with enough blood loss to reach the target in the given time.
    private static void MakeBleedOut(Pawn prey, float targetBloodLoss, float hoursLeft)
    {
        float bleedRate = Bleed(prey, FastBleedRate);
        float daysLeft = hoursLeft / GenDate.HoursPerDay;
        float bloodLossLeft = bleedRate * daysLeft;
        float currentBloodLoss = targetBloodLoss - bloodLossLeft;
        if (currentBloodLoss > 0f)
        {
            Hediff hediff = HediffMaker.MakeHediff(HediffDefOf.BloodLoss, prey);
            hediff.Severity = currentBloodLoss;
            prey.health.AddHediff(hediff);
        }
    }

    // Cuts the torso so that the prey bleeds at about the given rate, and returns the rate it actually bleeds at.
    private static float Bleed(Pawn prey, float bleedRate)
    {
        BodyPartRecord torso = prey.RaceProps.body.corePart;
        var cut = (Hediff_Injury)HediffMaker.MakeHediff(HediffDefOf.Cut, prey, torso);
        cut.Severity = 1f;
        prey.health.AddHediff(cut, torso);

        // The bleed rate grows linearly with the cut's severity: measure it at 1, then scale.
        float bleedRatePerSeverity = prey.health.hediffSet.BleedRateTotal;
        if (bleedRatePerSeverity > 0f)
        {
            float severityForBleedRate = bleedRate / bleedRatePerSeverity;
            float maxSeverity = torso.def.GetMaxHealth(prey) * MaxTorsoDamageShare;
            cut.Severity = Mathf.Min(severityForBleedRate, maxSeverity);
            prey.health.hediffSet.DirtyCache();
        }

        return prey.health.hediffSet.BleedRateTotal;
    }

    private static void Report(Pawn animal, AnimalRole role, PreyState state)
    {
        string downed = Delay(BleedingPrey.TicksUntilDowned(animal));
        string death = Delay(BleedingPrey.TicksUntilDeath(animal));
        Log.Message($"[Smart Hunter] Spawned {state} {role} {animal.LabelShort}: " +
                    $"bleed rate {animal.health.hediffSet.BleedRateTotal:0.###}/day, downed {animal.Downed}, dead {animal.Dead}, " +
                    $"expected to be downed {downed}, to die {death}.");
    }

    private static string Delay(int ticks)
    {
        float hours = ticks / (float)GenDate.TicksPerHour;
        return ticks == int.MaxValue ? "never" : $"in {hours:0.#} h";
    }
}
