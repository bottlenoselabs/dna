// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Editor;

internal struct HotReloadTool
{
    public ChildProgram Program;
    public bool CanStart;
    public bool IsBuilding;
    public bool IsStopping;
    public bool HasFailed;
}
