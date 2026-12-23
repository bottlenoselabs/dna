// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

internal static class FailedCheck
{
    public const string IsEnabledSwitch = "bottlenoselabs.Dna.Framework.IsEnabledChecks";
    public const int MaximumMessageBytes = 4096;

    private static readonly bool IsEnabledValue = !AppContext.TryGetSwitch(IsEnabledSwitch, out var isEnabled) || isEnabled;

    [FeatureSwitchDefinition(IsEnabledSwitch)]
    public static bool IsEnabled => IsEnabledValue;

    internal static delegate*<ReadOnlySpan<byte>, void> Writer { get; set; }

    public static void EndTheGame(ReadOnlySpan<byte> message)
    {
        var writer = Writer;
        if (writer != null)
        {
            unsafe
            {
                writer(message);
            }

            return;
        }

        Write(message);
        if (Debugger.IsAttached)
        {
            Debugger.Break();
        }

        Environment.FailFast(null);
    }

    private static void Write(ReadOnlySpan<byte> message)
    {
        var start = "crit: "u8;
        var text = message[..Math.Min(message.Length, MaximumMessageBytes)];
        Span<byte> line = stackalloc byte[start.Length + text.Length + 1];
        start.CopyTo(line);
        text.CopyTo(line[start.Length..]);
        line[^1] = (byte)'\n';
        App.WriteStandardError(line);
    }
}
