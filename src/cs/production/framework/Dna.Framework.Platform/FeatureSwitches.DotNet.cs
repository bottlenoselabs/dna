// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class FeatureSwitches
{
    public const string IsEnabledChecksName = "bottlenoselabs.Dna.Framework.IsEnabledChecks";
    public const string IsEnabledProfilerName = "bottlenoselabs.Dna.Framework.IsEnabledProfiler";

    public static bool IsZeroCSharp => false;

    public static bool IsEnabledChecks => !AppContext.TryGetSwitch(IsEnabledChecksName, out var isEnabled) || isEnabled;

    public static bool IsEnabledProfiler => !AppContext.TryGetSwitch(IsEnabledProfilerName, out var isEnabled) || isEnabled;
}
