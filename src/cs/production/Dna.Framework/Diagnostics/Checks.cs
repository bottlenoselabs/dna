// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Checks
{
    public const string IsEnabledSwitch = "bottlenoselabs.Dna.Framework.IsEnabledChecks";

    private static readonly bool IsEnabledValue = !AppContext.TryGetSwitch(IsEnabledSwitch, out var isEnabled) || isEnabled;

    [FeatureSwitchDefinition(IsEnabledSwitch)]
    public static bool IsEnabled => IsEnabledValue;

    internal static bool IsEndingTheGame { get; set; } = true;

    public static void Fail(ReadOnlySpan<byte> message)
    {
        Log.Write(LogLevel.Critical, message);
        End();
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0)
    {
        Log.Write(LogLevel.Critical, template, value0);
        End();
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1)
    {
        Log.Write(LogLevel.Critical, template, value0, value1);
        End();
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2)
    {
        Log.Write(LogLevel.Critical, template, value0, value1, value2);
        End();
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3)
    {
        Log.Write(LogLevel.Critical, template, value0, value1, value2, value3);
        End();
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4)
    {
        Log.Write(LogLevel.Critical, template, value0, value1, value2, value3, value4);
        End();
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        in StringFormatValue value5)
    {
        Log.Write(LogLevel.Critical, template, value0, value1, value2, value3, value4, value5);
        End();
    }

    private static void End()
    {
        if (Debugger.IsAttached)
        {
            Debugger.Break();
        }

        if (IsEndingTheGame)
        {
            Environment.FailFast(null);
        }
    }
}
