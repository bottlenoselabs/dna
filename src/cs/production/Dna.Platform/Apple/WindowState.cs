// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Platform.Apple;

internal struct WindowState
{
    public nint Window;
    public nint Layer;
    public bool IsCloseRequested;
}
