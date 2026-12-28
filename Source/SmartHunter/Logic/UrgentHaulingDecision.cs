using System;

namespace SmartHunter.Logic;

// The setting: the groups whose corpses are hauled urgently. A creature belongs to one group at most.
[Flags]
public enum UrgentHaulingGroups
{
    None = 0,

    // Designated for hunting, whatever the creature is: an animal, an insectoid or a wild man.
    DesignatedPrey = 1,

    // Without a faction, and not designated for hunting.
    WildAnimals = 2,

    ColonyAnimals = 4,

    // Except those of the colony.
    Insectoids = 8,

    // Those of visitors, traders or raiders, for example.
    OtherFactionAnimals = 16,

    All = DesignatedPrey | WildAnimals | ColonyAnimals | Insectoids | OtherFactionAnimals,
}

// The setting that UrgentHaulingGroups replaced, only read from the settings files written up to version 1.2.1. The names
// are those written in these files.
public enum OldUrgentHaulingScope
{
    AllAnimals,
    AllExceptColonyAnimals,
    DesignatedPrey,
    None,
}

public static class UrgentHaulingDecision
{
    // Without insectoids: hauling their corpses can send colonists into an infestation.
    public const UrgentHaulingGroups DefaultGroups = UrgentHaulingGroups.All & ~UrgentHaulingGroups.Insectoids;

    public static bool ShouldHaulUrgently(
        UrgentHaulingGroups groups,
        bool isDesignatedPrey,
        bool isAnimal,
        bool isInsectoid,
        bool belongsToColony,
        bool hasFaction)
    {
        UrgentHaulingGroups group = GroupOf(isDesignatedPrey, isAnimal, isInsectoid, belongsToColony, hasFaction);
        return (groups & group) != 0;
    }

    // Whether a corpse of these groups is marked when the creature dies. It can already be rotten then, such as after toxic
    // buildup.
    public static bool ShouldMarkCorpse(bool doNotHaulRotten, bool isRotten) => !doNotHaulRotten || !isRotten;

    // Whether a marked corpse loses its mark when it goes from one stage of rot to another. Only when it has just rotted: a
    // corpse marked by the player once rotten keeps its mark when it dries out later. Without any group, this mod marks
    // nothing, so it removes no mark either. unmarkWhenRotten has no effect without doNotHaulRotten.
    public static bool ShouldUnmarkCorpse(
        UrgentHaulingGroups groups,
        bool doNotHaulRotten,
        bool unmarkWhenRotten,
        bool hasJustRotted,
        bool isAnimalOrWildMan) =>
        doNotHaulRotten && unmarkWhenRotten && hasJustRotted && isAnimalOrWildMan && groups != UrgentHaulingGroups.None;

    // The groups that keep what the player chose with the old setting. AllAnimals was its default, which was never written in
    // the settings file: it cannot be told from a player who chose nothing, and gives the default groups.
    public static UrgentHaulingGroups GroupsOf(OldUrgentHaulingScope scope) => scope switch
    {
        OldUrgentHaulingScope.AllExceptColonyAnimals => UrgentHaulingGroups.All & ~UrgentHaulingGroups.ColonyAnimals,
        OldUrgentHaulingScope.DesignatedPrey => UrgentHaulingGroups.DesignatedPrey,
        OldUrgentHaulingScope.None => UrgentHaulingGroups.None,
        _ => DefaultGroups,
    };

    // The first group that matches. None for a creature that is never hauled urgently, such as a colonist.
    private static UrgentHaulingGroups GroupOf(
        bool isDesignatedPrey,
        bool isAnimal,
        bool isInsectoid,
        bool belongsToColony,
        bool hasFaction)
    {
        if (isDesignatedPrey)
        {
            return UrgentHaulingGroups.DesignatedPrey;
        }

        if (!isAnimal)
        {
            return UrgentHaulingGroups.None;
        }

        if (belongsToColony)
        {
            return UrgentHaulingGroups.ColonyAnimals;
        }

        if (isInsectoid)
        {
            return UrgentHaulingGroups.Insectoids;
        }

        return hasFaction ? UrgentHaulingGroups.OtherFactionAnimals : UrgentHaulingGroups.WildAnimals;
    }
}
