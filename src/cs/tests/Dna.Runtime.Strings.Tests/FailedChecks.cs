// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

internal static class FailedChecks
{
    public static List<string> Messages { get; } = [];

    public static void Capture()
    {
        Messages.Clear();
        unsafe
        {
            App.CrashWriter = &Write;
        }
    }

    public static void Release()
    {
        unsafe
        {
            App.CrashWriter = null;
        }

        Messages.Clear();
    }

    private static void Write(ReadOnlySpan<byte> message)
    {
        Messages.Add(Encoding.UTF8.GetString(message));
    }
}
