// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static class RandomOrder
{
    public static void Shuffle(Span<Entity> entities)
    {
        var state = 12345UL;
        for (var i = entities.Length - 1; i > 0; i--)
        {
            state = (state * 6364136223846793005UL) + 1442695040888963407UL;
            var other = (int)((state >> 33) % (ulong)(i + 1));
            (entities[i], entities[other]) = (entities[other], entities[i]);
        }
    }
}
