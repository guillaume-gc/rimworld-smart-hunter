namespace SmartHunter.Logic;

// What the slaughter decision needs to know about an animal. Each member is only read when the decision needs it.
public interface ISlaughterSituation
{
    bool HasFatalCut { get; }

    // Another animal with a fatal cut is within the safe distance. The most expensive member: read last.
    bool IsNearFatalCut { get; }
}

public enum SlaughterRefusal
{
    None,
    AlreadyCut,
    NearFatalCut,

    // The killing spot is not available.
    SpotReserved,
    SpotHoldsCorpse,
    SpotNearFire,
    SpotNearExplodingAnimal,
}

public static class SlaughterDecision
{
    // In cells. Copied from the game: how far colonists run from something about to explode. It is more than the blast
    // radius: see KillingSpotDecision.
    public const float SafeDistance = 9f;

    public static bool UsesFatalCut(bool isEnabled, bool isExploding) => isEnabled && isExploding;

    // Why no handler can slaughter the animal now, if there is a reason. An animal that already has a fatal cut is refused
    // even when the setting is off: it was turned off in the meantime, and the vanilla slaughter would be dangerous.
    // Generic so that a struct situation is not boxed.
    public static SlaughterRefusal Refusal<TSituation>(TSituation situation, bool isEnabled)
        where TSituation : ISlaughterSituation
    {
        if (situation.HasFatalCut)
        {
            return SlaughterRefusal.AlreadyCut;
        }

        // Whatever the animal: its handler would be caught in the explosion of the other one.
        return isEnabled && situation.IsNearFatalCut
            ? SlaughterRefusal.NearFatalCut
            : SlaughterRefusal.None;
    }

    // Whether to warn a creature about an animal with a fatal cut. knownDangerDistance is the distance of what it already
    // runs away from, or infinity: the closest danger comes first, and it is not warned again about the same one.
    // The warning would interrupt a handler who is already getting away from the animal before following queued orders.
    public static bool ShouldWarn(float distance, float knownDangerDistance, bool isGettingAway) =>
        !isGettingAway && distance <= SafeDistance && distance < knownDangerDistance;

    // Whether a handler who gave a fatal cut stays away from the animal before doing anything else. Without queued orders,
    // the game's own reaction is enough.
    public static bool ShouldStayAway(bool hasQueuedOrders, bool isAboutToExplode) => hasQueuedOrders && isAboutToExplode;
}
