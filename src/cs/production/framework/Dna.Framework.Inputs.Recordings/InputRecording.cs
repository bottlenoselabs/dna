// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputRecording
{
    public const int MatchBytes = 80;
    public const int MostNamesBytes = 4096;

    private const int BlockBytes = InputRecordingFile.MostBlockBytes;
    private const int MostEntryBytes = 64;
    private const int MostPosition = 1 << 30;

    private InputRecordingState* _state;

    private InputRecording(InputRecordingState* state)
    {
        _state = state;
    }

    public readonly bool IsAlive => _state != null;

    private readonly ref InputRecordingState State
    {
        get
        {
            unsafe
            {
                return ref *_state;
            }
        }
    }

    public static Result Create(StringSpan path, out InputRecording recording)
    {
        recording = default;
        var created = Files.CreateWithoutLog(FileFolder.System, path);
        if (created.IsError)
        {
            return created.Error;
        }

        var block = Memory.Allocator.Allocate<InputRecordingState>(1);
        ref var state = ref block.GetRef<InputRecordingState>(0);
        state = default;
        state.Block = block;
        state.Writer = created.Value;
        state.IsText = path.AsUtf8().EndsWith(".txt"u8);
        state.Buffer = ArrayFrozen.Create<byte>(Memory.Allocator, Lz4.HistoryBytes + BlockBytes);
        if (state.IsText)
        {
            state.Text = ArrayBounded.Create<byte>(Memory.Allocator, BlockBytes);
        }
        else
        {
            state.Compressed = ArrayFrozen.Create<byte>(Memory.Allocator, InputRecordingFile.BlockHeaderBytes + Lz4.GetMostCompressedBytes(BlockBytes));
            state.Table = ArrayFrozen.Create<int>(Memory.Allocator, Lz4.TableLength);
            Span<byte> header = stackalloc byte[InputRecordingFile.HeaderBytes];
            InputRecordingFile.WriteHeader(header);
            state.IsFailed = state.Writer.Write(header).IsError;
        }

        recording = new InputRecording((InputRecordingState*)block.Address);
        return Result.Success;
    }

    public readonly bool BeginFrame(long frame, TimeSpan elapsedTime)
    {
        SetFrame(frame);
        WriteTime(elapsedTime);
        return !State.IsFailed;
    }

    public readonly void SetFrame(long frame)
    {
        ref var state = ref State;
        if (frame == state.Frame)
        {
            return;
        }

        var frameCount = frame - state.Frame;
        state.Frame = frame;
        var writer = Begin(frameCount == 1 ? InputRecordingEntry.NextFrame : InputRecordingEntry.LaterFrame);
        if (frameCount != 1)
        {
            writer.WriteNumber((ulong)frameCount);
        }

        State.Length += writer.Length;
    }

    public readonly void WriteTime(TimeSpan elapsedTime)
    {
        var writer = Begin(InputRecordingEntry.Time);
        writer.WriteNumber((ulong)elapsedTime.Ticks);
        State.Length += writer.Length;
    }

    public readonly void WriteSize(int width, int height)
    {
        ref var state = ref State;
        if (state.HasSize && width == state.Width && height == state.Height)
        {
            return;
        }

        state.HasSize = true;
        state.Width = width;
        state.Height = height;
        var writer = Begin(InputRecordingEntry.Size);
        writer.WriteNumber((ulong)width);
        writer.WriteNumber((ulong)height);
        state.Length += writer.Length;
    }

    public readonly void WriteState(ulong stateHash)
    {
        var writer = Begin(InputRecordingEntry.State);
        writer.Write(stateHash);
        State.Length += writer.Length;
    }

    public readonly void WriteEvents(ReadOnlySpan<InputEvent> inputEvents)
    {
        foreach (ref readonly var inputEvent in inputEvents)
        {
            WriteEvent(inputEvent);
        }
    }

    public readonly void WriteEvent(in InputEvent inputEvent)
    {
        ref var state = ref State;
        var isMove = inputEvent.Type == InputEventType.MouseMove;
        var hasPosition = isMove || InputText.IsNewMousePosition(inputEvent.MousePosition, state.MousePosition);
        var writer = Begin(InputRecordingEntry.Event);
        writer.Write((byte)inputEvent.Type);
        writer.Write(hasPosition);
        if (hasPosition)
        {
            state.MousePosition = inputEvent.MousePosition;
            writer.Write(inputEvent.MousePosition);
        }

        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown or InputEventType.KeyRepeat or InputEventType.KeyUp:
                writer.Write((byte)inputEvent.Key);
                break;
            case InputEventType.MouseButtonDown or InputEventType.MouseButtonUp:
                writer.Write((byte)inputEvent.MouseButton);
                break;
            case InputEventType.MouseMove:
                writer.Write(inputEvent.MouseMovement);
                break;
            case InputEventType.Text:
                writer.WriteNumber((ulong)inputEvent.Character);
                break;
            case InputEventType.TextCommand:
                writer.Write((byte)inputEvent.TextCommand);
                break;
            case InputEventType.GamepadButtonDown or InputEventType.GamepadButtonUp:
                writer.Write((byte)inputEvent.Gamepad);
                writer.Write((byte)inputEvent.GamepadButton);
                break;
            case InputEventType.GamepadStickMove:
                writer.Write((byte)inputEvent.Gamepad);
                writer.Write((byte)inputEvent.GamepadStick);
                writer.Write(inputEvent.StickPosition);
                break;
            case InputEventType.GamepadRemoved or InputEventType.GamepadAdded:
                writer.Write((byte)inputEvent.Gamepad);
                break;
            default:
                writer.Write(inputEvent.MouseWheel);
                break;
        }

        state.Length += writer.Length;
    }

    public readonly void WriteWidget(ReadOnlySpan<byte> names)
    {
        var writer = Begin(InputRecordingEntry.Widget, names.Length);
        writer.WriteNumber((ulong)names.Length);
        writer.Write(names);
        State.Length += writer.Length;
        State.MousePosition = InputText.UnknownMousePosition;
    }

    public readonly void WriteHost(ushort port)
    {
        SetFirstFrame();
        var writer = Begin(InputRecordingEntry.Host);
        writer.Write(port);
        State.Length += writer.Length;
    }

    public readonly void WriteJoin(NetworkAddress host)
    {
        SetFirstFrame();
        var writer = Begin(InputRecordingEntry.Join);
        writer.Write(host.Ip);
        writer.Write(host.Port);
        State.Length += writer.Length;
    }

    public readonly void WriteMatch(ReadOnlySpan<byte> bytes)
    {
        SetFirstFrame();
        var writer = Begin(InputRecordingEntry.Match, bytes.Length);
        writer.Write(bytes);
        State.Length += writer.Length;
    }

    public readonly void WritePacket(NetworkAddress from, ReadOnlySpan<byte> packet)
    {
        SetFirstFrame();
        var writer = Begin(InputRecordingEntry.Packet, packet.Length);
        writer.Write(from.Ip);
        writer.Write(from.Port);
        writer.WriteNumber((ulong)packet.Length);
        writer.Write(packet);
        State.Length += writer.Length;
    }

    public readonly void Flush()
    {
        ref var state = ref State;
        if (state.Length == 0)
        {
            return;
        }

        if (state.IsText)
        {
            AddText(ref state);
            WriteText(ref state);
        }
        else
        {
            Write(ref state, Compress(ref state));
            KeepHistory(ref state);
        }

        state.Length = 0;
    }

    public bool Destroy()
    {
        if (!IsAlive)
        {
            return true;
        }

        Flush();
        ref var state = ref State;
        var isWritten = !state.IsFailed;
        state.Writer.Close();
        state.Text.Destroy();
        state.Table.Destroy();
        state.Compressed.Destroy();
        state.Buffer.Destroy();
        var block = state.Block;
        Memory.Allocator.Free(block);
        this = default;
        return isWritten;
    }

    private readonly void SetFirstFrame()
    {
        SetFrame(Math.Max(State.Frame, 1));
    }

    private readonly InputRecordingWriter Begin(InputRecordingEntry entry, int dataBytes = 0)
    {
        if (BlockBytes - State.Length < MostEntryBytes + dataBytes)
        {
            Flush();
        }

        ref var state = ref State;
        return new InputRecordingWriter(state.Buffer.AsSpan()[(Lz4.HistoryBytes + state.Length)..], entry);
    }

    private static void AddText(ref InputRecordingState state)
    {
        Span<byte> line = stackalloc byte[InputRecordingText.MostLineBytes];
        var entries = new BytesReader(state.Buffer.AsSpan().Slice(Lz4.HistoryBytes, state.Length));
        while (!entries.Rest.IsEmpty)
        {
            if (!state.TextWriter.TryWriteNext(ref entries, line, out var length))
            {
                state.IsFailed = true;
                return;
            }

            if (length > state.Text.Capacity - state.Text.Count)
            {
                WriteText(ref state);
            }

            _ = state.Text.AddRange(line[..length]);
        }
    }

    private static void WriteText(ref InputRecordingState state)
    {
        Write(ref state, state.Text.AsSpan());
        state.Text.Clear();
    }

    private static void Write(ref InputRecordingState state, ReadOnlySpan<byte> bytes)
    {
        state.IsFailed = state.IsFailed || state.Writer.Write(bytes).IsError;
    }

    private static ReadOnlySpan<byte> Compress(ref InputRecordingState state)
    {
        if (state.Position > MostPosition)
        {
            state.Table.AsSpan().Clear();
            state.Position = state.HistoryLength;
        }

        var bytes = state.Buffer.AsSpan().Slice(Lz4.HistoryBytes - state.HistoryLength, state.HistoryLength + state.Length);
        var compressed = state.Compressed.AsSpan();
        var length = Lz4.Compress(
            bytes,
            state.HistoryLength,
            state.Position - state.HistoryLength,
            state.Table.AsSpan(),
            compressed[InputRecordingFile.BlockHeaderBytes..]);
        return InputRecordingFile.WriteBlock(bytes[state.HistoryLength..], compressed, length);
    }

    private static void KeepHistory(ref InputRecordingState state)
    {
        var buffer = state.Buffer.AsSpan();
        var historyLength = Math.Min(state.HistoryLength + state.Length, Lz4.HistoryBytes);
        buffer.Slice(Lz4.HistoryBytes + state.Length - historyLength, historyLength).CopyTo(buffer[(Lz4.HistoryBytes - historyLength)..]);
        state.HistoryLength = historyLength;
        state.Position += state.Length;
    }
}
