// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class ModelReaderTests
{
    private const string Node = "{\"mesh\": 0}";
    private const string Attributes = "\"NORMAL\": 1";
    private const string LastAccessor = "{\"bufferView\": 2, \"componentType\": 5123, \"count\": 3, \"type\": \"SCALAR\"}";
    private const string LastView = "{\"buffer\": 0, \"byteOffset\": 72, \"byteLength\": 6}";

    [Fact]
    public void WhenAModelIsRead_ThenItsFrontIsTurnedFromPlusZToMinusZ()
    {
        var model = Read(GlbWriter.Triangle, GlbWriter.TriangleData);

        Assert.Equal([new Vector3(-1, 2, -3), new Vector3(-4, 5, -6), new Vector3(-7, 8, -10)], model.Vertices.Select(vertex => vertex.Position));
        Assert.Equal([new Vector3(0, 0, -1), new Vector3(0, 1, 0), new Vector3(-1, 0, 0)], model.Vertices.Select(vertex => vertex.Normal));
        Assert.All(model.Vertices, vertex => Assert.Equal(new Vector3(0.5f, 0.25f, 1), vertex.Color));
        Assert.Equal([0, 1, 2], model.Indices);
    }

    [Theory]
    [InlineData("\"translation\": [10, 20, 30], \"rotation\": [0, 0, 0.70710677, 0.70710677], \"scale\": [2, 3, 4]")]
    [InlineData("\"matrix\": [0, 2, 0, 0, -3, 0, 0, 0, 0, 0, 4, 0, 10, 20, 30, 1]")]
    public void GivenAnObjectWithAPlace_WhenAModelIsRead_ThenItIsScaledThenRotatedThenMoved(string place)
    {
        var json = Replace(Node, $"{{\"mesh\": 0, {place}}}");

        var model = Read(json, GlbWriter.TriangleData);

        AssertNear(new Vector3(-4, 22, -42), model.Vertices[0].Position);
        AssertNear(new Vector3(0, 0, -1), model.Vertices[0].Normal);
        AssertNear(new Vector3(1, 0, 0), model.Vertices[1].Normal);
        AssertNear(new Vector3(0, 1, 0), model.Vertices[2].Normal);
    }

    [Fact]
    public void GivenAnObjectInAnother_WhenAModelIsRead_ThenItMovesWithTheOther()
    {
        var json = Replace(Node, "{\"children\": [1], \"scale\": [2, 2, 2], \"translation\": [100, 0, 0]}, {\"mesh\": 0, \"translation\": [10, 0, 0]}");

        var model = Read(json, GlbWriter.TriangleData);

        Assert.Equal(new Vector3(-122, 4, -6), model.Vertices[0].Position);
    }

    [Fact]
    public void GivenAnUnevenScale_WhenAModelIsRead_ThenItsNormalsStayAtARightAngleToItsSurface()
    {
        var data = GlbWriter.CreateData(
            [1, 0, 0, 0, 1, 0, 1, 0, 1],
            [1, 1, 0, 1, 1, 0, 1, 1, 0],
            [0, 1, 2, 0]);
        var json = Replace(Node, "{\"mesh\": 0, \"scale\": [4, 1, 1]}");

        var model = Read(json, data);

        var alongSurface = model.Vertices[1].Position - model.Vertices[0].Position;
        Assert.Equal(0, Vector3.Dot(alongSurface, model.Vertices[0].Normal), 1e-5f);
        Assert.Equal(1, model.Vertices[0].Normal.Length(), 1e-5f);
    }

    [Fact]
    public void GivenAMirroredObject_WhenAModelIsRead_ThenItsTrianglesGoTheOtherWayAround()
    {
        var json = Replace(Node, "{\"mesh\": 0, \"scale\": [-1, 1, 1]}");

        var model = Read(json, GlbWriter.TriangleData);

        Assert.Equal([new Vector3(7, 8, -10), new Vector3(4, 5, -6), new Vector3(1, 2, -3)], GetCorners(model));
    }

    [Fact]
    public void GivenAMirroredMeshWithoutIndexes_WhenAModelIsRead_ThenItsTrianglesGoTheOtherWayAround()
    {
        var json = Replace(Node, "{\"mesh\": 0, \"scale\": [-1, 1, 1]}").Replace("\"indices\": 2, ", string.Empty, StringComparison.Ordinal);

        var model = Read(json, GlbWriter.TriangleData);

        Assert.Equal([new Vector3(7, 8, -10), new Vector3(4, 5, -6), new Vector3(1, 2, -3)], GetCorners(model));
    }

    [Fact]
    public void GivenTwoObjects_WhenAModelIsRead_ThenTheyAreOneMesh()
    {
        var json = Replace("[{\"nodes\": [0]}]", "[{\"nodes\": [0, 1]}]").Replace(Node, $"{Node}, {{\"mesh\": 0, \"translation\": [0, 10, 0]}}", StringComparison.Ordinal);

        var model = Read(json, GlbWriter.TriangleData);

        Assert.Equal([0, 1, 2, 3, 4, 5], model.Indices);
        Assert.Equal([2, 5, 8, 12, 15, 18], model.Vertices.Select(vertex => vertex.Position.Y));
    }

    [Fact]
    public void GivenAnObjectOutsideTheScene_WhenAModelIsRead_ThenItIsLeftOut()
    {
        var json = Replace(Node, $"{Node}, {Node}");

        var model = Read(json, GlbWriter.TriangleData);

        Assert.Equal(3, model.Vertices.Length);
    }

    [Fact]
    public void GivenTwoScenes_WhenAModelIsRead_ThenItIsTheOneThatTheFileNames()
    {
        var json = Replace("\"scene\": 0", "\"scene\": 1")
            .Replace("[{\"nodes\": [0]}]", "[{\"nodes\": [0]}, {\"nodes\": [1]}]", StringComparison.Ordinal)
            .Replace(Node, $"{Node}, {{\"mesh\": 0, \"translation\": [0, 10, 0]}}", StringComparison.Ordinal);

        var model = Read(json, GlbWriter.TriangleData);

        Assert.Equal([12, 15, 18], model.Vertices.Select(vertex => vertex.Position.Y));
    }

    [Fact]
    public void GivenAMeshWithoutAMaterial_WhenAModelIsRead_ThenItIsWhite()
    {
        var model = Read(Replace(", \"material\": 0", string.Empty), GlbWriter.TriangleData);

        Assert.All(model.Vertices, vertex => Assert.Equal(Vector3.One, vertex.Color));
    }

    [Theory]
    [InlineData(5121, "VEC4", new byte[] { 255, 51, 0, 9, 0, 0, 0, 0, 0, 0, 0, 0 })]
    [InlineData(5123, "VEC4", new byte[] { 255, 255, 51, 51, 0, 0, 9, 9, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 })]
    [InlineData(5126, "VEC3", new byte[] { 0, 0, 128, 63, 205, 204, 76, 62, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 })]
    public void GivenVertexColors_WhenAModelIsRead_ThenTheyMultiplyTheMaterialsColor(
        int componentType,
        string type,
        byte[] colors)
    {
        var json = AddColors(
            componentType,
            type,
            3,
            colors.Length);

        var model = Read(json, [.. GlbWriter.TriangleData, .. colors]);

        Assert.Equal(0.5f, model.Vertices[0].Color.X);
        Assert.Equal(0.05f, model.Vertices[0].Color.Y, 1e-6f);
        Assert.Equal(0, model.Vertices[0].Color.Z);
        Assert.Equal(Vector3.Zero, model.Vertices[1].Color);
    }

    [Theory]
    [InlineData(5126, "VEC3", 2, "don't match")]
    [InlineData(5125, "VEC3", 3, "don't match")]
    [InlineData(5126, "SCALAR", 3, "don't match")]
    [InlineData(5126, "VEC3", 3, "has a vertex with")]
    public void GivenVertexColorsThatAreNotOnes_WhenAModelIsRead_ThenTheProblemSaysSo(
        int componentType,
        string type,
        int count,
        string problem)
    {
        var colors = new byte[36];
        Array.Fill(colors, byte.MaxValue);
        var json = AddColors(
            componentType,
            type,
            count,
            colors.Length);

        AssertProblem(problem, json, [.. GlbWriter.TriangleData, .. colors]);
    }

    [Theory]
    [InlineData(5121, 3, new byte[] { 2, 0, 1, 0 })]
    [InlineData(5123, 6, new byte[] { 2, 0, 0, 0, 1, 0, 0, 0 })]
    [InlineData(5125, 12, new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0 })]
    public void GivenIndexesOfAnySize_WhenAModelIsRead_ThenTheyAreTheSame(
        int componentType,
        int size,
        byte[] indices)
    {
        var json = Replace("\"componentType\": 5123", $"\"componentType\": {componentType}").Replace("\"byteLength\": 6", $"\"byteLength\": {size}", StringComparison.Ordinal);

        var model = Read(json, [.. GlbWriter.TriangleData.AsSpan(0, 72), .. indices]);

        Assert.Equal([new Vector3(-7, 8, -10), new Vector3(-1, 2, -3), new Vector3(-4, 5, -6)], GetCorners(model));
    }

    [Fact]
    public void GivenPositionsAndNormalsInTurns_WhenAModelIsRead_ThenEachIsFound()
    {
        float[] vertices = [1, 2, 3, 0, 1, 0, 4, 5, 6, 0, 1, 0, 7, 8, 10, 0, 1, 0];
        var json = Replace("\"byteOffset\": 0, \"byteLength\": 36", "\"byteOffset\": 0, \"byteLength\": 72, \"byteStride\": 24")
            .Replace("{\"bufferView\": 1,", "{\"bufferView\": 0, \"byteOffset\": 12,", StringComparison.Ordinal);

        var model = Read(json, [.. MemoryMarshal.AsBytes(vertices.AsSpan()), 0, 0, 1, 0, 2, 0, 0, 0]);

        Assert.Equal([new Vector3(-1, 2, -3), new Vector3(-4, 5, -6), new Vector3(-7, 8, -10)], model.Vertices.Select(vertex => vertex.Position));
        Assert.All(model.Vertices, vertex => Assert.Equal(Vector3.UnitY, vertex.Normal));
    }

    [Fact]
    public void GivenAMaterialThatShines_WhenAModelIsRead_ThenItKeepsItsColor()
    {
        var json = Replace("\"scene\": 0", "\"extensionsUsed\": [\"KHR_materials_specular\", \"KHR_materials_ior\"]")
            .Replace("{\"pbr", "{\"emissiveFactor\": [0, 0, 0], \"pbr", StringComparison.Ordinal);

        var model = Read(json, GlbWriter.TriangleData);

        Assert.Equal(new Vector3(0.5f, 0.25f, 1), model.Vertices[0].Color);
    }

    [Fact]
    public void GivenVerticesThatNoTriangleUses_WhenAModelIsRead_ThenTheyAreLeftOut()
    {
        byte[] indices = [2, 0, 0, 0, 2, 0, 0, 0];

        var model = Read(GlbWriter.Triangle, [.. GlbWriter.TriangleData.AsSpan(0, 72), .. indices]);

        Assert.Equal([new Vector3(-7, 8, -10), new Vector3(-1, 2, -3)], model.Vertices.Select(vertex => vertex.Position));
        Assert.Equal([0, 1, 0], model.Indices);
    }

    [Fact]
    public void GivenTheMostTriangles_WhenAModelIsRead_ThenItHasThemAll()
    {
        var model = Read(CreateTriangles(ModelReader.LargestTriangleCount, out var data), data);

        Assert.Equal(ModelReader.LargestTriangleCount * 3, model.Indices.Length);
    }

    [Fact]
    public void GivenOneTriangleTooMany_WhenAModelIsRead_ThenTheProblemSaysTheMost()
    {
        var json = CreateTriangles(ModelReader.LargestTriangleCount + 1, out var data);

        AssertProblem("has more than 262140 triangles", json, data);
    }

    [Fact]
    public void GivenTwoObjectsWithTooManyTrianglesTogether_WhenAModelIsRead_ThenTheProblemSaysTheMost()
    {
        var json = CreateTriangles(ModelReader.LargestTriangleCount, out var data)
            .Replace("[{\"nodes\": [0]}]", "[{\"nodes\": [0, 1]}]", StringComparison.Ordinal)
            .Replace(Node, $"{Node}, {Node}", StringComparison.Ordinal);

        AssertProblem("has more than 262140 triangles", json, data);
    }

    [Fact]
    public void GivenTheMostVertices_WhenAModelIsRead_ThenItHasThemAll()
    {
        var model = Read(CreatePoints(ModelReader.LargestVertexCount, out var data), data);

        Assert.Equal(ModelReader.LargestVertexCount, model.Vertices.Length);
        Assert.Equal(ModelReader.LargestVertexCount - 1, model.Indices[^1]);
    }

    [Fact]
    public void GivenOneVertexTooMany_WhenAModelIsRead_ThenTheProblemSaysTheMost()
    {
        const int VertexCount = ModelReader.LargestVertexCount + 1;
        int[] indices = [.. Enumerable.Range(0, VertexCount), 0, 0];
        var size = indices.Length * sizeof(int);
        var json = CreatePoints(VertexCount, out var vertices)
            .Replace("\"material\": 0", "\"indices\": 2", StringComparison.Ordinal)
            .Replace("5123, \"count\": 3", string.Create(CultureInfo.InvariantCulture, $"5125, \"count\": {indices.Length}"), StringComparison.Ordinal)
            .Replace("\"byteOffset\": 72, \"byteLength\": 6", string.Create(CultureInfo.InvariantCulture, $"\"byteOffset\": {vertices.Length}, \"byteLength\": {size}"), StringComparison.Ordinal);

        AssertProblem("has more than 65535 vertices", json, [.. vertices, .. MemoryMarshal.AsBytes(indices.AsSpan())]);
    }

    [Theory]
    [InlineData("\"scene\": 0", "\"extensionsRequired\": [\"KHR_draco_mesh_compression\"]", "uses glTF's extension KHR_draco_mesh_compression")]
    [InlineData("\"scene\": 0", "\"extensionsUsed\": [\"KHR_materials_ior\", \"KHR_materials_transmission\"]", "uses glTF's extension KHR_materials_transmission")]
    [InlineData("\"scene\": 0", "\"extensionsUsed\": [\"EXT_mesh_gpu_instancing\"]", "uses glTF's extension EXT_mesh_gpu_instancing")]
    [InlineData("{\"pbr", "{\"emissiveFactor\": [0, 0.5, 0], \"pbr", "has a material that glows")]
    [InlineData("\"NORMAL\": 1", "\"NORMAL\": 1, \"COLOR_0\": 1, \"COLOR_1\": 1", "has more than one set of vertex colors")]
    [InlineData("\"scene\": 0", "\"textures\": [{}]", "has an image")]
    [InlineData("\"scene\": 0", "\"skins\": [{}]", "has a skeleton")]
    [InlineData("\"scene\": 0", "\"animations\": [{}]", "has an animation")]
    [InlineData("\"indices\": 2", "\"indices\": 2, \"targets\": [{}]", "has shape keys")]
    [InlineData("\"indices\": 2", "\"indices\": 2, \"mode\": 1", "has points, lines or strips")]
    [InlineData("{\"pbr", "{\"alphaMode\": \"BLEND\", \"pbr", "has a see-through material")]
    [InlineData(", \"NORMAL\": 1", "", "has a mesh without normals")]
    [InlineData("\"POSITION\": 0, ", "", "has a mesh without positions")]
    [InlineData("\"type\": \"SCALAR\"", "\"type\": \"SCALAR\", \"sparse\": {}", "has sparse data")]
    [InlineData("[{\"byteLength\": 80}, ", "[{\"uri\": \"cow.bin\"}, ", "keeps its data in another file")]
    [InlineData("\"buffer\": 0, \"byteOffset\": 72", "\"buffer\": 1, \"byteOffset\": 72", "keeps its data in another file")]
    public void GivenWhatAModelCannotHave_WhenItIsRead_ThenTheProblemNamesIt(
        string before,
        string after,
        string problem)
    {
        AssertProblem(problem, Replace(before, after), GlbWriter.TriangleData);
    }

    [Theory]
    [InlineData("\"scene\": 0", "\"scene\": 1", "has no scene")]
    [InlineData("[{\"nodes\": [0]}]", "[{}]", "has no triangles")]
    [InlineData("[{\"nodes\": [0]}]", "[{\"nodes\": [-1]}]", "isn't there")]
    [InlineData("[{\"nodes\": [0]}]", "[{\"nodes\": [0, 0]}]", "in two places")]
    [InlineData(Node, "{\"mesh\": 0, \"children\": [0]}", "in two places")]
    [InlineData(Node, "{\"mesh\": 0, \"children\": [1]}", "isn't there")]
    [InlineData(Node, "{\"mesh\": 1}", "isn't there")]
    [InlineData(Node, "null", "isn't there")]
    [InlineData(Node, "{\"mesh\": 0, \"matrix\": [1, 2, 3]}", "an object's place")]
    [InlineData(Node, "{\"mesh\": 0, \"translation\": [1]}", "an object's place")]
    [InlineData(Node, "{\"mesh\": 0, \"rotation\": [1]}", "an object's place")]
    [InlineData(Node, "{\"mesh\": 0, \"scale\": [1]}", "an object's place")]
    [InlineData(Node, "{\"mesh\": 0, \"scale\": [1, 0, 1]}", "a scale of 0")]
    [InlineData("\"material\": 0", "\"material\": 1", "isn't there")]
    [InlineData("[0.5, 0.25, 1, 1]", "[0.5]", "a material's color")]
    [InlineData("\"indices\": 2", "\"indices\": 3", "isn't there")]
    [InlineData("\"indices\": 2", "\"indices\": 0", "aren't whole numbers")]
    [InlineData("\"POSITION\": 0", "\"POSITION\": 2", "don't match")]
    [InlineData("\"NORMAL\": 1", "\"NORMAL\": 2", "don't match")]
    [InlineData("\"NORMAL\": 1", "\"NORMAL\": 1, \"COLOR_0\": 2", "don't match")]
    [InlineData("1, \"componentType\": 5126, \"count\": 3", "1, \"componentType\": 5126, \"count\": 2", "don't match")]
    [InlineData("5123, \"count\": 3", "5123, \"count\": 2", "isn't whole")]
    [InlineData("5123, \"count\": 3", "5123, \"count\": 4", "isn't all there")]
    [InlineData("5123, \"count\": 3", "5123, \"count\": 0", "isn't all there")]
    [InlineData("5123, \"count\": 3", "5123, \"byteOffset\": 2, \"count\": 3", "isn't all there")]
    [InlineData("5123, \"count\": 3", "5126, \"count\": 1", "aren't whole numbers")]
    [InlineData("5123, \"count\": 3, \"type\": \"SCALAR\"", "5123, \"count\": 1, \"type\": \"VEC3\"", "aren't whole numbers")]
    [InlineData("5123, \"count\": 3", "5123, \"count\": 2147483647", "isn't all there")]
    [InlineData("5123, \"count\": 3", "5123, \"byteOffset\": -2, \"count\": 3", "isn't all there")]
    [InlineData("5123, \"count\": 3", "5122, \"count\": 3", "numbers of a kind")]
    [InlineData("\"byteOffset\": 72", "\"byteOffset\": 76", "isn't all there")]
    [InlineData("\"byteOffset\": 72", "\"byteOffset\": -6", "isn't all there")]
    [InlineData("\"byteOffset\": 72", "\"byteOffset\": 2147483647", "isn't all there")]
    [InlineData("\"byteLength\": 6", "\"byteLength\": 6, \"byteStride\": 1", "isn't all there")]
    [InlineData("\"byteLength\": 6", "\"byteLength\": -6", "isn't all there")]
    [InlineData("\"bufferView\": 2", "\"bufferView\": 3", "isn't there")]
    [InlineData("{\"primitives\": [{", "{\"primitives\": [null, {", "isn't there")]
    [InlineData("\"scene\": 0", "\"scene\": \"0\"", "isn't glTF")]
    [InlineData("\"scene\": 0", "\"scene\"", "isn't glTF")]
    public void GivenADamagedFile_WhenItIsRead_ThenTheProblemSaysWhat(
        string before,
        string after,
        string problem)
    {
        AssertProblem(problem, Replace(before, after), GlbWriter.TriangleData);
    }

    [Theory]
    [InlineData(float.NaN, 1, 2)]
    [InlineData(1, 0, 2)]
    [InlineData(1, 1, 3)]
    public void GivenAVertexThatIsNotOne_WhenItIsRead_ThenTheReadFails(
        float position,
        float normal,
        ushort index)
    {
        var data = GlbWriter.CreateData(
            [position, 2, 3, 4, 5, 6, 7, 8, 10],
            [normal, 0, 0, 1, 0, 0, 1, 0, 0],
            [0, 1, index, 0]);

        AssertProblem(index == 3 ? "has a vertex that isn't there" : "has a vertex with", GlbWriter.Triangle, data);
    }

    [Theory]
    [InlineData("null", "has nothing in it")]
    [InlineData("{}", "has no scene")]
    public void GivenJsonWithoutAModel_WhenItIsRead_ThenTheProblemSaysSo(string json, string problem)
    {
        AssertProblem(problem, json, []);
    }

    [Fact]
    public void WhenAFileThatEndsEarlyIsRead_ThenTheProblemIsThatItIsCutShort()
    {
        var glb = GlbWriter.Write(GlbWriter.Triangle, GlbWriter.TriangleData);
        for (var length = 4; length < glb.Length; length++)
        {
            Assert.False(ModelReader.TryRead(glb.AsSpan(0, length), out _, out var problem));
            Assert.Equal("is cut short or damaged", problem);
        }
    }

    [Theory]
    [InlineData(81)]
    [InlineData(uint.MaxValue)]
    public void GivenAChunkThatIsLongerThanItsFile_WhenItIsRead_ThenTheProblemIsThatItIsCutShort(uint length)
    {
        var glb = GlbWriter.Write(GlbWriter.Triangle, GlbWriter.TriangleData);
        BitConverter.GetBytes(length).CopyTo(glb, glb.Length - GlbWriter.TriangleData.Length - 8);

        Assert.False(ModelReader.TryRead(glb, out _, out var problem));

        Assert.Equal("is cut short or damaged", problem);
    }

    [Fact]
    public void GivenAFileThatSaysItIsShorterThanItsHeader_WhenItIsRead_ThenTheProblemIsThatItIsCutShort()
    {
        var glb = GlbWriter.Write(GlbWriter.Triangle, GlbWriter.TriangleData);
        BitConverter.GetBytes(4).CopyTo(glb, 8);

        Assert.False(ModelReader.TryRead(glb, out _, out var problem));

        Assert.Equal("is cut short or damaged", problem);
    }

    [Theory]
    [InlineData("TEXT", "BIN\0")]
    [InlineData("JSON", "TEXT")]
    public void GivenAChunkOfAnotherKind_WhenAFileIsRead_ThenTheProblemSaysSo(string first, string second)
    {
        var glb = GlbWriter.Write(2, (first, "{}"u8.ToArray()), (second, []));

        Assert.False(ModelReader.TryRead(glb, out _, out var problem));

        Assert.Equal("is cut short or damaged", problem);
    }

    [Fact]
    public void GivenAFileWithoutData_WhenItIsRead_ThenTheProblemIsInItsJson()
    {
        var glb = GlbWriter.Write(2, ("JSON", "{}"u8.ToArray()));

        Assert.False(ModelReader.TryRead(glb, out _, out var problem));

        Assert.Equal("has no scene", problem);
    }

    [Fact]
    public void WhenAFileThatIsNotAModelIsRead_ThenTheProblemSaysSo()
    {
        Assert.False(ModelReader.TryRead("{\"asset\": {}}"u8, out _, out var problem));

        Assert.Equal("isn't a .glb file", problem);
    }

    [Fact]
    public void GivenAnotherVersionOfGltf_WhenAModelIsRead_ThenTheProblemSaysWhich()
    {
        Assert.False(ModelReader.TryRead(GlbWriter.Write(1), out _, out var problem));

        Assert.Equal("has version 1 of glTF: export it with version 2", problem);
    }

    private static string AddColors(
        int componentType,
        string type,
        int count,
        int size)
    {
        return Replace(Attributes, $"{Attributes}, \"COLOR_0\": 3")
            .Replace(LastAccessor, $"{LastAccessor}, {{\"bufferView\": 3, \"componentType\": {componentType}, \"count\": {count}, \"type\": \"{type}\"}}", StringComparison.Ordinal)
            .Replace(LastView, $"{LastView}, {{\"buffer\": 0, \"byteOffset\": 80, \"byteLength\": {size}}}", StringComparison.Ordinal);
    }

    private static string CreateTriangles(int triangleCount, out byte[] data)
    {
        var indices = new byte[triangleCount * 3];
        data = [.. GlbWriter.TriangleData.AsSpan(0, 72), .. indices];
        return Replace("5123, \"count\": 3", string.Create(CultureInfo.InvariantCulture, $"5121, \"count\": {indices.Length}"))
            .Replace("\"byteLength\": 6", string.Create(CultureInfo.InvariantCulture, $"\"byteLength\": {indices.Length}"), StringComparison.Ordinal);
    }

    private static string CreatePoints(int vertexCount, out byte[] data)
    {
        var size = vertexCount * 12;
        var positions = new float[vertexCount * 3];
        var normals = new float[vertexCount * 3];
        Array.Fill(normals, 1);
        data = GlbWriter.CreateData(positions, normals, []);
        var json = new StringBuilder(Replace("\"indices\": 2, ", string.Empty));
        _ = json.Replace("5126, \"count\": 3", string.Create(CultureInfo.InvariantCulture, $"5126, \"count\": {vertexCount}"));
        _ = json.Replace("\"byteOffset\": 36", string.Create(CultureInfo.InvariantCulture, $"\"byteOffset\": {size}"));
        _ = json.Replace("\"byteLength\": 36", string.Create(CultureInfo.InvariantCulture, $"\"byteLength\": {size}"));
        return json.ToString();
    }

    private static string Replace(string before, string after)
    {
        Assert.Contains(before, GlbWriter.Triangle, StringComparison.Ordinal);
        return GlbWriter.Triangle.Replace(before, after, StringComparison.Ordinal);
    }

    private static RawModel Read(string json, byte[] data)
    {
        var isRead = ModelReader.TryRead(GlbWriter.Write(json, data), out var model, out var problem);
        Assert.True(isRead, problem);
        return model;
    }

    private static IEnumerable<Vector3> GetCorners(RawModel model)
    {
        return model.Indices.Select(index => model.Vertices[index].Position);
    }

    private static void AssertProblem(
        string expected,
        string json,
        byte[] data)
    {
        Assert.False(ModelReader.TryRead(GlbWriter.Write(json, data), out _, out var problem));
        Assert.Contains(expected, problem, StringComparison.Ordinal);
    }

    private static void AssertNear(Vector3 expected, Vector3 actual)
    {
        Assert.True(Vector3.Distance(expected, actual) < 1e-4f, $"{actual} isn't near {expected}.");
    }
}
