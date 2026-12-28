// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class EntityJobCommands
{
    [ThreadStatic]
    private static nint _world;

    [ThreadStatic]
    private static nint _commands;

    public static WorldState* World
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        get => (WorldState*)_world;
    }

    public static EntityCommandList* Commands
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        get => (EntityCommandList*)_commands;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Set(
        WorldState* world,
        EntityCommandList* commands)
    {
        _world = (nint)world;
        _commands = (nint)commands;
    }
}
