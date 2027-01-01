// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    [SupportedOSPlatform("macos")]
    private static int ReadArgumentsOnMacOS(Span<byte> destination)
    {
        var length = 0;
        unsafe
        {
            var count = *MacOS.GetArgumentCount();
            var arguments = *MacOS.GetArguments();
            for (var i = 1; i < count; i++)
            {
                var argument = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(arguments[i]);
                if (!AppendArgument(argument, destination, ref length))
                {
                    return -1;
                }
            }
        }

        return length;
    }
}
