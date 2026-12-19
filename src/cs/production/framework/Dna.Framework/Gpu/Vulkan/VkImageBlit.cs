// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkImageBlit
{
    public VkImageSubresourceLayers SourceSubresource;
    public VkOffset3D SourceStart;
    public VkOffset3D SourceEnd;
    public VkImageSubresourceLayers DestinationSubresource;
    public VkOffset3D DestinationStart;
    public VkOffset3D DestinationEnd;
}
