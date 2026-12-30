// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct HotReloadEvent
{
    public HotReloadEvent(HotReloadEventType type, StringSpan path)
    {
        Type = type;
        Path = path;
    }

    public HotReloadEventType Type { get; }

    public StringSpan Path { get; }
}
