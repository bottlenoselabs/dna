// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

internal partial struct MultiplayerClient
{
    private static readonly TimeSpan JoinTime = TimeSpan.FromMilliseconds(250);

    private MultiplayerRules _rules;
    private MultiplayerSteps _steps;
    private MultiplayerInputs _inputs;
    private MultiplayerStateHash _stateHash;
    private ArrayFrozen<byte> _world;
    private TimeSpan _lastHeard;
    private TimeSpan _lastSent;
    private ulong _connection;
    private ulong _nonce;
    private bool _isSendingDue;
    private uint _worldId;
    private long _receivedStep;
    private long _receivedInput;
    private long _nextInput;
    private MultiplayerStep _lastStep;
    private int _confirmedAtOnce;
    private bool _isSaved;
    private uint _loadingWorldId;
    private long _loadingStep;
    private int _loadingBytes;
    private int _firstMissingPiece;
    private ulong _laterPieces;

    public MultiplayerOutbox Outbox;

    public TimeSpan Now { get; set; }

    public NetworkAddress Host { get; private init; }

    public MultiplayerStatus Status { get; private set; }

    public MultiplayerEndReason EndReason { get; private set; }

    public int Player { get; private set; }

    public long StepCount { get; private set; }

    public MultiplayerStepKind StepKind { get; private set; }

    public readonly bool IsStateHashWanted => StepKind == MultiplayerStepKind.Confirmed && StepCount % _rules.StepsPerSecond == 0;

    public readonly long PlayedStep => StepCount + (_nextInput - _inputs.First);

    public readonly bool IsStepLate => StepKind == MultiplayerStepKind.Confirmed && _receivedStep - StepCount > _rules.MostGuessedSteps;

    public readonly bool IsRestoreWanted => HasConfirmedStep && _isSaved;

    public readonly bool IsSaveWanted => Status == MultiplayerStatus.Playing && !HasConfirmedStep && !_isSaved;

    private readonly bool HasConfirmedStep => Status == MultiplayerStatus.Playing && _receivedStep > StepCount && _confirmedAtOnce < MultiplayerRules.MostConfirmedStepsAtOnce;

    private readonly bool CanGuess => Status == MultiplayerStatus.Playing && _lastStep.Players != 0;

    public static MultiplayerClient Create(
        in MultiplayerRules rules,
        NetworkAddress host,
        ulong nonce)
    {
        return new MultiplayerClient
        {
            _rules = rules,
            Host = host,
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
        _lastStep = default;
        _isSaved = false;
        _isSendingDue = true;
        Status = MultiplayerStatus.Playing;
        return true;
    }

    public bool TryStep(ref StepClock clock)
    {
        _isSaved |= IsSaveWanted;
        StepKind = ChooseStep(ref clock);
        switch (StepKind)
        {
            case MultiplayerStepKind.Confirmed:
                TakeConfirmed();
                break;
            case MultiplayerStepKind.Repeated:
                _nextInput++;
                break;
            case MultiplayerStepKind.None:
                clock.DropLateSteps();
                _confirmedAtOnce = 0;
                break;
        }

        return StepKind != MultiplayerStepKind.None;
    }

    public void PlayStep(ReadOnlySpan<byte> input, out MultiplayerStep step)
    {
        step = _lastStep;
        if (StepKind == MultiplayerStepKind.None)
        {
            Checks.Fail("A client played a step without a TryStep that returned true."u8);
            return;
        }

        if (StepKind == MultiplayerStepKind.Confirmed)
        {
            return;
        }

        if (StepKind == MultiplayerStepKind.New)
        {
            _ = _inputs.TryAdd(input);
            _nextInput = _inputs.End;
            _isSendingDue = true;
        }

        step.Inputs[Player] = _inputs[_nextInput - 1];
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
            Outbox.AddLeave(Host, _connection, reason);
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

    private readonly MultiplayerStepKind ChooseStep(ref StepClock clock)
    {
        if (HasConfirmedStep)
        {
            return MultiplayerStepKind.Confirmed;
        }

        if (!CanGuess)
        {
            return MultiplayerStepKind.None;
        }

        if (_nextInput < _inputs.End)
        {
            return MultiplayerStepKind.Repeated;
        }

        return _inputs.Count < _rules.MostGuessedSteps && clock.TryStep() ? MultiplayerStepKind.New : MultiplayerStepKind.None;
    }

    private void TakeConfirmed()
    {
        StepCount++;
        _lastStep = _steps.Get(StepCount);
        _inputs.RemoveBefore(Math.Min(_lastStep.NextInputs[Player], _receivedInput));
        _nextInput = _inputs.First;
        _confirmedAtOnce++;
        _isSaved = false;
        _isSendingDue = true;
    }

    private void Finish(MultiplayerEndReason reason)
    {
        Status = MultiplayerStatus.Ended;
        EndReason = reason;
        Log.Info("The match with {0} ended after step {1}: {2}"u8, Host, StepCount, MultiplayerEndReasonFunctions.GetName(reason));
    }

    private void SendJoin()
    {
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        var writer = new MultiplayerPacketWriter(packet, MultiplayerPacketType.Join);
        writer.Write(_connection);
        writer.Write(_nonce);
        writer.Write(_rules.Version[..]);
        Outbox.Add(Host, writer.Written);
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

        Outbox.Add(Host, writer.Written);
    }
}
