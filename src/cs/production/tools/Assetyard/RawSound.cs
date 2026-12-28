// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal readonly struct RawSound
{
    public required int ChannelCount { get; init; }

    public required byte[] Samples { get; init; }
}
