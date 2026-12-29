namespace SmartHunter.Logic;

// Why no handler can slaughter an animal now.
public enum SlaughterRefusal
{
    None,
    AlreadyCut,

    // The slaughter spot is not available.
    SpotReserved,
    SpotHoldsCorpse,
    SpotNearFire,
}

public static class SlaughterDecision
{
    // In cells. Copied from the game: how far colonists run from something about to explode. It is more than the blast
    // radius: see SlaughterSpotDecision.
    public const float SafeDistance = 9f;

    public static bool UsesFatalCut(bool isEnabled, bool isExploding) => isEnabled && isExploding;

    // Whether to warn a creature about an animal with a fatal cut. knownDangerDistance is the distance of what it already
    // runs away from, or infinity: the closest danger comes first, and it is not warned again about the same one.
    // The warning would interrupt a handler who is already getting away from the animal before following queued orders.
    public static bool ShouldWarn(float distance, float knownDangerDistance, bool isGettingAway) =>
        !isGettingAway && distance <= SafeDistance && distance < knownDangerDistance;

    // Whether a handler who gave a fatal cut stays away from the animal before doing anything else. Without queued orders,
    // the game's own reaction is enough.
    public static bool ShouldStayAway(bool hasQueuedOrders, bool isAboutToExplode) => hasQueuedOrders && isAboutToExplode;
}
