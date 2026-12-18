// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class EntityJobCommands
{
    [ThreadStatic]
    private static nint _world;

    [ThreadStatic]
    private static nint _commands;

    public static WorldState* World => (WorldState*)_world;

    public static EntityCommandList* Commands => (EntityCommandList*)_commands;

    public static void Begin(
        WorldState* world,
        EntityCommandList* commands)
    {
        _world = (nint)world;
        _commands = (nint)commands;
    }

    public static void End()
    {
        _world = 0;
        _commands = 0;
    }
}
