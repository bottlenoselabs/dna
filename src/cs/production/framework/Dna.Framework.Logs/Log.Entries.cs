// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Log
{
    public const int MaximumEntryCount = 1024;

    private static LogState* _state;

    public static long FirstEntryNumber
    {
        get
        {
            ref var state = ref State;
            state.Lock.Enter();
            var number = state.FirstNumber;
            state.Lock.Exit();
            return number;
        }
    }

    public static long LastEntryNumber
    {
        get
        {
            ref var state = ref State;
            state.Lock.Enter();
            var number = state.LastNumber;
            state.Lock.Exit();
            return number;
        }
    }

    private static ref LogState State
    {
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    var state = Memory.GetSharedState<LogState>("Log"u8, out var isNew);
                    if (isNew)
                    {
                        state->FirstNumber = 1;
                    }

                    _state = state;
                }

                return ref *_state;
            }
        }
    }

    public static bool TryGetEntry(
        long number,
        Span<byte> message,
        out LogEntry entry)
    {
        ref var state = ref State;
        state.Lock.Enter();
        var isFound = number >= state.FirstNumber && number <= state.LastNumber;
        entry = isFound ? ReadEntry(ref state, number, message) : default;
        state.Lock.Exit();
        return isFound;
    }

    public static int GetCount(LogLevel level)
    {
        if (level is < LogLevel.Debug or >= LogLevel.None)
        {
            return 0;
        }

        ref var state = ref State;
        state.Lock.Enter();
        var count = state.Counts[(int)level];
        state.Lock.Exit();
        return count;
    }

    public static void Clear()
    {
        ref var state = ref State;
        state.Lock.Enter();
        state.FirstNumber = state.LastNumber + 1;
        state.Counts = default;
        state.Lock.Exit();
    }

    private static LogEntry ReadEntry(
        ref LogState state,
        long number,
        Span<byte> message)
    {
        ref readonly var kept = ref GetEntry(ref state, number);
        return new LogEntry
        {
            Time = kept.Time,
            Level = kept.Level,
            Count = kept.Count,
            CallSite = Memory.FindCallSite(kept.CallSite),
            MessageBytes = Utf8.Write(GetText(ref state, kept), message, out _)
        };
    }

    private static void Keep(
        LogLevel level,
        DateTime time,
        StringSpan message,
        int callSite)
    {
        ref var state = ref State;
        state.Lock.Enter();
        state.Counts[(int)level]++;
        if (!TryRepeatLast(ref state, level, time, message, callSite))
        {
            AddEntry(ref state, level, time, message, callSite);
        }

        state.Lock.Exit();
    }

    private static bool TryRepeatLast(
        ref LogState state,
        LogLevel level,
        DateTime time,
        StringSpan message,
        int callSite)
    {
        if (state.LastNumber < state.FirstNumber)
        {
            return false;
        }

        ref var last = ref GetEntry(ref state, state.LastNumber);
        if (last.Level != level || last.CallSite != callSite || !GetText(ref state, last).SequenceEqual(message.AsUtf8()))
        {
            return false;
        }

        last.Time = time;
        last.Count++;
        return true;
    }

    private static void AddEntry(
        ref LogState state,
        LogLevel level,
        DateTime time,
        StringSpan message,
        int callSite)
    {
        var utf8 = message.AsUtf8();
        var text = utf8[..Utf8.FindCharacterStart(utf8, MaximumMessageBytes)];
        var bytesToTheEnd = LogText.SizeBytes - (int)(state.TextEnd % LogText.SizeBytes);
        var textStart = text.Length <= bytesToTheEnd ? state.TextEnd : state.TextEnd + bytesToTheEnd;
        state.TextEnd = textStart + text.Length;
        state.LastNumber++;
        if (state.LastNumber - state.FirstNumber >= MaximumEntryCount)
        {
            state.FirstNumber++;
        }

        while (state.FirstNumber < state.LastNumber && state.TextEnd - GetEntry(ref state, state.FirstNumber).TextStart > LogText.SizeBytes)
        {
            state.FirstNumber++;
        }

        ref var entry = ref GetEntry(ref state, state.LastNumber);
        entry = new LogEntryState
        {
            Time = time,
            TextStart = textStart,
            TextLength = text.Length,
            Count = 1,
            Level = level,
            CallSite = callSite
        };
        text.CopyTo(GetText(ref state, entry));
    }

    private static ref LogEntryState GetEntry(ref LogState state, long number)
    {
        return ref state.Entries[(int)(number % MaximumEntryCount)];
    }

    private static Span<byte> GetText(ref LogState state, in LogEntryState entry)
    {
        return ((Span<byte>)state.Text).Slice((int)(entry.TextStart % LogText.SizeBytes), entry.TextLength);
    }
}
