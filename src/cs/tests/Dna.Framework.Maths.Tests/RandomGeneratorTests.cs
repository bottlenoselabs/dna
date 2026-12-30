// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class RandomGeneratorTests : IDisposable
{
    private const int SampleCount = 10_000;

    public RandomGeneratorTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void WhenBitsAreTaken_ThenTheyAreThoseOfSplitMix64()
    {
        var random = RandomGenerator.Create(1234567);

        Assert.Equal(6457827717110365317UL, random.GetBits());
        Assert.Equal(3203168211198807973UL, random.GetBits());
        Assert.Equal(9817491932198370423UL, random.GetBits());
    }

    [Fact]
    public void WhenAGeneratorIsTheDefault_ThenItIsTheOneOfSeedZero()
    {
        var random = default(RandomGenerator);
        var ofSeedZero = RandomGenerator.Create(0);

        Assert.Equal(ofSeedZero.GetBits(), random.GetBits());
        Assert.Equal(ofSeedZero.GetBits(), random.GetBits());
    }

    [Fact]
    public void GivenASeedAndAPlace_WhenNumbersAreTaken_ThenTheyAreAlwaysTheSameOnes()
    {
        var forBits = RandomGenerator.Create(5, 7);
        var forFraction = RandomGenerator.Create(5, 7);
        var forBetween = RandomGenerator.Create(5, 7);
        var forCounts = RandomGenerator.Create(5, 7);

        Assert.Equal(11366068353801517725UL, forBits.GetBits());
        Assert.Equal(16935452537543562126UL, forBits.GetBits());
        Assert.Equal(10337378f / (1 << 24), forFraction.GetFraction());
        Assert.Equal(-1 + (2 * (10337378f / (1 << 24))), forBetween.GetBetween(-1, 1));
        Assert.Equal(617, forCounts.GetCount(1, 1000));
        Assert.Equal(919, forCounts.GetCount(1, 1000));
        Assert.Equal(439, forCounts.GetCount(1, 1000));
    }

    [Fact]
    public void GivenSeedsAndPlacesNextToEachOther_WhenOneNumberIsTakenOfEach_ThenAllAreDifferent()
    {
        var seen = new HashSet<ulong>();

        for (var seed = 0UL; seed < 100; seed++)
        {
            for (var place = 0UL; place < 100; place++)
            {
                _ = seen.Add(RandomGenerator.Create(seed, place).GetBits());
            }
        }

        Assert.Equal(10_000, seen.Count);
    }

    [Fact]
    public void GivenPlacesNextToEachOther_WhenAFractionIsTakenOfEach_ThenTheyAreSpreadEvenly()
    {
        var counts = new int[10];

        for (var place = 0; place < SampleCount; place++)
        {
            counts[(int)(RandomGenerator.Create(3, (ulong)place).GetFraction() * counts.Length)]++;
        }

        AssertEven(counts);
    }

    [Fact]
    public void GivenSeedsNextToEachOther_WhenAFractionIsTakenOfEach_ThenTheyAreSpreadEvenly()
    {
        var counts = new int[10];

        for (var seed = 0; seed < SampleCount; seed++)
        {
            counts[(int)(RandomGenerator.Create((ulong)seed).GetFraction() * counts.Length)]++;
        }

        AssertEven(counts);
    }

    [Fact]
    public void WhenFractionsAreTaken_ThenTheyAreSpreadEvenlyFromZeroToBelowOne()
    {
        var random = RandomGenerator.Create(1);
        var counts = new int[10];

        for (var i = 0; i < SampleCount; i++)
        {
            var fraction = random.GetFraction();
            Assert.True(fraction is >= 0 and < 1);
            counts[(int)(fraction * counts.Length)]++;
        }

        AssertEven(counts);
    }

    [Theory]
    [InlineData(-2, 5)]
    [InlineData(5, -2)]
    public void WhenNumbersBetweenTwoAreTaken_ThenTheyReachNearBothAndNotBeyond(float first, float second)
    {
        var random = RandomGenerator.Create(1);
        var least = float.MaxValue;
        var most = float.MinValue;

        for (var i = 0; i < SampleCount; i++)
        {
            var number = random.GetBetween(first, second);
            least = Math.Min(least, number);
            most = Math.Max(most, number);
        }

        Assert.True(least is >= -2 and < -1.9f);
        Assert.True(most is > 4.9f and <= 5);
    }

    [Theory]
    [InlineData(0.8f, 0.8f)]
    [InlineData(-0.1f, -0.1f)]
    [InlineData(1, 1.0000001f)]
    [InlineData(-0.3f, 0.7f)]
    [InlineData(5, -2)]
    [InlineData(1.0000001f, 1)]
    public void GivenAnyTwoEnds_WhenNumbersBetweenThemAreTaken_ThenNoneIsBeyond(float first, float second)
    {
        var random = RandomGenerator.Create(1);
        var least = Math.Min(first, second);
        var most = Math.Max(first, second);

        for (var i = 0; i < SampleCount; i++)
        {
            var number = random.GetBetween(first, second);
            Assert.True(number >= least && number <= most);
        }
    }

    [Fact]
    public void WhenACountIsTakenWithItsEndsTurnedAround_ThenACheckFails()
    {
        var random = RandomGenerator.Create(1);

        Assert.Equal(3, random.GetCount(3, 2));

        Assert.Contains("isn't below its least", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenCountsAreTaken_ThenBothEndsAndAllBetweenComeUpEvenly()
    {
        var random = RandomGenerator.Create(1);
        var counts = new int[5];

        for (var i = 0; i < SampleCount; i++)
        {
            counts[random.GetCount(-2, 2) + 2]++;
        }

        AssertEven(counts);
    }

    [Theory]
    [InlineData(4, 4)]
    [InlineData(int.MinValue, int.MinValue)]
    [InlineData(int.MaxValue, int.MaxValue)]
    public void GivenOneNumberToPick_WhenACountIsTaken_ThenItIsThatOne(int least, int most)
    {
        var random = RandomGenerator.Create(1);

        Assert.Equal(least, random.GetCount(least, most));
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenEveryIntToPick_WhenCountsAreTaken_ThenTheyReachNearBothEnds()
    {
        var random = RandomGenerator.Create(1);
        var least = 0;
        var most = 0;

        for (var i = 0; i < SampleCount; i++)
        {
            var count = random.GetCount(int.MinValue, int.MaxValue);
            least = Math.Min(least, count);
            most = Math.Max(most, count);
        }

        Assert.True(least < -2_100_000_000);
        Assert.True(most > 2_100_000_000);
    }

    private static void AssertEven(int[] counts)
    {
        var expected = SampleCount / counts.Length;
        foreach (var count in counts)
        {
            Assert.InRange(count, expected * 85 / 100, expected * 115 / 100);
        }
    }
}
