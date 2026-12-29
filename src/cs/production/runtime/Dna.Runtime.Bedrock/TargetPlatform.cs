// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static class TargetPlatform
{
    public const string IsBrowserSwitch = "bottlenoselabs.Dna.Runtime.IsBrowser";
    public const string IsMacOSSwitch = "bottlenoselabs.Dna.Runtime.IsMacOS";
    public const string IsLinuxSwitch = "bottlenoselabs.Dna.Runtime.IsLinux";
    public const string IsWindowsSwitch = "bottlenoselabs.Dna.Runtime.IsWindows";
    public const string IsZeroCSharpSwitch = "bottlenoselabs.Dna.Runtime.IsZeroCSharp";

    private static readonly bool IsZeroCSharpValue = AppContext.TryGetSwitch(IsZeroCSharpSwitch, out var isEnabled) && isEnabled;

    [FeatureSwitchDefinition(IsBrowserSwitch)]
    [SupportedOSPlatformGuard("browser")]
    public static bool IsBrowser => OperatingSystem.IsBrowser();

    [FeatureSwitchDefinition(IsMacOSSwitch)]
    [SupportedOSPlatformGuard("macos")]
    public static bool IsMacOS => OperatingSystem.IsMacOS();

    [FeatureSwitchDefinition(IsLinuxSwitch)]
    [SupportedOSPlatformGuard("linux")]
    public static bool IsLinux => OperatingSystem.IsLinux();

    [FeatureSwitchDefinition(IsWindowsSwitch)]
    [SupportedOSPlatformGuard("windows")]
    public static bool IsWindows => OperatingSystem.IsWindows();

    [FeatureSwitchDefinition(IsZeroCSharpSwitch)]
    public static bool IsZeroCSharp => IsZeroCSharpValue;

    [SupportedOSPlatformGuard("linux")]
    [SupportedOSPlatformGuard("macos")]
    public static bool IsUnix => IsLinux || IsMacOS;
}
