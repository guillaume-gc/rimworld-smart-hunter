using System;
using System.Collections.Generic;
using SmartHunter.Logic;
using RimWorld;
using Verse;
using static SmartHunter.DevTools.HuntingTestTools;

namespace SmartHunter.DevTools;

// A test of Docs/manual-tests.md that runs with one button. The player checks the expected result. start returns false
// when the test cannot start, because no colonist can do its work.
public sealed class HuntingTest(string labelKey, string expectedKey, Func<Map, bool> start)
{
    public string LabelKey => labelKey;

    public string ExpectedKey => expectedKey;

    public Func<Map, bool> Start => start;

    // What the test does by itself once it is running, if anything: Next runs once, as soon as NextIsDue returns true
    // for the number of ticks since the start.
    public Func<int, bool> NextIsDue { get; init; }

    public Action Next { get; init; }

    // Null when the test can always run. Otherwise, tells whether it can, and UnavailableKey tells why not.
    public Func<bool> CanRun { get; init; }

    public string UnavailableKey { get; init; }
}

// The tests, in the order of Docs/manual-tests.md. Each one starts just before what it checks, so that its result shows
// within seconds. They run one at a time, because they share the hunters and the test settings.
public static class HuntingTests
{
    // Bleeds, but its blood loss never grows.
    private const string PreyWithoutBloodLoss = "Dryad_Basic";

    private const string ExplodingAnimal = "Boomalope";

    // Hours until the prey is downed, to compare with the default threshold of 6 hours.
    private const float JustAboveThreshold = 6.5f;
    private const float AboveThreshold = 7f;
    private const float UnderThreshold = 3f;
    private const float DownedSoon = 1f;

    // Hours until a prey that is already downed dies.
    private const float DeadSoon = 1f;

    // Long enough for a colonist to bring another animal to the slaughter spot first.
    private const float DeadLater = 6f;

    // Long enough to see the animal alive: 1 second at normal speed.
    private const int TicksBeforeDeath = 60;

    // Long enough to see the mark of the corpse, but too short for a colonist to store it: 2 seconds at normal speed.
    private const int TicksBeforeRotten = 120;

