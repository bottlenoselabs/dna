// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class LogMessages
{
    private static readonly Lock Lock = new();
    private static readonly List<string> Written = [];

    public static IReadOnlyList<string> Messages
    {
        get
        {
            Lock.Enter();
            var messages = Written.ToArray();
            Lock.Exit();
            return messages;
        }
    }

    public static void Capture()
    {
        Clear();
        unsafe
        {
            Log.Writer = &Write;
            Process.CrashWriter = &Add;
        }
    }

    public static void Release()
    {
        unsafe
        {
            Log.Writer = null;
            Process.CrashWriter = null;
        }

        Clear();
    }

    public static void Clear()
    {
        Lock.Enter();
        Written.Clear();
        Lock.Exit();
    }

    private static void Write(
        LogLevel level,
        StringSpan message)
    {
        Add(message.AsUtf8());
    }

    private static void Add(ReadOnlySpan<byte> message)
    {
        var text = Encoding.UTF8.GetString(message);
        Lock.Enter();
        Written.Add(text);
        Lock.Exit();
    }
}
