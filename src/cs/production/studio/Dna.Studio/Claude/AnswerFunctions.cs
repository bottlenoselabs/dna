// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class AnswerFunctions
{
    public static void Read(
        ref AnswerReader reader,
        ReadOnlySpan<byte> received,
        StringBounded answer,
        StringBounded problem)
    {
        var rest = received;
        while (!rest.IsEmpty)
        {
            var length = rest.IndexOf((byte)'\n');
            var part = length < 0 ? rest : rest[..length];
            var room = reader.Line.Capacity - reader.Line.Length;
            _ = reader.Line.Append(part[..Math.Min(part.Length, room)]);
            if (length < 0)
            {
                return;
            }

            EndLine(
                ref reader,
                answer,
                problem);
            rest = rest[(length + 1)..];
        }
    }

    private static void EndLine(
        ref AnswerReader reader,
        StringBounded answer,
        StringBounded problem)
    {
        var line = reader.Line.AsUtf8();
        if (reader.Session.IsEmpty)
        {
            _ = JsonFunctions.AppendUnescaped(reader.Session, JsonFunctions.FindText(line, default, "session_id"u8));
        }

        if (reader.Model.IsEmpty)
        {
            _ = JsonFunctions.AppendUnescaped(reader.Model, JsonFunctions.FindText(line, default, "model"u8));
        }

        var type = JsonFunctions.FindText(line, default, "type"u8);
        if (type.SequenceEqual("stream_event"u8))
        {
            ReadEvent(ref reader, line, answer);
        }
        else if (type.SequenceEqual("system"u8))
        {
            ReadRetry(ref reader, line, problem);
        }
        else if (line.IndexOf("\"is_error\":"u8) >= 0)
        {
            ReadResult(ref reader, line, problem);
        }

        reader.Line.Clear();
    }

    private static void ReadEvent(
        ref AnswerReader reader,
        ReadOnlySpan<byte> line,
        StringBounded answer)
    {
        var block = JsonFunctions.FindText(line, "content_block"u8, "type"u8);
        if (block.SequenceEqual("thinking"u8))
        {
            reader.Status = AnswerStatus.Thinking;
        }

        var text = JsonFunctions.FindText(line, "delta"u8, "text"u8);
        reader.HasText = reader.HasText || !text.IsEmpty;
        reader.IsFull = reader.IsFull || !JsonFunctions.AppendUnescaped(answer, text);
    }

    private static void ReadRetry(
        ref AnswerReader reader,
        ReadOnlySpan<byte> line,
        StringBounded problem)
    {
        if (!JsonFunctions.FindText(line, default, "subtype"u8).SequenceEqual("api_retry"u8))
        {
            return;
        }

        reader.Status = AnswerStatus.Retrying;
        if (JsonFunctions.FindText(line, default, "error"u8).SequenceEqual("authentication_failed"u8))
        {
            problem.Clear();
            _ = problem.Append("Anthropic didn't accept Claude Code's sign-in. Run 'claude auth login' in a terminal, or change ANTHROPIC_API_KEY if you set it."u8);
        }
    }

    private static void ReadResult(
        ref AnswerReader reader,
        ReadOnlySpan<byte> line,
        StringBounded problem)
    {
        reader.IsDone = true;
        var isError = line.IndexOf("\"is_error\":true"u8) >= 0;
        if (!isError && reader.HasText)
        {
            return;
        }

        problem.Clear();
        if (JsonFunctions.FindText(line, default, "api_error"u8).SequenceEqual("no_credential"u8))
        {
            _ = problem.Append("Claude Code isn't signed in. Run 'claude auth login' in a terminal, then ask again."u8);
            return;
        }

        _ = JsonFunctions.AppendUnescaped(problem, JsonFunctions.FindText(line, default, "result"u8));
        if (isError && problem.IsEmpty)
        {
            _ = problem.Append("Claude Code ended with an error. Its messages are in DNA Studio's terminal."u8);
        }
    }
}
