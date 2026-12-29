using System;
using SmartHunter.Logic;
using Xunit;

namespace SmartHunter.Tests;

public class SlaughterDecisionTests
{
    // An animal that can be slaughtered now.
    private sealed class FakeSituation : ISlaughterSituation
    {
        public bool HasFatalCut { get; init; }
        public bool NearFatalCut { get; init; }
        public bool FailsWhenSearchingNearby { get; init; }

        public bool IsNearFatalCut =>
            FailsWhenSearchingNearby ? throw new InvalidOperationException() : NearFatalCut;
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)] // An ordinary animal.
    [InlineData(false, true, false)] // The setting is off.
    [InlineData(false, false, false)]
    public void FatalCut_IsOnlyForExplodingAnimals_WhenEnabled(bool isEnabled, bool isExploding, bool expected)
    {
        Assert.Equal(expected, SlaughterDecision.UsesFatalCut(isEnabled, isExploding));
    }

    [Fact]
    public void AnimalWithoutFatalCutNearby_IsSlaughtered()
    {
        Assert.Equal(SlaughterRefusal.None, SlaughterDecision.Refusal(new FakeSituation(), isEnabled: true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnimalWithFatalCut_IsNeverCutAgain(bool isEnabled)
    {
        var situation = new FakeSituation { HasFatalCut = true, FailsWhenSearchingNearby = true };
        Assert.Equal(SlaughterRefusal.AlreadyCut, SlaughterDecision.Refusal(situation, isEnabled));
    }

    [Fact]
    public void AnimalNearFatalCut_Waits()
    {
        var situation = new FakeSituation { NearFatalCut = true };
        Assert.Equal(SlaughterRefusal.NearFatalCut, SlaughterDecision.Refusal(situation, isEnabled: true));
    }

    // The vanilla behaviour, without the cost of searching nearby.
    [Fact]
    public void SettingOff_DoesNotSearchNearby()
    {
        var situation = new FakeSituation { FailsWhenSearchingNearby = true };
        Assert.Equal(SlaughterRefusal.None, SlaughterDecision.Refusal(situation, isEnabled: false));
    }

    [Theory]
    [InlineData(0f, float.PositiveInfinity, true)]
    [InlineData(SlaughterDecision.SafeDistance, float.PositiveInfinity, true)]
    [InlineData(SlaughterDecision.SafeDistance + 0.1f, float.PositiveInfinity, false)]
    [InlineData(3f, 3f, false)] // Already running away from this animal.
    [InlineData(3f, 5f, true)] // Closer than the known danger.
    [InlineData(5f, 3f, false)] // The known danger is closer.
    public void Warning_IsForTheClosestDangerWithinSafeDistance(float distance, float knownDangerDistance, bool expected)
    {
        Assert.Equal(expected, SlaughterDecision.ShouldWarn(distance, knownDangerDistance, isGettingAway: false));
    }

    // A warning would make the handler drop the job, and follow the queued orders before the explosion.
    [Fact]
    public void HandlerAlreadyGettingAway_IsNotWarned()
    {
        Assert.False(SlaughterDecision.ShouldWarn(3f, float.PositiveInfinity, isGettingAway: true));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)] // The animal is dead or gone: the queued orders follow.
    [InlineData(false, true, false)] // The game's own reaction is enough.
    [InlineData(false, false, false)]
    public void Handler_StaysAwayBeforeQueuedOrders_UntilTheExplosion(
        bool hasQueuedOrders, bool isAboutToExplode, bool expected)
    {
        Assert.Equal(expected, SlaughterDecision.ShouldStayAway(hasQueuedOrders, isAboutToExplode));
    }
}
