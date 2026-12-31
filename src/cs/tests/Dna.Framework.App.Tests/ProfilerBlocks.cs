// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class ProfilerBlocks
{
    public static ProfilerBlock Find(StringSpan name)
    {
        foreach (ref readonly var block in Profiler.Blocks)
        {
            if (block.Name.AsUtf8().SequenceEqual(name.AsUtf8()))
            {
                return block;
            }
        }

        return default;
    }
}
