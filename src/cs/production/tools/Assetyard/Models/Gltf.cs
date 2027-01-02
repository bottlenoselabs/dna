// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal sealed class Gltf
{
    public string[]? ExtensionsRequired { get; init; }

    public string[]? ExtensionsUsed { get; init; }

    public int Scene { get; init; }

    public GltfScene?[]? Scenes { get; init; }

    public GltfNode?[]? Nodes { get; init; }

    public GltfMesh?[]? Meshes { get; init; }

    public GltfMaterial?[]? Materials { get; init; }

    public GltfAccessor?[]? Accessors { get; init; }

    public GltfBufferView?[]? BufferViews { get; init; }

    public GltfBuffer?[]? Buffers { get; init; }

    public object?[]? Textures { get; init; }

    public object?[]? Skins { get; init; }

    public object?[]? Animations { get; init; }
}
