using SmartHunter.Logic;
using Xunit;

namespace SmartHunter.Tests;

public class SlaughterSpotDecisionTests
{
    // An available spot.
    private sealed class FakeSituation : ISlaughterSpotSituation
    {
        public bool IsReserved { get; init; }
        public bool HoldsCorpse { get; init; }
        public bool IsNearFire { get; init; }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Spot_IsAvailable_WhenNothingPreventsIt(bool isExploding)
    {
        Assert.Equal(SlaughterRefusal.None, SlaughterSpotDecision.Refusal(new FakeSituation(), isExploding));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Spot_IsNotAvailable_WhenReservedOrDangerous(bool isExploding)
    {
        Assert.Equal(SlaughterRefusal.SpotReserved,
            SlaughterSpotDecision.Refusal(new FakeSituation { IsReserved = true }, isExploding));
        Assert.Equal(SlaughterRefusal.SpotNearFire,
            SlaughterSpotDecision.Refusal(new FakeSituation { IsNearFire = true }, isExploding));
    }

    // Only an explosion would destroy it.
    [Theory]
    [InlineData(true, SlaughterRefusal.SpotHoldsCorpse)]
    [InlineData(false, SlaughterRefusal.None)]
    public void Corpse_OnlyDelaysExplodingAnimals(bool isExploding, SlaughterRefusal expected)
    {
        Assert.Equal(expected, SlaughterSpotDecision.Refusal(new FakeSituation { HoldsCorpse = true }, isExploding));
    }

    [Fact]
    public void WithoutSpot_AnimalIsKilledWhereItStands()
    {
        var search = new SlaughterSpotSearch<string>();
        Assert.Null(search.Spot);
        Assert.Equal(SlaughterRefusal.None, search.ReasonToWait(waitsForSpot: true));
    }

    [Theory]
    [InlineData(5f, 9f, "first")]
    [InlineData(9f, 5f, "second")]
    public void Search_FindsTheClosestAvailableSpot(float firstDistance, float secondDistance, string expected)
    {
        var search = new SlaughterSpotSearch<string>();
        search.Add("first", firstDistance, SlaughterRefusal.None);
        search.Add("second", secondDistance, SlaughterRefusal.None);
        Assert.Equal(expected, search.Spot);
        Assert.Equal(SlaughterRefusal.None, search.ReasonToWait(waitsForSpot: true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Search_PrefersAnAvailableSpot_ToACloserOne(bool isAvailableFirst)
    {
        var search = new SlaughterSpotSearch<string>();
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
        Assert.Equal(SlaughterRefusal.None, search.ReasonToWait(waitsForSpot: true));
    }

    [Theory]
    [InlineData(true, SlaughterRefusal.SpotHoldsCorpse)] // The reason of the closest one.
    [InlineData(false, SlaughterRefusal.None)] // The animal is killed where it stands.
    public void WhenEverySpotIsUnavailable_AnimalOnlyWaits_IfTheSettingIsOn(bool waitsForSpot, SlaughterRefusal expected)
    {
        var search = new SlaughterSpotSearch<string>();
        search.Add("far", 9f, SlaughterRefusal.SpotNearFire);
        search.Add("close", 1f, SlaughterRefusal.SpotHoldsCorpse);
        search.Add("farther", 20f, SlaughterRefusal.SpotReserved);
        Assert.Null(search.Spot);
        Assert.Equal(expected, search.ReasonToWait(waitsForSpot));
    }
}
