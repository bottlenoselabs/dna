// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Concurrent;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static unsafe class LogMessages
{
    public static ConcurrentQueue<string> Messages { get; } = [];

    public static void Capture()
    {
        Messages.Clear();
        Log.Writer = &Write;
        App.CrashWriter = &WriteCrash;
    }

    public static void Release()
    {
        Log.Writer = null;
        App.CrashWriter = null;
        Messages.Clear();
    }

    private static void WriteCrash(ReadOnlySpan<byte> message)
    {
        Messages.Enqueue(Encoding.UTF8.GetString(message));
    }

    private static void Write(
        LogLevel level,
        ReadOnlySpan<byte> message)
    {
        Messages.Enqueue(Encoding.UTF8.GetString(message));
    }
}
