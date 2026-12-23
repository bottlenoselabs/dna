// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

internal static unsafe class FailedChecks
{
    public static List<string> Messages { get; } = [];

    public static void Capture()
    {
        Messages.Clear();
        App.CrashWriter = &Write;
    }

    public static void Release()
    {
        App.CrashWriter = null;
        Messages.Clear();
    }

    private static void Write(ReadOnlySpan<byte> message)
    {
        Messages.Add(Encoding.UTF8.GetString(message));
    }
}
