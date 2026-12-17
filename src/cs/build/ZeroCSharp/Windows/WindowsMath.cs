// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace System.Runtime.InteropServices;

internal static class WindowsMath
{
    [UnmanagedCallersOnly(EntryPoint = "fabsf")]
    public static float AbsoluteValue(float value)
    {
        return BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(value) & int.MaxValue);
    }
}
