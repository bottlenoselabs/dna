// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Text.Json;

namespace bottlenoselabs.Assetyard;

internal sealed class ModelReader
{
    public const int LargestVertexCount = ushort.MaxValue;
    public const int LargestTriangleCount = 4 * LargestVertexCount;

    private const int CornersPerTriangle = 3;
    private const string Damaged = "is damaged: it names a part that isn't there";

    private static readonly string[] ExtensionsOfShine =
    [
        "KHR_materials_anisotropy",
        "KHR_materials_clearcoat",
        "KHR_materials_ior",
        "KHR_materials_iridescence",
        "KHR_materials_sheen",
        "KHR_materials_specular"
    ];

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly Gltf _gltf;
    private readonly byte[] _data;
    private readonly List<ModelVertex> _vertices = [];
    private readonly List<ushort> _indices = [];
    private string _problem = string.Empty;

    private ModelReader(Gltf gltf, byte[] data)
    {
        _gltf = gltf;
        _data = data;
    }

    public static bool TryRead(
        ReadOnlySpan<byte> glb,
        out RawModel model,
        out string problem)
    {
        model = default;
        if (!GlbReader.TryRead(
            glb,
            out var json,
            out var data,
            out problem))
        {
            return false;
        }

        if (!TryParse(json, out var gltf, out problem))
        {
            return false;
        }

        var reader = new ModelReader(gltf, data.ToArray());
        if (!reader.TryCheckParts() || !reader.TryAddScene())
        {
            problem = reader._problem;
            return false;
        }

        model = new RawModel
        {
            Vertices = [.. reader._vertices],
            Indices = [.. reader._indices]
        };
        return true;
    }

    private static bool TryParse(
        ReadOnlySpan<byte> json,
        [NotNullWhen(true)] out Gltf? gltf,
        out string problem)
    {
        problem = "has nothing in it";
        try
        {
            gltf = JsonSerializer.Deserialize<Gltf>(json, JsonOptions);
            return gltf != null;
        }
        catch (JsonException exception)
        {
            gltf = null;
            problem = $"isn't glTF: {exception.Message}";
            return false;
        }
    }

    private static bool TryFind<T>(
        T?[]? items,
        int? index,
        [NotNullWhen(true)] out T? item)
        where T : class
    {
        item = index >= 0 && index < items?.Length ? items[index.Value] : null;
        return item != null;
    }

    private bool TryCheckParts()
    {
        string[] extensions = [.. _gltf.ExtensionsRequired ?? [], .. _gltf.ExtensionsUsed ?? []];
        var unknownExtension = extensions.FirstOrDefault(extension => !ExtensionsOfShine.Contains(extension));
        if (unknownExtension != null)
        {
            return Fail($"uses glTF's extension {unknownExtension}, which a model can't have: export it without that");
        }

        if (_gltf.Textures is { Length: > 0 })
        {
            return Fail("has an image, which a model can't have yet: give its materials a color instead");
        }

        if (_gltf.Skins is { Length: > 0 })
        {
            return Fail("has a skeleton, which a model can't have yet: export it without skinning");
        }

        return _gltf.Animations is not { Length: > 0 } || Fail("has an animation, which a model can't have yet: export it without animations");
    }

    private bool TryAddScene()
    {
        if (!TryFind(_gltf.Scenes, _gltf.Scene, out var scene))
        {
            return Fail("has no scene");
        }

        var isAdded = new bool[_gltf.Nodes?.Length ?? 0];
        var nodes = new Queue<(int Index, Matrix4x4 ParentToModel)>();
        var gltfToModel = Matrix4x4.CreateScale(-1, 1, -1);
        foreach (var index in scene.Nodes ?? [])
        {
            nodes.Enqueue((index, gltfToModel));
        }

        while (nodes.TryDequeue(out var next))
        {
            if (!TryFind(_gltf.Nodes, next.Index, out var node))
            {
                return Fail(Damaged);
            }

            if (isAdded[next.Index])
            {
                return Fail("is damaged: it has an object in two places");
            }

            isAdded[next.Index] = true;
            if (!TryGetNodeToParent(node, out var nodeToParent))
            {
                return false;
            }

            var nodeToModel = nodeToParent * next.ParentToModel;
            if (node.Mesh != null && !TryAddMesh(node.Mesh, nodeToModel))
            {
                return false;
            }

            foreach (var child in node.Children ?? [])
            {
                nodes.Enqueue((child, nodeToModel));
            }
        }

        return _indices.Count > 0 || Fail("has no triangles");
    }

