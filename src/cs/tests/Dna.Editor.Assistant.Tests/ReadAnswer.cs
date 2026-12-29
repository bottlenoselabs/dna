// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Editor.Assistant.Tests;

internal sealed class ReadAnswer : IDisposable
{
    public const int TextCapacity = 256;

    public AnswerReader Reader = AnswerReader.Create();

    private readonly StringFixed _answer = StringFixed.Create(Memory.Allocator, TextCapacity);
    private readonly StringFixed _problem = StringFixed.Create(Memory.Allocator, TextCapacity);

    public ReadAnswer(byte[] received, int partLength)
    {
        for (var start = 0; start < received.Length; start += partLength)
        {
            var length = Math.Min(partLength, received.Length - start);
            AnswerFunctions.Read(
                ref Reader,
                received.AsSpan(start, length),
                _answer,
                _problem);
        }
    }

    public string Answer => Encoding.UTF8.GetString(_answer.AsUtf8());

    public string Problem => Encoding.UTF8.GetString(_problem.AsUtf8());

    public string Session => Encoding.UTF8.GetString(Reader.Session.AsUtf8());

    public void Dispose()
    {
        Reader.Destroy();
        _answer.Destroy();
        _problem.Destroy();
    }
}
