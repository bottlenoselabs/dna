// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class AudioCommandsTests
{
    private AudioCommands _commands;

    [Fact]
    public void WhenNothingWasAdded_ThenNothingIsTaken()
    {
        Assert.False(_commands.TryTake(out _));
    }

    [Fact]
    public void GivenAsManyAsFit_WhenOneMoreIsAdded_ThenItIsRefusedUntilOneIsTaken()
    {
        for (var i = 0; i < AudioCommands.Capacity; i++)
        {
            Assert.True(TryAdd(i));
        }

        Assert.False(TryAdd(-1));
        Assert.True(_commands.TryTake(out var first));
        Assert.Equal(0, first.Volume.X);
        Assert.True(TryAdd(AudioCommands.Capacity));
    }

    [Fact]
    public void WhenAnotherThreadTakesThem_ThenTheyComeInOrder()
    {
        const int Count = 100_000;
        var isInOrder = true;
        var taker = new System.Threading.Thread(() =>
        {
            var next = 0;
            while (next < Count)
            {
                if (_commands.TryTake(out var command))
                {
                    isInOrder &= command.Volume.X == next;
                    next++;
                }
            }
        });
        taker.Start();

        var added = 0;
        while (added < Count)
        {
            added += TryAdd(added) ? 1 : 0;
        }

        taker.Join();
        Assert.True(isInOrder);
    }

    private bool TryAdd(int number)
    {
        return _commands.TryAdd(new AudioCommand { Volume = new Vector2(number) });
    }
}