    private bool TryGetNodeToParent(GltfNode node, out Matrix4x4 nodeToParent)
    {
        nodeToParent = Matrix4x4.Identity;
        var translation = node.Translation ?? [0, 0, 0];
        var rotation = node.Rotation ?? [0, 0, 0, 1];
        var scale = node.Scale ?? [1, 1, 1];
        if (node.Matrix is not (null or { Length: 16 }) || translation.Length != 3 || rotation.Length != 4 || scale.Length != 3)
        {
            return Fail("is damaged: an object's place isn't one");
        }

        nodeToParent = node.Matrix is { } matrix
            ? new Matrix4x4(
                matrix[0],
                matrix[1],
                matrix[2],
                matrix[3],
                matrix[4],
                matrix[5],
                matrix[6],
                matrix[7],
                matrix[8],
                matrix[9],
                matrix[10],
                matrix[11],
                matrix[12],
                matrix[13],
                matrix[14],
                matrix[15])
            : Matrix4x4.CreateScale(new Vector3(scale))
                * Matrix4x4.CreateFromQuaternion(new Quaternion(rotation[0], rotation[1], rotation[2], rotation[3]))
                * Matrix4x4.CreateTranslation(new Vector3(translation));
        return true;
    }

    private bool TryAddMesh(int? meshIndex, in Matrix4x4 meshToModel)
    {
        if (!TryFind(_gltf.Meshes, meshIndex, out var mesh))
        {
            return Fail(Damaged);
        }

        if (!Matrix4x4.Invert(meshToModel, out var modelToMesh))
        {
            return Fail("has an object with a scale of 0");
        }

        var normalToModel = Matrix4x4.Transpose(modelToMesh);
        foreach (var primitive in mesh.Primitives ?? [])
        {
            if (primitive == null)
            {
                return Fail(Damaged);
            }

            if (!TryAddPrimitive(primitive, meshToModel, normalToModel))
            {
                return false;
            }
        }

        return true;
    }

    private bool TryAddPrimitive(
        GltfPrimitive primitive,
        in Matrix4x4 meshToModel,
        in Matrix4x4 normalToModel)
    {
        if (primitive.Mode != GltfPrimitive.Triangles)
        {
            return Fail("has points, lines or strips: export it as triangles");
        }

        if (primitive.Targets is { Length: > 0 })
        {
            return Fail("has shape keys, which a model can't have yet: export it without them");
        }

        if (!TryGetColor(primitive.Material, out var materialColor) ||
            !TryGetVertices(primitive.Attributes ?? [], materialColor, out var vertices) ||
            !TryGetIndices(primitive.Indices, out var indices))
        {
            return false;
        }

        var isIndexed = primitive.Indices != null;
        return TryAddTriangles(
            vertices,
            indices,
            isIndexed ? indices.Count : vertices.Count,
            meshToModel,
            normalToModel);
    }

    private bool TryGetColor(int? materialIndex, out Vector3 color)
    {
        color = Vector3.One;
        if (materialIndex == null)
        {
            return true;
        }

        if (!TryFind(_gltf.Materials, materialIndex, out var material))
        {
            return Fail(Damaged);
        }

        if (material.AlphaMode != GltfMaterial.Solid)
        {
            return Fail("has a see-through material, which a model can't have yet: make it solid");
        }

        if (material.EmissiveFactor?.Any(light => light != 0) == true)
        {
            return Fail("has a material that glows, which a model can't have yet: give it a color without emission");
        }

        if (material.PbrMetallicRoughness?.BaseColorFactor is not { } factor)
        {
            return true;
        }

        if (factor.Length != 4)
        {
            return Fail("is damaged: a material's color isn't one");
        }

        color = new Vector3(factor);
        return true;
    }

    private bool TryGetVertices(
        Dictionary<string, int> attributes,
        Vector3 materialColor,
        out GltfVertices vertices)
    {
        vertices = default;
        if (!attributes.TryGetValue("POSITION", out var positionsIndex))
        {
            return Fail("has a mesh without positions");
        }

        if (!attributes.TryGetValue("NORMAL", out var normalsIndex))
        {
            return Fail("has a mesh without normals: export it with them");
        }

        if (attributes.ContainsKey("COLOR_1"))
        {
            return Fail("has more than one set of vertex colors: export only the active one");
        }

        if (!TryGetElements(positionsIndex, out var positions) || !TryGetElements(normalsIndex, out var normals))
        {
            return false;
        }

        var hasColors = attributes.TryGetValue("COLOR_0", out var colorsIndex);
        var colors = default(GltfElements);
        if (hasColors && !TryGetElements(colorsIndex, out colors))
        {
            return false;
        }

        var areVectors = IsVectorOfFloats(positions) && IsVectorOfFloats(normals);
        var areColors = !hasColors || (colors.ComponentCount >= 3 && colors.ComponentType != GltfComponentType.UInt32);
        if (!areVectors || !areColors || normals.Count != positions.Count || (hasColors && colors.Count != positions.Count))
        {
            return Fail("is damaged: a mesh's positions, normals and colors don't match");
        }

        vertices = new GltfVertices
        {
            Positions = positions,
            Normals = normals,
            Colors = colors,
            MaterialColor = materialColor
        };
        return true;
    }