    public static readonly IReadOnlyList<HuntingTest> All =
    [
        new("SmartHunter.Test.NotHunted", "SmartHunter.Test.NotHunted.Expected",
            map => Begin(map, PreyState.BleedingOut, DownedSoon)),

        new("SmartHunter.Test.Hostile", "SmartHunter.Test.Hostile.Expected",
            map => Begin(map, PreyState.BleedingOut, UnderThreshold, temper: PreyTemper.Hostile)),

        new("SmartHunter.Test.Loading", "SmartHunter.Test.Loading.Expected",
            map => Begin(map, PreyState.BleedingOut, AboveThreshold))
        {
            // Pauses during the hunt, so that the save holds a hunt in progress.
            NextIsDue = _ => PreyIsBeingHunted(),
            Next = PauseToSave,
        },

        // With this group only. The unit tests cover the other groups, which follow the same code.
        UrgentHaulingTest("SmartHunter.Test.HaulPrey", "SmartHunter.Test.HaulPrey.Expected",
            AnimalRole.DesignatedPrey, UrgentHaulingGroups.DesignatedPrey, CorpseIsMarked),

        // With the setting that would mark the corpse if Allow Tool was enabled.
        UrgentHaulingTest("SmartHunter.Test.WithoutAllowTool", "SmartHunter.Test.WithoutAllowTool.Expected",
            AnimalRole.WildAnimal, UrgentHaulingGroups.All, CorpseHasNoMarkAtAll, withAllowTool: false),

        new("SmartHunter.Test.DownedLeft", "SmartHunter.Test.DownedLeft.Expected",
            map => Begin(map, PreyState.DownedBleedingOut, DeadSoon, leaveDownedPrey: true)),

        // The player gives the order in the right-click menu, whose text is part of the test.
        new("SmartHunter.Test.ForceHunt", "SmartHunter.Test.ForceHunt.Expected",
            map => Begin(map, PreyState.BleedingOut, UnderThreshold))
        {
            // Nobody hunts this prey without the order.
            NextIsDue = _ => PreyIsBeingHunted(),
            Next = PauseToSave,
        },

        new("SmartHunter.Test.WithoutBloodLoss", "SmartHunter.Test.WithoutBloodLoss.Expected",
            map => Begin(map, PreyState.DownedBleedingOut, DeadSoon, leaveDownedPrey: true, kindName: PreyWithoutBloodLoss))
        {
            CanRun = () => ModsConfig.IdeologyActive,
            UnavailableKey = "SmartHunter.Test.NeedsIdeology",
        },

        // The hunt is ordered before the prey is left.
        new("SmartHunter.Test.PrioritizedHunt", "SmartHunter.Test.PrioritizedHunt.Expected",
            map => Begin(map, PreyState.BleedingOut, JustAboveThreshold, waitForOrder: true)
                && OrderWorkOnAnimal(map) != null),

        // A wild animal dies by itself, and its corpse is already rotten.
        new("SmartHunter.Test.RottenNotHauled", "SmartHunter.Test.RottenNotHauled.Expected",
            map => Begin(map, PreyState.BleedingOut, UnderThreshold, role: AnimalRole.WildAnimal))
        {
            NextIsDue = ticks => ticks >= TicksBeforeDeath,
            Next = () =>
            {
                if (KillAnimalByToxicBuildup())
                {
                    HasPassed = CorpseIsRotten() && !CorpseIsMarked();
                }
            },
            CanRun = () => UrgentHauling.IsActive,
            UnavailableKey = "SmartHunter.Test.NeedsAllowTool",
        },

        // A wild animal dies as soon as the test starts, so that the test only has to wait for its corpse to rot.
        new("SmartHunter.Test.RotsBeforeHauled", "SmartHunter.Test.RotsBeforeHauled.Expected",
            map =>
            {
                if (!Begin(map, PreyState.BleedingOut, UnderThreshold, role: AnimalRole.WildAnimal))
                {
                    return false;
                }

                KillAnimal();
                return true;
            })
        {
            NextIsDue = ticks => ticks >= TicksBeforeRotten,
            Next = () =>
            {
                bool wasMarked = CorpseIsMarked();
                if (RotCorpse())
                {
                    HasPassed = wasMarked && CorpseIsRotten() && !CorpseIsMarked();
                }
            },
            CanRun = () => UrgentHauling.IsActive,
            UnavailableKey = "SmartHunter.Test.NeedsAllowTool",
        },

        new("SmartHunter.Test.FatalCut", "SmartHunter.Test.FatalCut.Expected",
            map => Begin(map, PreyState.Healthy, role: AnimalRole.SlaughteredAnimal, kindName: ExplodingAnimal))
        {
            // The game only records slaughters with Ideology.
            NextIsDue = _ => AnimalIsDead(),
            Next = () =>
            {
                if (ModsConfig.IdeologyActive)
                {
                    HasPassed = WasRecordedAsSlaughter(Find.TickManager.TicksGame - startTick);
                }
            },
        },

        // Colonists do not run away while they follow an order: the handler has to get away before the second one.
        new("SmartHunter.Test.OrderedFatalCut", "SmartHunter.Test.OrderedFatalCut.Expected",
            map => Begin(map, PreyState.Healthy, role: AnimalRole.SlaughteredAnimal, kindName: ExplodingAnimal,
                waitForOrder: true) && OrderSlaughterThenKnife(map))
        {
            // Pauses while the handler gets away, so that the save holds a queued order and an animal about to explode.
            NextIsDue = _ => HandlerIsGettingAway(),
            Next = PauseToSave,
        },

        // The same situation as FatalCut, with the setting off.
        new("SmartHunter.Test.VanillaSlaughter", "SmartHunter.Test.VanillaSlaughter.Expected",
            map => Begin(map, PreyState.Healthy, role: AnimalRole.SlaughteredAnimal, kindName: ExplodingAnimal,
                slaughterSafely: false)),

        new("SmartHunter.Test.SlaughterSpot", "SmartHunter.Test.SlaughterSpot.Expected",
            map => Begin(map, PreyState.Healthy, role: AnimalRole.SlaughteredAnimal, kindName: ExplodingAnimal,
                withSlaughterSpot: true, waitForSlaughterSpot: true, otherAnimal: PreyState.Healthy)),

        // One animal is led to the spot, and the other one is carried. Both are killed as in the vanilla game.
        new("SmartHunter.Test.OrdinarySlaughterSpot", "SmartHunter.Test.OrdinarySlaughterSpot.Expected",
            map => Begin(map, PreyState.Healthy, DeadLater, role: AnimalRole.SlaughteredAnimal,
                withSlaughterSpot: true, waitForSlaughterSpot: true, otherAnimal: PreyState.DownedBleedingOut)),

        // Paused, so that the player can choose the animals of the spot before the slaughter.
        new("SmartHunter.Test.SlaughterSpotChoice", "SmartHunter.Test.SlaughterSpotChoice.Expected",
            map =>
            {
                if (!Begin(map, PreyState.Healthy, role: AnimalRole.SlaughteredAnimal, waitForOrder: true,
                        withSlaughterSpot: true))
                {
                    return false;
                }

                PlaceWoodNearSlaughterSpot(map);
                return true;
            }),
    ];

