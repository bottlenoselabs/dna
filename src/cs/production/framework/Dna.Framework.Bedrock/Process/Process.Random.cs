// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const int MostRandomBytes = 256;

    public static bool TryGetRandom(Span<byte> destination)
    {
        if (destination.Length > MostRandomBytes)
        {
            return false;
        }

        fixed (byte* start = destination)
        {
            unsafe
            {
                if (TargetPlatform.IsWindows)
                {
                    return Bcrypt.GetRandom(
                        0,
                        start,
                        (uint)destination.Length,
                        Bcrypt.UseSystemRandomFlag) == 0;
                }

                return TargetPlatform.IsUnix && Unix.GetRandom(start, (nuint)destination.Length) == 0;
            }
        }
    }
}
