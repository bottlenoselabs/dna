// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Multiplayer
{
    public static bool IsClient
    {
        get => App.SharedState.IsClient;
        internal set => App.SharedState.IsClient = value;
    }
}
