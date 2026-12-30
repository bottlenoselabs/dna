// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct HotReloadTool
{
    public ChildProgram Program;
    public bool CanStart;
    public bool IsBuilding;
    public bool IsStopping;
    public bool HasFailed;

    public readonly bool IsWatching => Program.IsAlive && !IsBuilding && !IsStopping;
}
