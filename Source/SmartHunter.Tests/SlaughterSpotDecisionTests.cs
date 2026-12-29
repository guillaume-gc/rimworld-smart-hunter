using SmartHunter.Logic;
using Xunit;

namespace SmartHunter.Tests;

public class SlaughterSpotDecisionTests
{
    // An available spot.
    private sealed class FakeSituation : ISlaughterSpotSituation
    {
        public bool IsReserved { get; init; }
        public bool IsNearFire { get; init; }
    }

    [Fact]
    public void Spot_IsAvailable_WhenNothingPreventsIt()
    {
        Assert.Equal(SlaughterRefusal.None, SlaughterSpotDecision.Refusal(new FakeSituation()));
    }

    [Fact]
    public void Spot_IsNotAvailable_WhenReservedOrDangerous()
    {
        Assert.Equal(SlaughterRefusal.SpotReserved,
            SlaughterSpotDecision.Refusal(new FakeSituation { IsReserved = true }));
        Assert.Equal(SlaughterRefusal.SpotNearFire,
            SlaughterSpotDecision.Refusal(new FakeSituation { IsNearFire = true }));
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
    [InlineData(true, SlaughterRefusal.SpotNearFire)] // The reason of the closest one.
    [InlineData(false, SlaughterRefusal.None)] // The animal is killed where it stands.
    public void WhenEverySpotIsUnavailable_AnimalOnlyWaits_IfTheSettingIsOn(bool waitsForSpot, SlaughterRefusal expected)
    {
        var search = new SlaughterSpotSearch<string>();
        search.Add("far", 9f, SlaughterRefusal.SpotReserved);
        search.Add("close", 1f, SlaughterRefusal.SpotNearFire);
        search.Add("farther", 20f, SlaughterRefusal.SpotReserved);
        Assert.Null(search.Spot);
        Assert.Equal(expected, search.ReasonToWait(waitsForSpot));
    }
}