    private static HuntingTest pendingTest;
    private static int startTick;

    // The result of the last test started, for those that check it themselves. Null for the others, or until it is known.
    public static bool? HasPassed { get; private set; }

    // Returns false when the test cannot start.
    public static bool Start(HuntingTest test, Map map)
    {
        Cancel();
        HasPassed = null;
        if (!test.Start(map))
        {
            return false;
        }

        if (test.Next != null)
        {
            pendingTest = test;
            startTick = Find.TickManager.TicksGame;
        }

        return true;
    }

    // Forgets what the running test still had to do.
    public static void Cancel() => pendingTest = null;

    // Called every frame while the test tools are open.
    public static void Update()
    {
        if (pendingTest == null || !pendingTest.NextIsDue(Find.TickManager.TicksGame - startTick))
        {
            return;
        }

        Action next = pendingTest.Next;
        Cancel();
        next();
    }

    private static void PauseToSave()
    {
        Find.TickManager.Pause();
        Messages.Message("SmartHunter.Test.Loading.Save".Translate(), MessageTypeDefOf.CautionInput, historical: false);
    }

    // A test in which an animal dies by itself. It is bleeding out, so that no hunter is hunting it when it dies, even when
    // it is designated for hunting. withAllowTool tells whether the test needs Allow Tool, or needs it to be disabled.
    // isAsExpected checks the corpse.
    private static HuntingTest UrgentHaulingTest(
        string labelKey, string expectedKey, AnimalRole role, UrgentHaulingGroups groups, Func<bool> isAsExpected,
        bool withAllowTool = true) =>
        new(labelKey, expectedKey,
            map => Begin(map, PreyState.BleedingOut, UnderThreshold, role: role, urgentHaulingGroups: groups))
        {
            NextIsDue = ticks => ticks >= TicksBeforeDeath,
            Next = () =>
            {
                if (KillAnimal())
                {
                    HasPassed = isAsExpected();
                }
            },
            CanRun = () => UrgentHauling.IsActive == withAllowTool,
            UnavailableKey = withAllowTool ? "SmartHunter.Test.NeedsAllowTool" : "SmartHunter.Test.NeedsNoAllowTool",
        };

    // Resets everything, applies the settings of the test, spawns its animal and sends the hunters to work. With
    // waitForOrder, pauses the game instead, so that an order can be given first. otherAnimal is the state of a second
    // animal, if any, spawned before the main one. Returns false when there is no
    // hunter, or none who can slaughter the animal of a slaughter test.
    private static bool Begin(
        Map map,
        PreyState state,
        float hoursLeft = 0f,
        PreyTemper temper = PreyTemper.Peaceful,
        bool leaveDownedPrey = SmartHunterSettings.DefaultLeaveDownedPrey,
        AnimalRole role = AnimalRole.DesignatedPrey,
        UrgentHaulingGroups urgentHaulingGroups = SmartHunterSettings.DefaultUrgentHaulingGroups,
        bool slaughterSafely = SmartHunterSettings.DefaultSlaughterSafely,
        string kindName = null,
        bool waitForOrder = false,
        bool withSlaughterSpot = false,
        bool waitForSlaughterSpot = SmartHunterSettings.DefaultWaitForSlaughterSpot,
        PreyState? otherAnimal = null)
    {
        if (!Reset(map))
        {
            return false;
        }

        SmartHunterMod.Settings.LeaveDownedPrey = leaveDownedPrey;
        SmartHunterMod.Settings.UrgentHaulingGroups = urgentHaulingGroups;
        SmartHunterMod.Settings.SlaughterSafely = slaughterSafely;
        SmartHunterMod.Settings.WaitForSlaughterSpot = waitForSlaughterSpot;
        if (waitForOrder)
        {
            // Before the prey is there: a hunter who is no longer drafted looks for work at once, and would hunt it.
            Undraft(map);
            Find.TickManager.Pause();
        }

        if (withSlaughterSpot)
        {
            PlaceSlaughterSpot(map);
        }

        if (role == AnimalRole.SlaughteredAnimal)
        {
            EnableHandling(map);
        }

        if (otherAnimal is { } otherState)
        {
            SpawnAnimalNearHunters(map, otherState, temper, hoursLeft, role, kindName);
        }

        SpawnAnimalNearHunters(map, state, temper, hoursLeft, role, kindName);
        if (role == AnimalRole.SlaughteredAnimal && !CanBeSlaughtered(map))
        {
            return false;
        }

        if (!waitForOrder)
        {
            SendHunters(map);
        }

        return true;
    }
}
