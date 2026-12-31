// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class FailedChecks
{
    public static List<string> Messages { get; } = [];

    public static void Capture()
    {
        Messages.Clear();
        unsafe
        {
            Process.CrashWriter = &Write;
        }
    }

    public static void Release()
    {
        unsafe
        {
            Process.CrashWriter = null;
        }

        Messages.Clear();
    }

    public static int Count(string text)
    {
        var count = 0;
        foreach (var message in Messages)
        {
            if (message.Contains(text, StringComparison.Ordinal))
            {
                count++;
            }
        }

        return count;
    }

    private static void Write(ReadOnlySpan<byte> message)
    {
        Messages.Add(Encoding.UTF8.GetString(message));
    }
}
