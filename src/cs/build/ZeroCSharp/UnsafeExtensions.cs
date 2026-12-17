// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace System.Runtime.CompilerServices;

internal static class UnsafeExtensions
{
    extension(Unsafe)
    {
        public static TTo BitCast<TFrom, TTo>(TFrom source)
            where TFrom : struct
            where TTo : struct
        {
            return Unsafe.As<TFrom, TTo>(ref source);
        }
    }
}
