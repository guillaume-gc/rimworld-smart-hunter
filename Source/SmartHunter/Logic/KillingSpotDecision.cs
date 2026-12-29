#nullable enable

namespace SmartHunter.Logic;

// What the decision needs to know about a killing spot, for one handler and one animal. Each member is only read when the
// decision needs it, the cheapest first.
public interface IKillingSpotSituation
{
    // By another handler.
    bool IsReserved { get; }

    bool HoldsCorpse { get; }

    bool IsNearFire { get; }

    // Another animal than the one to kill. See KillingSpotDecision.IsTooClose.
    bool IsNearExplodingAnimal { get; }
}

public static class KillingSpotDecision
{
    // In cells. Copied from the game: the largest explosion of an animal.
    public const float BlastRadius = 4.9f;

    // Toxic gas starts no fire, and does not make other animals explode: a spot would not help.
    public static bool UsesKillingSpot(bool usesFatalCut, bool releasesGas) => usesFatalCut && !releasesGas;

    // Why the spot is not available, if there is a reason. Generic so that a struct situation is not boxed.
    public static SlaughterRefusal Refusal<TSituation>(TSituation situation)
        where TSituation : IKillingSpotSituation
    {
        if (situation.IsReserved)
        {
            return SlaughterRefusal.SpotReserved;
        }

        // The explosion would destroy it.
        if (situation.HoldsCorpse)
        {
            return SlaughterRefusal.SpotHoldsCorpse;
        }

        if (situation.IsNearFire)
        {
            return SlaughterRefusal.SpotNearFire;
        }

        return situation.IsNearExplodingAnimal ? SlaughterRefusal.SpotNearExplodingAnimal : SlaughterRefusal.None;
    }

    // Whether another animal keeps a spot from being used: it would explode too, or it is about to explode and would make
    // the handler run away.
    public static bool IsTooClose(float distance, bool isExploding, bool hasFatalCut) =>
        (isExploding && distance <= BlastRadius) || (hasFatalCut && distance <= SlaughterDecision.SafeDistance);
}

// Finds the closest available spot among those that the handler can reach. A struct, so that a search allocates nothing.
public struct KillingSpotSearch<TSpot>
    where TSpot : class
{
    private float closestDistance;
    private SlaughterRefusal closestRefusal;
    private bool hasSpot;

    // Null when no spot is available.
    public TSpot? Spot { get; private set; }

    // Why the closest spot is not available. None when a spot is available, or when there is no spot at all: the animal is
    // then killed where it stands.
    public readonly SlaughterRefusal Refusal => Spot == null && hasSpot ? closestRefusal : SlaughterRefusal.None;

    public void Add(TSpot spot, float distance, SlaughterRefusal refusal)
    {
        bool isAvailable = refusal == SlaughterRefusal.None;
        bool isBetter = !hasSpot
            || (isAvailable && Spot == null)
            || (isAvailable == (Spot != null) && distance < closestDistance);
        if (!isBetter)
        {
            return;
        }

        hasSpot = true;
        closestDistance = distance;
        closestRefusal = refusal;
        Spot = isAvailable ? spot : null;
    }
}
