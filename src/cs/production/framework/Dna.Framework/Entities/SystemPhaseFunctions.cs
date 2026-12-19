// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class SystemPhaseFunctions
{
    public static ReadOnlySpan<byte> GetName(SystemPhase phase)
    {
        return phase switch
        {
            SystemPhase.OnLoad => "OnLoad"u8,
            SystemPhase.PostLoad => "PostLoad"u8,
            SystemPhase.PreUpdate => "PreUpdate"u8,
            SystemPhase.OnUpdate => "OnUpdate"u8,
            SystemPhase.OnValidate => "OnValidate"u8,
            SystemPhase.PostUpdate => "PostUpdate"u8,
            SystemPhase.PreStore => "PreStore"u8,
            _ => "OnStore"u8
        };
    }
}
