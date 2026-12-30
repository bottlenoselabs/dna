// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Intrinsics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Maths
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float MaxBranchless(float left, float right)
    {
        var leftVector = ToVector128(left);
        var rightVector = ToVector128(right);
        var isLeftLarger = Vector128.GreaterThan(leftVector, rightVector);
        return Vector128.ConditionalSelect(isLeftLarger, leftVector, rightVector).ToScalar();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> ToVector128(float value)
    {
        unsafe
        {
            return Vector128.CreateScalarUnsafe(value);
        }
    }
}
