// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct GlowArguments
{
    public ulong Picture;
    public ulong BlurredPicture;
    public ulong Sampler;
    public Vector2 Step;
    public float LeastBrightness;
    public float Strength;
}
