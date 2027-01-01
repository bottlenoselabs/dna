// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct LocalTime
{
    private const int FirstFileTimeYear = 1601;

    [SupportedOSPlatform("windows")]
    private static LocalTime ReadNowOnWindows()
    {
        long fileTime;
        long localFileTime;
        unsafe
        {
            Kernel32.ReadPreciseTime(&fileTime);
            if (Kernel32.ConvertToLocalFileTime(&fileTime, &localFileTime) == 0)
            {
                return default;
            }
        }

        return new LocalTime((CountDaysBefore(FirstFileTimeYear) * TimeSpan.TicksPerDay) + localFileTime);
    }
}
