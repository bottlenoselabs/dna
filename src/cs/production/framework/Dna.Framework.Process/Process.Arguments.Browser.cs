// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const int MaximumArgumentCountInBrowser = 1024;

    [SupportedOSPlatform("browser")]
    private static int ReadArgumentsInBrowser(Span<byte> destination)
    {
        nuint count;
        nuint length;
        unsafe
        {
            if (Browser.GetArgumentSizes(&count, &length) != 0 || count == 0)
            {
                return 0;
            }
        }

        if (count > MaximumArgumentCountInBrowser || length > (nuint)destination.Length)
        {
            return -1;
        }

        Span<nint> arguments = stackalloc nint[MaximumArgumentCountInBrowser];
        fixed (nint* argumentsStart = arguments)
        fixed (byte* start = destination)
        {
            unsafe
            {
                if (Browser.GetArguments(argumentsStart, start) != 0)
                {
                    return 0;
                }
            }
        }

        return RemoveProgramName(destination, (int)length);
    }
}
