// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static class Checks
{
    public const string IsEnabledSwitch = "bottlenoselabs.Dna.Runtime.IsEnabledChecks";

    private static readonly bool IsEnabledValue = !AppContext.TryGetSwitch(IsEnabledSwitch, out var isEnabled) || isEnabled;

    [FeatureSwitchDefinition(IsEnabledSwitch)]
    public static bool IsEnabled => IsEnabledValue;

    public static void Fail(ReadOnlySpan<byte> message)
    {
        Process.Crash(message);
    }
}
