// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

internal partial struct MultiplayerClient
{
    private const int MostExtraSteps = 10;

    private static readonly TimeSpan JoinTime = TimeSpan.FromMilliseconds(250);

    private MultiplayerRules _rules;
    private NetworkAddress _host;
    private MultiplayerSteps _steps;
    private MultiplayerInputs _inputs;
    private MultiplayerBacklog _backlog;
    private MultiplayerStateHash _stateHash;
    private ArrayFrozen<byte> _world;
    private TimeSpan _lastHeard;
    private TimeSpan _lastSent;
    private ulong _connection;
    private ulong _nonce;
    private int _extraStepCount;
    private bool _isSendingDue;
    private uint _worldId;
    private long _receivedStep;
    private uint _loadingWorldId;
    private long _loadingStep;
    private int _loadingBytes;
    private int _firstMissingPiece;
    private ulong _laterPieces;

    public MultiplayerOutbox Outbox;

    public TimeSpan Now { get; set; }

    public MultiplayerStatus Status { get; private set; }

    public MultiplayerEndReason EndReason { get; private set; }

    public int Player { get; private set; }

    public long StepCount { get; private set; }

    public readonly bool CanStep => Status == MultiplayerStatus.Playing && _receivedStep > StepCount;

    public readonly bool IsStateHashWanted => Status == MultiplayerStatus.Playing && StepCount % _rules.StepsPerSecond == 0;

    public static MultiplayerClient Create(
        in MultiplayerRules rules,
        NetworkAddress host,
        ulong nonce)
    {
        return new MultiplayerClient
        {
            _rules = rules,
            _host = host,
            _steps = MultiplayerSteps.Create(rules.StepCapacity),
            _world = ArrayFrozen.Create<byte>(Memory.Allocator, MultiplayerRules.MostWorldBytes),
            _nonce = nonce,
            _isSendingDue = true,
            Outbox = MultiplayerOutbox.Create(),
            Status = MultiplayerStatus.Joining
        };
    }

    public void LeaveIfLost()
    {
        if (Status == MultiplayerStatus.Ended || Now - _lastHeard <= MultiplayerRules.SilenceTime)
        {
            return;
        }

        Leave(Player == 0 ? MultiplayerEndReason.NoAnswer : MultiplayerEndReason.LostConnection);
    }

    public int TakeExtraStepCount()
    {
        var extraStepCount = _extraStepCount;
        _extraStepCount = 0;
        return extraStepCount;
    }

    [UnscopedRef]
    public bool TryTakeWorld(out ReadOnlySpan<byte> world)
    {
        world = default;
        if (Status == MultiplayerStatus.Ended || _loadingWorldId <= _worldId || _firstMissingPiece < GetPieceCount(_loadingBytes))
        {
            return false;
        }

        world = _world.AsSpan()[.._loadingBytes];
        _worldId = _loadingWorldId;
        _receivedStep = _loadingStep;
        StepCount = _loadingStep;
        _stateHash = default;
        _backlog = default;
        _isSendingDue = true;
        Status = MultiplayerStatus.Playing;
        return true;
    }

    public void PlayStep(ReadOnlySpan<byte> input, out MultiplayerStep step)
    {
        if (!CanStep)
        {
            Checks.Fail("A client played a step that the host hasn't sent."u8);
            step = default;
            return;
        }

        StepCount++;
        step = _steps.Get(StepCount);
        if (!_inputs.TryAdd(input))
        {
            _inputs[_inputs.End - 1][0] |= input[0];
        }

        _isSendingDue = true;
    }

    public void SetStateHash(ulong stateHash)
    {
        _stateHash = new MultiplayerStateHash
        {
            Step = StepCount,
            Hash = stateHash
        };
    }

    public void Send()
    {
        if (Status == MultiplayerStatus.Ended)
        {
            return;
        }

        if (Status == MultiplayerStatus.Playing)
        {
            var waitingCount = (int)(_receivedStep - StepCount);
            _extraStepCount = Math.Min(_backlog.TakeExcess(waitingCount, Now), MostExtraSteps);
        }

        var isResendDue = Now >= _lastSent + (Player == 0 ? JoinTime : MultiplayerRules.ResendTime);
        if (!_isSendingDue && !isResendDue)
        {
            return;
        }

        _isSendingDue = false;
        _lastSent = Now;
        if (Player == 0)
        {
            SendJoin();
        }
        else
        {
            SendInputs();
        }
    }

    public void Leave(MultiplayerEndReason reason)
    {
        if (Status == MultiplayerStatus.Ended)
        {
            return;
        }

        if (_connection != 0)
        {
            Outbox.AddLeave(_host, _connection, reason);
        }

        Finish(reason);
    }

    public void Destroy()
    {
        _steps.Destroy();
        _world.Destroy();
        Outbox.Destroy();
        this = default;
    }

    private static int GetPieceCount(int worldBytes)
    {
        return (worldBytes + MultiplayerRules.WorldPieceBytes - 1) / MultiplayerRules.WorldPieceBytes;
    }

    private void Finish(MultiplayerEndReason reason)
    {
        Status = MultiplayerStatus.Ended;
        EndReason = reason;
        Log.Info("The match with {0} ended after step {1}: {2}"u8, _host, StepCount, MultiplayerEndReasonFunctions.GetName(reason));
    }

    private void SendJoin()
    {
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        var writer = new MultiplayerPacketWriter(packet, MultiplayerPacketType.Join);
        writer.Write(_connection);
        writer.Write(_nonce);
        writer.Write(_rules.Version[..]);
        Outbox.Add(_host, writer.Written);
    }

    private void SendInputs()
    {
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        var writer = new MultiplayerPacketWriter(packet, MultiplayerPacketType.Inputs);
        writer.Write(_connection);
        writer.Write(_worldId);
        writer.Write(_receivedStep);
        writer.Write(StepCount);
        writer.Write(_loadingWorldId);
        writer.Write(_firstMissingPiece);
        writer.Write(_laterPieces);
        writer.Write(_stateHash.Step);
        writer.Write(_stateHash.Hash);
        writer.Write(_inputs.First);
        writer.Write((byte)_inputs.Count);
        for (var i = _inputs.First; i < _inputs.End; i++)
        {
            writer.Write(_inputs[i][.._rules.InputBytes]);
        }

        Outbox.Add(_host, writer.Written);
    }
}
