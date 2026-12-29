// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct MultiplayerHost
{
    public const int MostAnswersAtOnce = 16;
    public const int StateHashCount = 16;
    public const int PiecesAhead = 64;

    private const int MostPiecesAtOnce = 8;
    private const int MostStepPacketsAtOnce = 4;
    private const int SecondsBehindAllowed = 2;

    private static readonly TimeSpan LettingGoTime = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan WorldTime = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan PieceTime = TimeSpan.FromMilliseconds(10);
    private static readonly TimeSpan PieceResendTime = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan BehindTime = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RefusalLogTime = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan LoadingTime = TimeSpan.FromSeconds(30);

    private MultiplayerRules _rules;
    private MultiplayerKey _key;
    private MultiplayerStateHashes _stateHashes;
    private MultiplayerSteps _steps;
    private ArrayBounded<MultiplayerHostedClient> _clients;
    private ArrayBounded<byte> _world;
    private TimeSpan _worldTime;
    private uint _worldId;
    private uint _changedWorldId;
    private long _worldStep;
    private ulong _lastStateHash;
    private bool _isWorldChanged;
    private TimeSpan _nextRefusalLogged;

    public MultiplayerOutbox Outbox;

    public TimeSpan Now { get; set; }

    public long StepCount { get; private set; }

    public int ClientCount { get; private set; }

    private readonly bool HasWorld => _worldId != 0 && !_world.IsEmpty;

    public static MultiplayerHost Create(in MultiplayerRules rules, in MultiplayerKey key)
    {
        var clients = ArrayBounded.Create<MultiplayerHostedClient>(Memory.Allocator, rules.PlayerCount - 1);
        for (var i = 0; i < clients.Capacity; i++)
        {
            _ = clients.Add(default);
        }

        return new MultiplayerHost
        {
            _rules = rules,
            _key = key,
            _steps = MultiplayerSteps.Create(rules.StepCapacity),
            _clients = clients,
            _world = ArrayBounded.Create<byte>(Memory.Allocator, MultiplayerRules.MostWorldBytes),
            Outbox = MultiplayerOutbox.Create()
        };
    }

    public void PlayStep(ReadOnlySpan<byte> input, out MultiplayerStep step)
    {
        step = default;
        var hostInput = default(MultiplayerInput);
        input.CopyTo(hostInput[..]);
        step.Add(0, hostInput);
        for (var i = 0; i < _clients.Count; i++)
        {
            ref var client = ref _clients[i];
            if (client.IsPlaying)
            {
                TakeInput(ref client);
                step.Add(i + 1, client.LastInput);
                step.NextInputs[i + 1] = client.Inputs.First;
            }
        }

        StepCount++;
        _steps.Get(StepCount) = step;
    }

    public void SetStateHash(ulong stateHash)
    {
        _lastStateHash = stateHash;
        if (StepCount % _rules.StepsPerSecond == 0)
        {
            _stateHashes[(int)(StepCount / _rules.StepsPerSecond % StateHashCount)] = new MultiplayerStateHash
            {
                Step = StepCount,
                Hash = stateHash
            };
        }
    }

    public void ChangeWorld()
    {
        _isWorldChanged = true;
    }

    public bool IsWorldWanted(ulong stateHash)
    {
        if (ClientCount == 0)
        {
            return false;
        }

        _isWorldChanged |= !HasWorld || stateHash != _lastStateHash;
        var isWanted = _isWorldChanged || (IsWorldAwaited() && StepCount - _worldStep > _steps.Capacity * 3 / 4);
        return isWanted && (!HasWorld || Now - _worldTime >= WorldTime);
    }

    public void SendWorld(ReadOnlySpan<byte> world, ulong stateHash)
    {
        if (world.IsEmpty || world.Length > MultiplayerRules.MostWorldBytes)
        {
            Log.Error("The world has {0} bytes, and clients can only get 1 to {1}."u8, world.Length, MultiplayerRules.MostWorldBytes);
            RemoveAll(MultiplayerEndReason.WorldTooBig);
            return;
        }

        _world.Clear();
        _ = _world.AddRange(world);
        _worldId++;
        _worldStep = StepCount;
        _worldTime = Now;
        _lastStateHash = stateHash;
        var isChanged = _isWorldChanged;
        if (isChanged)
        {
            _changedWorldId = _worldId;
            _isWorldChanged = false;
        }

        for (var i = 0; i < _clients.Count; i++)
        {
            ref var client = ref _clients[i];
            if (client.WorldId < _changedWorldId || !client.IsWorldLoaded)
            {
                client.LastInTime = isChanged ? Now : client.LastInTime;
                client.StartWorld();
            }
        }
    }

    public void RemoveLost()
    {
        for (var i = 0; i < _clients.Count; i++)
        {
            ref var client = ref _clients[i];
            if (!client.IsConnected)
            {
                continue;
            }

            var isBehind = !client.IsWorldLoaded || StepCount - client.PlayedStep > SecondsBehindAllowed * _rules.StepsPerSecond;
            if (!isBehind)
            {
                client.LastInTime = Now;
            }

            var isLost = client.IsWorldLoaded && client.ReceivedStep <= StepCount - _steps.Capacity;
            if (Now - client.LastHeard > MultiplayerRules.SilenceTime)
            {
                Remove(i, MultiplayerEndReason.LostConnection);
            }
            else if (isLost || Now - client.LastInTime > (client.IsWorldLoaded ? BehindTime : LoadingTime))
            {
                Remove(i, MultiplayerEndReason.TooSlow);
            }
        }
    }

    public void RemoveAll(MultiplayerEndReason reason)
    {
        for (var i = 0; i < _clients.Count; i++)
        {
            if (_clients[i].IsConnected)
            {
                Remove(i, reason);
            }
        }
    }

    public void Destroy()
    {
        _steps.Destroy();
        _clients.Destroy();
        _world.Destroy();
        Outbox.Destroy();
        this = default;
    }

    private readonly bool IsWorldAwaited()
    {
        for (var i = 0; i < _clients.Count; i++)
        {
            if (_clients[i].IsConnected && !_clients[i].IsWorldLoaded)
            {
                return true;
            }
        }

        return false;
    }

    private readonly void TakeInput(ref MultiplayerHostedClient client)
    {
        ref var inputs = ref client.Inputs;
        if (!client.IsWorldLoaded)
        {
            inputs.RemoveBefore(inputs.End);
            client.LastInput[0] = 0;
            return;
        }

        var waitingCount = Math.Max(inputs.Count - 1, 0);
        var excess = client.Backlog.TakeExcess(waitingCount, Now);
        while (excess > 0 && inputs.Count > 1 && inputs[inputs.First][0] == inputs[inputs.First + 1][0])
        {
            inputs.RemoveBefore(inputs.First + 1);
            excess--;
        }

        if (inputs.Count > 0)
        {
            client.LastInput = inputs[inputs.First];
            inputs.RemoveBefore(inputs.First + 1);
        }
        else if (Now - client.LastHeard > LettingGoTime)
        {
            client.LastInput[0] = 0;
        }
    }

    private void Remove(int index, MultiplayerEndReason reason)
    {
        ref var client = ref _clients[index];
        Outbox.AddLeave(client.Address, client.Connection, reason);
        Log.Info("Player {0} left the match: {1}"u8, index + 2, MultiplayerEndReasonFunctions.GetName(reason));
        client = new MultiplayerHostedClient { Address = client.Address };
        ClientCount--;
        if (ClientCount == 0)
        {
            _world.Clear();
        }
    }
}
