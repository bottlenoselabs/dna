// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal enum InputRecordingEntry
{
    None,
    NextFrame,
    LaterFrame,
    Time,
    Size,
    State,
    Event,
    Widget,
    Host,
    Join,
    Match,
    Packet
}
