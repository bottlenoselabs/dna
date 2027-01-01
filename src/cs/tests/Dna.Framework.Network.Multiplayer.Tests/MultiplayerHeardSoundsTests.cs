// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MultiplayerHeardSoundsTests : IDisposable
{
    private readonly Sound _shot = new(new Handle<SoundState>(1, default));
    private readonly Sound _jump = new(new Handle<SoundState>(2, default));
    private MultiplayerHeardSounds _sounds = MultiplayerHeardSounds.Create();

    public void Dispose()
    {
        _sounds.Destroy();
    }

    [Theory]
    [InlineData(20, false)]
    [InlineData(20 - MultiplayerHeardSounds.MostStepsApart, false)]
    [InlineData(20 + MultiplayerHeardSounds.MostStepsApart, false)]
    [InlineData(20 - MultiplayerHeardSounds.MostStepsApart - 1, true)]
    [InlineData(20 + MultiplayerHeardSounds.MostStepsApart + 1, true)]
    public void GivenAGuessedShot_WhenItIsPlayedAgain_ThenItIsHeardOnlyIfItMovedFar(int step, bool isHeard)
    {
        _ = PlayShots(20);

        _sounds.GoBack(10);

        Assert.Equal(isHeard, PlayShots(step));
    }

    [Fact]
    public void GivenAGuessedShot_WhenAnotherSoundIsPlayedInItsStep_ThenThatIsHeard()
    {
        _ = PlayShots(20);

        _sounds.GoBack(10);

        Assert.True(Play(_jump, true, 20));
    }

    [Theory]
    [InlineData(18, 20)]
    [InlineData(20, 22)]
    [InlineData(18, 21)]
    [InlineData(21, 25)]
    public void GivenAGuessedShot_WhenSomeoneElseShotToo_ThenOnlyTheirsIsHeard(int first, int second)
    {
        _ = PlayShots(20);
        _sounds.GoBack(10);
        Assert.True(PlayShots(first, second));

        _sounds.GoBack(10);

        Assert.False(PlayShots(first, second));
    }

    [Fact]
    public void GivenShotsThatFollowEachOther_WhenSomeoneElseShootsBetweenThem_ThenOnlyTheirsIsHeard()
    {
        _ = PlayShots(20);
        _ = PlayShots(26);
        _ = PlayShots(32);

        _sounds.GoBack(21);
        var isTheirsHeard = PlayShots(22, 26, 32);
        _sounds.GoBack(22);
        var isOneHeardAgain = PlayShots(26, 32);

        Assert.True(isTheirsHeard);
        Assert.False(isOneHeardAgain);
    }

    [Fact]
    public void GivenShotsThatFollowEachOther_WhenAllOfThemMove_ThenNoneIsHeardAgain()
    {
        _ = PlayShots(20);
        _ = PlayShots(26);
        _ = PlayShots(32);

        _sounds.GoBack(10);

        Assert.False(PlayShots(22, 28, 34));
    }

    [Fact]
    public void GivenAShotOfTheHostsStep_WhenTheClientGoesBackAfterIt_ThenANewOneIsHeard()
    {
        _ = PlayShots(20);

        _sounds.GoBack(20);

        Assert.True(PlayShots(22));
    }

    [Fact]
    public void GivenAShotThatCannotBeHeard_WhenItIsPlayedAgainAndCan_ThenItIsHeard()
    {
        var isHeardFirst = Play(_shot, false, 20);

        _sounds.GoBack(10);

        Assert.False(isHeardFirst);
        Assert.True(PlayShots(20));
    }

    [Fact]
    public void GivenAGuessedShot_WhenItsStepIsTooLateToBeHeard_ThenItDoesNotSilenceTheNext()
    {
        _ = PlayShots(20);

        _sounds.GoBack(10);
        _ = Play(_shot, false, 20);
        _sounds.GoBack(20);

        Assert.True(PlayShots(23));
    }

    [Fact]
    public void GivenAGuessedShot_WhenAllIsForgotten_ThenOneInItsStepIsHeard()
    {
        _ = PlayShots(20);

        _sounds.Clear();

        Assert.True(PlayShots(20));
    }

    [Fact]
    public void GivenManyShots_WhenTheClientGoesOn_ThenThereIsRoomForNewOnes()
    {
        for (var i = 0; i < MultiplayerHeardSounds.Capacity; i++)
        {
            Assert.True(PlayShots(i));
        }

        Assert.False(PlayShots(MultiplayerHeardSounds.Capacity));
        _sounds.GoBack(MultiplayerHeardSounds.Capacity);

        Assert.True(PlayShots(MultiplayerHeardSounds.Capacity + 1));
    }

    private bool PlayShots(params int[] steps)
    {
        return Play(_shot, true, steps);
    }

    private bool Play(
        Sound sound,
        bool canBeHeard,
        params int[] steps)
    {
        var play = new SoundPlay
        {
            Sound = sound,
            Volume = Vector2.One
        };
        foreach (var step in steps)
        {
            _sounds.Add(play, step, canBeHeard);
        }

        var queue = default(SoundQueue);
        _sounds.TakeNew(ref queue);
        return queue.TryTake(out _);
    }
}
