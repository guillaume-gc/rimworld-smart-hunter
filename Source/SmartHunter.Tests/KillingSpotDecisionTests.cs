using System;
using SmartHunter.Logic;
using Xunit;

namespace SmartHunter.Tests;

public class KillingSpotDecisionTests
{
    // An available spot.
    private sealed class FakeSituation : IKillingSpotSituation
    {
        public bool IsReserved { get; init; }
        public bool HoldsCorpse { get; init; }
        public bool IsNearFire { get; init; }
        public bool NearExplodingAnimal { get; init; }
        public bool FailsWhenSearchingAnimals { get; init; }

        public bool IsNearExplodingAnimal =>
            FailsWhenSearchingAnimals ? throw new InvalidOperationException() : NearExplodingAnimal;
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)] // A toxalope.
    [InlineData(false, false, false)] // An ordinary animal, or the setting is off.
    [InlineData(false, true, false)]
    public void Spot_IsOnlyForAnimalsThatBurnWhatIsAroundThem(bool usesFatalCut, bool releasesGas, bool expected)
    {
        Assert.Equal(expected, KillingSpotDecision.UsesKillingSpot(usesFatalCut, releasesGas));
    }

    [Fact]
    public void Spot_IsAvailable_WhenNothingPreventsIt()
    {
        Assert.Equal(SlaughterRefusal.None, KillingSpotDecision.Refusal(new FakeSituation()));
    }

    [Fact]
    public void Spot_IsNotAvailable_ForEachReason()
    {
        Assert.Equal(SlaughterRefusal.SpotReserved, KillingSpotDecision.Refusal(new FakeSituation { IsReserved = true }));
        Assert.Equal(SlaughterRefusal.SpotHoldsCorpse, KillingSpotDecision.Refusal(new FakeSituation { HoldsCorpse = true }));
        Assert.Equal(SlaughterRefusal.SpotNearFire, KillingSpotDecision.Refusal(new FakeSituation { IsNearFire = true }));
        Assert.Equal(SlaughterRefusal.SpotNearExplodingAnimal,
            KillingSpotDecision.Refusal(new FakeSituation { NearExplodingAnimal = true }));
    }

    [Fact]
    public void Animals_AreOnlySearched_WhenNothingElsePreventsIt()
    {
        var situation = new FakeSituation { IsNearFire = true, FailsWhenSearchingAnimals = true };
        Assert.Equal(SlaughterRefusal.SpotNearFire, KillingSpotDecision.Refusal(situation));
    }

    [Theory]
    [InlineData(KillingSpotDecision.BlastRadius, true, false, true)]
    [InlineData(KillingSpotDecision.BlastRadius + 0.1f, true, false, false)]
    [InlineData(SlaughterDecision.SafeDistance, true, true, true)] // Its explosion would make the handler run away.
    [InlineData(SlaughterDecision.SafeDistance + 0.1f, true, true, false)]
    [InlineData(0f, false, false, false)] // An ordinary animal.
    public void OtherAnimal_IsTooClose(float distance, bool isExploding, bool hasFatalCut, bool expected)
    {
        Assert.Equal(expected, KillingSpotDecision.IsTooClose(distance, isExploding, hasFatalCut));
    }

    [Fact]
    public void WithoutSpot_AnimalIsKilledWhereItStands()
    {
        var search = new KillingSpotSearch<string>();
        Assert.Null(search.Spot);
        Assert.Equal(SlaughterRefusal.None, search.Refusal);
    }

    [Theory]
    [InlineData(5f, 9f, "first")]
    [InlineData(9f, 5f, "second")]
    public void Search_FindsTheClosestAvailableSpot(float firstDistance, float secondDistance, string expected)
    {
        var search = new KillingSpotSearch<string>();
        search.Add("first", firstDistance, SlaughterRefusal.None);
        search.Add("second", secondDistance, SlaughterRefusal.None);
        Assert.Equal(expected, search.Spot);
        Assert.Equal(SlaughterRefusal.None, search.Refusal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Search_PrefersAnAvailableSpot_ToACloserOne(bool isAvailableFirst)
    {
        var search = new KillingSpotSearch<string>();
        if (isAvailableFirst)
        {
            search.Add("available", 9f, SlaughterRefusal.None);
        }

        search.Add("closer", 1f, SlaughterRefusal.SpotNearFire);
        if (!isAvailableFirst)
        {
            search.Add("available", 9f, SlaughterRefusal.None);
        }

        Assert.Equal("available", search.Spot);
        Assert.Equal(SlaughterRefusal.None, search.Refusal);
    }

    [Fact]
    public void WhenEverySpotIsUnavailable_AnimalWaits_WithTheReasonOfTheClosest()
    {
        var search = new KillingSpotSearch<string>();
        search.Add("far", 9f, SlaughterRefusal.SpotNearFire);
        search.Add("close", 1f, SlaughterRefusal.SpotHoldsCorpse);
        search.Add("farther", 20f, SlaughterRefusal.SpotReserved);
        Assert.Null(search.Spot);
        Assert.Equal(SlaughterRefusal.SpotHoldsCorpse, search.Refusal);
    }
}
