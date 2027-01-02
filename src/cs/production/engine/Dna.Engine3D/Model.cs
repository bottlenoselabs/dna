// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Engine3D;

[PublicAPI]
[NotState]
[AllowCopy]
public readonly struct Model
{
    public const int LargestVertexCount = ushort.MaxValue;

    private const int CookedVersion = 1;
    private const int CookedHeaderBytes = 36;
    private const int CookedVertexBytes = 9 * sizeof(float);
    private const int CornersPerTriangle = 3;

    private readonly GpuHeap _heap;

    private Model(
        GpuHeap heap,
        int vertexCount,
        int indexCount)
    {
        _heap = heap;
        VertexCount = vertexCount;
        IndexCount = indexCount;
    }

    public bool IsAlive => _heap.IsAlive;

    public int VertexCount { get; }

    public int IndexCount { get; }

    public GpuSpan<ModelVertex> Vertices => _heap.GetGpuSpan<ModelVertex>(0, VertexCount);

    public static Result<Model> ReadFromFile(StringSpan path)
    {
        var file = Assets.Open(path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        if (block.IsEmpty || !IsCooked(block.Bytes))
        {
            Memory.Allocator.Free(block);
            return Error.Create(ErrorCode.FileDamaged, "The model '{0}' isn't one that Assetyard cooked."u8, path);
        }

        return CreateFromCooked(block);
    }

    public void Draw(
        GpuCommands commands,
        ulong arguments,
        int instanceCount = 1)
    {
        commands.DrawIndexed(
            arguments,
            _heap.GpuAddressAt(GetIndicesOffset(VertexCount)),
            IndexCount,
            GpuIndexFormat.UInt16,
            instanceCount);
    }

    public void Destroy()
    {
        _heap.Destroy();
    }

    private static Result<Model> CreateFromCooked(MemoryBlock block)
    {
        ReadOnlySpan<byte> bytes = block.Bytes;
        var vertexCount = ReadVertexCount(bytes);
        var indexCount = ReadIndexCount(bytes);
        var verticesAndIndices = bytes[CookedHeaderBytes..];
        var heap = Gpu.CreateHeap(verticesAndIndices.Length);
        if (!heap.IsError)
        {
            verticesAndIndices.CopyTo(heap.Value.GetSpan<byte>(0, verticesAndIndices.Length));
        }

        Memory.Allocator.Free(block);
        return heap.IsError ? heap.Error : new Model(heap.Value, vertexCount, indexCount);
    }

    private static bool IsCooked(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < CookedHeaderBytes || BinaryPrimitives.ReadInt32LittleEndian(bytes) != CookedVersion)
        {
            return false;
        }

        var vertexCount = ReadVertexCount(bytes);
        var indexCount = ReadIndexCount(bytes);
        var isInRange = vertexCount is >= 1 and <= LargestVertexCount
            && indexCount >= CornersPerTriangle
            && indexCount % CornersPerTriangle == 0;
        if (!isInRange)
        {
            return false;
        }

        var indicesStart = CookedHeaderBytes + GetIndicesOffset(vertexCount);
        return indicesStart + ((long)indexCount * sizeof(ushort)) == bytes.Length && HasVertices(bytes[indicesStart..], vertexCount);
    }

    private static bool HasVertices(ReadOnlySpan<byte> indices, int vertexCount)
    {
        for (var i = 0; i < indices.Length; i += sizeof(ushort))
        {
            if (BinaryPrimitives.ReadUInt16LittleEndian(indices[i..]) >= vertexCount)
            {
                return false;
            }
        }

        return true;
    }

    private static int ReadVertexCount(ReadOnlySpan<byte> bytes)
    {
        return BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
    }

    private static int ReadIndexCount(ReadOnlySpan<byte> bytes)
    {
        return BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
    }

    private static int GetIndicesOffset(int vertexCount)
    {
        return vertexCount * CookedVertexBytes;
    }
}
