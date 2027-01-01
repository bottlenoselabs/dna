// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct CapturedFrame
{
    public GpuTexture Picture;
    public MemoryBlock Png;
    public StringBounded GameName;
    public LocalTime Time;
    public bool IsCaptureAsked;
    public bool IsRemoveAsked;
    public bool HasFailed;
}
