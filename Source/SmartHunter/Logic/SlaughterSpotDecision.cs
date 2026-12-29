#nullable enable

namespace SmartHunter.Logic;

// What the decision needs to know about a slaughter spot, for one handler and one animal. Each member is only read when the
// decision needs it, the cheapest first.
public interface ISlaughterSpotSituation
{
    // By another handler, or for an animal that is about to explode on it.
    bool IsReserved { get; }

    bool HoldsCorpse { get; }

    bool IsNearFire { get; }
}

public static class SlaughterSpotDecision
{
    // In cells. Copied from the game: the largest explosion of an animal.
    public const float BlastRadius = 4.9f;

    // Why the spot is not available, if there is a reason. isExploding is about the animal to kill. Generic so that a struct
    // situation is not boxed.
    public static SlaughterRefusal Refusal<TSituation>(TSituation situation, bool isExploding)
        where TSituation : ISlaughterSpotSituation
    {
        if (situation.IsReserved)
        {
            return SlaughterRefusal.SpotReserved;
        }

        // The explosion would destroy it.
        if (isExploding && situation.HoldsCorpse)
        {
            return SlaughterRefusal.SpotHoldsCorpse;
        }

        return situation.IsNearFire ? SlaughterRefusal.SpotNearFire : SlaughterRefusal.None;
    }
}

// Finds the closest available spot among those that the handler can reach. A struct, so that a search allocates nothing.
public struct SlaughterSpotSearch<TSpot>
    where TSpot : class
{
    private float closestDistance;
    private SlaughterRefusal closestRefusal;
    private bool hasSpot;

    // Null when no spot is available.
    public TSpot? Spot { get; private set; }

    // Why the closest spot is not available, when the animal waits for one. None when a spot is available, when the setting
    // is off, or when there is no spot to wait for.
    public readonly SlaughterRefusal ReasonToWait(bool waitsForSpot) =>
        waitsForSpot && hasSpot && Spot == null ? closestRefusal : SlaughterRefusal.None;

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
