// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Generated;

internal partial struct GameLibraryEntry : IGameLibrary
{
    [UnmanagedCallersOnly(EntryPoint = Plugin.EntryPoint)]
    public static void Load(PluginLoad load)
    {
        load.AttachGame<GameLibraryEntry>();
    }
}
