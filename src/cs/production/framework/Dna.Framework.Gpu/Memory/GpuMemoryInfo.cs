// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuMemoryInfo : IStringFormattable
{
    private const long Megabyte = 1024 * 1024;
    private const int MeasureFrames = 30;

    private static GpuMemoryState _state = new()
    {
        IsUnified = CpuMemoryInfo.Current.IsSharedWithGpu ? 1 : 0
    };

    public static GpuMemoryInfo Current => default;

    public bool IsUnified
    {
        get
        {
            Read();
            return Volatile.Read(ref _state.IsUnified) != 0;
        }
    }

    public bool IsKnown
    {
        get
        {
            Read();
            return Volatile.Read(ref _state.IsRead) != 0 && _state.Budget > 0;
        }
    }

    public long Budget
    {
        get
        {
            Read();
            return _state.Budget;
        }
    }

    public long GetUsed()
    {
        Read();
        return GpuBackend.GetUsedMemory(_state);
    }

    [UnscopedRef]
    public StringFormatValue ToStringFormatValue()
    {
        return StringFormatValue.From(in this);
    }

    public int Write(
        Span<byte> destination,
        StringSpan format,
        out bool isWhole)
    {
        if (!IsKnown)
        {
            var kind = IsUnified ? "unified with RAM"u8 : "unknown"u8;
            return Strings.Format(
                destination,
                "GPU memory: {0}, and its budget is read once the game has a GPU device"u8,
                1,
                kind,
                default,
                default,
                default,
                out isWhole);
        }

        return Strings.Format(
            destination,
            "GPU memory: {0}, a budget of {1} MB, {2} MB used"u8,
            3,
            IsUnified ? "unified with RAM"u8 : "its own"u8,
            Budget / Megabyte,
            GetUsed() / Megabyte,
            default,
            out isWhole);
    }

    public static implicit operator StringFormatValue(in GpuMemoryInfo value)
    {
        return StringFormatValue.From(in value);
    }

    internal static void MeasureBudget(long frameNumber)
    {
        if (frameNumber % MeasureFrames == 1 && Current.IsKnown)
        {
            Memory.GpuBudget.SetMeasured(Current.GetUsed());
        }
    }

    internal static void OnGpuDeviceMade()
    {
        Volatile.Write(ref _state.IsGpuMade, 1);
    }

    internal static void OnGpuDeviceDestroyed()
    {
        Volatile.Write(ref _state.IsGpuMade, 0);
        Volatile.Write(ref _state.IsRead, 0);
    }

    private static void Read()
    {
        if (Volatile.Read(ref _state.IsRead) != 0 || Volatile.Read(ref _state.IsGpuMade) == 0)
        {
            return;
        }

        _state.Lock.Enter();
        if (_state.IsRead == 0)
        {
            _state.Budget = GpuBackend.ReadMemoryBudget(ref _state);
            Volatile.Write(ref _state.IsRead, 1);
        }

        _state.Lock.Exit();
    }
}
