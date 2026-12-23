// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Checks
{
    public const string IsEnabledSwitch = FailedCheck.IsEnabledSwitch;

    [FeatureSwitchDefinition(IsEnabledSwitch)]
    public static bool IsEnabled => FailedCheck.IsEnabled;

    public static void Fail(ReadOnlySpan<byte> message)
    {
        FailedCheck.EndTheGame(message);
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0)
    {
        StringChecks.Fail(template, 1, value0);
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1)
    {
        StringChecks.Fail(template, 2, value0, value1);
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2)
    {
        StringChecks.Fail(template, 3, value0, value1, value2);
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3)
    {
        StringChecks.Fail(template, 4, value0, value1, value2, value3);
    }

    public static void Fail(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4)
    {
        StringChecks.Fail(template, 5, value0, value1, value2, value3, value4);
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
        StringChecks.Fail(template, 6, value0, value1, value2, value3, value4, value5);
    }
}
