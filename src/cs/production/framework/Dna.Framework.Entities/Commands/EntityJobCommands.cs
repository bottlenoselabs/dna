// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityJobCommands
{
    public WorldState* World;
    public EntityCommandList* List;

    public static EntityJobCommands Current
    {
        get
        {
            unsafe
            {
                var current = (EntityJobCommands*)Jobs.BatchData;
                return current == null ? default : *current;
            }
        }
    }
}