    private bool TryGetIndices(int? accessorIndex, out GltfElements indices)
    {
        indices = default;
        if (accessorIndex == null)
        {
            return true;
        }

        if (!TryGetElements(accessorIndex, out indices))
        {
            return false;
        }

        var areWholeNumbers = indices.ComponentCount == 1 && indices.ComponentType != GltfComponentType.Float;
        return areWholeNumbers || Fail("is damaged: a mesh's indexes aren't whole numbers");
    }

    private bool TryAddTriangles(
        in GltfVertices vertices,
        in GltfElements indices,
        int cornerCount,
        in Matrix4x4 meshToModel,
        in Matrix4x4 normalToModel)
    {
        if (cornerCount % CornersPerTriangle != 0)
        {
            return Fail("is damaged: its last triangle isn't whole");
        }

        if (cornerCount > (LargestTriangleCount * CornersPerTriangle) - _indices.Count)
        {
            return Fail($"has more than {LargestTriangleCount} triangles, the most that a model can have");
        }

        var isMirrored = meshToModel.GetDeterminant() < 0;
        var addedVertices = new Dictionary<int, ushort>();
        for (var corner = 0; corner < cornerCount; corner++)
        {
            var source = isMirrored ? GetMirroredCorner(corner) : corner;
            var index = indices.Count == 0 ? (uint)source : indices.ReadIndex(source);
            if (index >= vertices.Count)
            {
                return Fail("is damaged: a triangle has a vertex that isn't there");
            }

            if (!addedVertices.TryGetValue((int)index, out var addedIndex))
            {
                if (_vertices.Count == LargestVertexCount)
                {
                    return Fail($"has more than {LargestVertexCount} vertices, the most that a model can have");
                }

                var vertex = vertices.Read((int)index, meshToModel, normalToModel);
                if (!IsFinite(vertex.Position) || !IsFinite(vertex.Normal) || !IsFinite(vertex.Color))
                {
                    return Fail("has a vertex with a position, a normal or a color that isn't one");
                }

                addedIndex = (ushort)_vertices.Count;
                addedVertices.Add((int)index, addedIndex);
                _vertices.Add(vertex);
            }

            _indices.Add(addedIndex);
        }

        return true;
    }

    private bool TryGetElements(int? accessorIndex, out GltfElements elements)
    {
        elements = default;
        if (!TryFind(_gltf.Accessors, accessorIndex, out var accessor))
        {
            return Fail(Damaged);
        }

        if (accessor.Sparse != null)
        {
            return Fail("has sparse data, which a model can't have: export it without that");
        }

        if (!TryFind(_gltf.BufferViews, accessor.BufferView, out var view) || !TryFind(_gltf.Buffers, view.Buffer, out var buffer))
        {
            return Fail(Damaged);
        }

        if (view.Buffer != 0 || buffer.Uri != null)
        {
            return Fail("keeps its data in another file: export it as one .glb file");
        }

        var componentCount = GetComponentCount(accessor.Type);
        var elementSize = componentCount * GltfComponentType.GetSize(accessor.ComponentType);
        if (elementSize == 0)
        {
            return Fail("has a mesh with numbers of a kind that a model can't have");
        }

        var stride = view.ByteStride ?? elementSize;
        var isInRange = view.ByteOffset >= 0
            && view.ByteLength >= 0
            && accessor.ByteOffset >= 0
            && accessor.Count > 0
            && stride >= elementSize
            && (long)view.ByteOffset + view.ByteLength <= _data.Length
            && accessor.ByteOffset + ((accessor.Count - 1L) * stride) + elementSize <= view.ByteLength;
        if (!isInRange)
        {
            return Fail("is damaged: a mesh's data isn't all there");
        }

        elements = new GltfElements
        {
            Bytes = _data.AsSpan(view.ByteOffset, view.ByteLength)[accessor.ByteOffset..],
            Stride = stride,
            Count = accessor.Count,
            ComponentType = accessor.ComponentType,
            ComponentCount = componentCount
        };
        return true;
    }

    private static int GetComponentCount(string? type)
    {
        return type switch
        {
            "SCALAR" => 1,
            "VEC3" => 3,
            "VEC4" => 4,
            _ => 0
        };
    }

    private static int GetMirroredCorner(int corner)
    {
        var cornerOfTriangle = corner % CornersPerTriangle;
        return corner - cornerOfTriangle + (CornersPerTriangle - 1 - cornerOfTriangle);
    }

    private static bool IsVectorOfFloats(in GltfElements elements)
    {
        return elements.ComponentCount == 3 && elements.ComponentType == GltfComponentType.Float;
    }

    private static bool IsFinite(Vector3 vector)
    {
        return float.IsFinite(vector.X) && float.IsFinite(vector.Y) && float.IsFinite(vector.Z);
    }

    private bool Fail(string problem)
    {
        _problem = problem;
        return false;
    }
}
