// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class InputRecordings
{
    public static Result Convert(ReadOnlySpan<byte> path, ReadOnlySpan<byte> newPath)
    {
        if (Files.Exists(FileFolder.System, newPath))
        {
            return Error.Create(ErrorCode.FileUnwritable, "The file '{0}' is there already. Give the converted recording a new name."u8, newPath);
        }

        var read = InputReplay.ReadText(path, out var text, out _);
        if (read.IsError)
        {
            return read.Error;
        }

        var created = InputRecording.Create(newPath, out var recording);
        if (created.IsError)
        {
            Memory.Allocator.Free(text);
            return created.Error;
        }

        var isCopied = TryCopy(text.Bytes, recording);
        var isWritten = recording.Destroy();
        Memory.Allocator.Free(text);
        if (!isCopied || !isWritten)
        {
            Files.Delete(newPath);
        }

        if (!isCopied)
        {
            return Error.Create(ErrorCode.OutOfRange, "A widget's names in the input recording '{0}' are longer than {1} bytes."u8, path, InputRecording.MostNamesBytes);
        }

        return isWritten ? Result.Success : Error.Create(ErrorCode.FileUnwritable, "The input recording '{0}' couldn't be written."u8, newPath);
    }

    private static bool TryCopy(ReadOnlySpan<byte> text, InputRecording recording)
    {
        var mousePosition = Vector2.Zero;
        var position = 0;
        while (position < text.Length)
        {
            var line = InputReplay.GetLine(text, position, out position);
            var kind = InputText.ReadLine(line, ref mousePosition, out var frame, out var elapsedTime, out var stateHash, out var inputEvent);
            if (kind == InputTextLine.Empty)
            {
                continue;
            }

            recording.SetFrame(frame);
            switch (kind)
            {
                case InputTextLine.Time:
                    recording.WriteTime(elapsedTime);
                    break;
                case InputTextLine.Size:
                    InputText.GetSize(line, out var width, out var height);
                    recording.WriteSize(width, height);
                    break;
                case InputTextLine.State:
                    recording.WriteState(stateHash);
                    break;
                case InputTextLine.Event:
                    recording.WriteEvent(inputEvent);
                    break;
                case InputTextLine.Widget:
                    var names = InputText.GetWidgetNames(line);
                    if (names.Length > InputRecording.MostNamesBytes)
                    {
                        return false;
                    }

                    recording.WriteWidget(names);
                    mousePosition = InputText.UnknownMousePosition;
                    break;
                default:
                    CopyMatchLine(line, recording);
                    break;
            }
        }

        return true;
    }

    private static void CopyMatchLine(ReadOnlySpan<byte> line, InputRecording recording)
    {
        var text = InputText.SplitLine(line, out _, out var name);
        Span<byte> bytes = stackalloc byte[UdpSocket.MostPacketBytes];
        if (name.SequenceEqual(InputText.HostName))
        {
            _ = InputText.ReadHost(text, out var port);
            recording.WriteHost(port);
        }
        else if (name.SequenceEqual(InputText.JoinName))
        {
            _ = InputText.ReadJoin(text, out var host);
            recording.WriteJoin(host);
        }
        else if (name.SequenceEqual(InputText.MatchName))
        {
            var match = bytes[..MultiplayerRecording.MatchBytes];
            _ = InputText.ReadMatch(text, match);
            recording.WriteMatch(match);
        }
        else
        {
            _ = InputText.ReadPacket(text, bytes, out var from, out var packetBytes);
            recording.WritePacket(from, bytes[..packetBytes]);
        }
    }
}
