// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class MatchFunctions
{
    public static bool IsCounted(World world)
    {
        return !world.Get<Match>().IsEditing && !world.Get<Crowd>().IsOn;
    }
}
