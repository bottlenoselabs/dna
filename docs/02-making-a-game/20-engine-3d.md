# DNA Engine 3D

DNA Engine's 3D part reads models and draws them. It's built on DNA Framework, in `src/cs/production/engine/Dna.Engine3D`.

The [roadmap](../01-start-here/02-roadmap.md#next) says what comes next. [planetOS](../03-working-on-dna/05-planetos.md) is the game it's made for.

## Adding it to a game

A game that uses it references its project, as planetOS does:

```xml
<ItemGroup>
  <Using Include="bottlenoselabs.Dna.Engine3D" />
  <ProjectReference Include="../../production/engine/Dna.Engine3D/Dna.Engine3D.csproj" />
</ItemGroup>
```

## Models

A `Model` is the vertices and indexes of a [cooked model](09-assets.md#raw-and-cooked), in a GPU heap of its own. x goes right, y goes up, and its front faces -z:

```csharp
var grazer = Model.ReadFromFile("models/grazer.model3d"u8);
if (grazer.IsError)
{
    return grazer.Error;
}
```

The game's own [shader and pipeline](08-gpu.md#shaders) draw it. Its arguments have the model's vertices:

```csharp
var herd = new Herd
{
    Places = places,
    Vertices = grazer.Value.Vertices
};
var arguments = commands.MemoryGpu.CreateArguments(herd);
commands.BindPipeline(pipeline);
grazer.Value.Draw(commands, arguments.GpuAddress, grazerCount);
```

In the shader, a vertex has a position, a normal and a linear color:

```slang
struct ModelVertex
{
    float3 position;
    float3 normal;
    float3 color;
};

struct Herd
{
    GpuSpan<float4> places;
    GpuSpan<ModelVertex> vertices;
};
```

- The last parameter of `Draw` is how many [instances](08-gpu.md#instances) it draws, 1 when left out.
- Draw it with `Cull = GpuCull.Back`, because the backs of its triangles aren't seen.
- It doesn't draw in a browser, which has [no indexed draws yet](08-gpu.md#where-it-runs).
- Call `Destroy` when the GPU is done with it.
