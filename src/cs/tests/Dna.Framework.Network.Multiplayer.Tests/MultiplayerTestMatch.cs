// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class MultiplayerTestMatch : IDisposable
{
    public const int StepsPerSecond = 60;
    public const int PlayerCount = 4;

    private static readonly TimeSpan FrameTime = TimeSpan.FromSeconds(1.0 / StepsPerSecond);

    private readonly NetworkAddress _hostAddress = GetAddress(1);

    public MultiplayerTestMatch()
    {
        Host = new MultiplayerTestGame(_hostAddress, CreateRules("1.0"u8));
    }

    public TimeSpan Now { get; private set; }

    public MultiplayerTestGame Host { get; }

    public List<MultiplayerTestGame> Clients { get; } = [];

    public MultiplayerTestNetwork Network { get; } = new();

    public static NetworkAddress GetAddress(int computer)
    {
        Assert.True(NetworkAddress.TryParse(System.Text.Encoding.UTF8.GetBytes($"10.0.0.{computer}:4000"), 0, out var address));
        return address;
    }

    public MultiplayerTestGame Join(int computer)
    {
        return Join(computer, "1.0"u8);
    }

    public MultiplayerTestGame Join(int computer, ReadOnlySpan<byte> version)
    {
        var client = new MultiplayerTestGame(GetAddress(computer), CreateRules(version), _hostAddress, Now);
        Clients.Add(client);
        return client;
    }

    public void Run(double seconds)
    {
        for (var end = Now + TimeSpan.FromSeconds(seconds); Now < end;)
        {
            RunFrame();
        }
    }

    public void RunFrame()
    {
        Now += FrameTime;
        RunFrame(Host);
        foreach (var client in Clients)
        {
            RunFrame(client);
        }
    }

    public void AssertHostHadStates(Dictionary<long, ulong> states)
    {
        foreach (var state in states)
        {
            Assert.Equal(Host.States[state.Key], state.Value);
        }
    }

    public void Dispose()
    {
        Host.Dispose();
        foreach (var client in Clients)
        {
            client.Dispose();
        }
    }

    private static MultiplayerRules CreateRules(ReadOnlySpan<byte> version)
    {
        var options = new MultiplayerOptions
        {
            Version = version,
            PlayerCount = PlayerCount,
            InputBytes = MultiplayerTestGame.InputBytes,
            StepsPerSecond = StepsPerSecond
        };
        Assert.False(MultiplayerRules.Create(options, out var rules).IsError);
        return rules;
    }

    private void RunFrame(MultiplayerTestGame game)
    {
        game.Receive(Network.TakeArrived(game.Address, Now), Now);
        game.Play(FrameTime);
        game.Send(Network, Now);
    }
}
