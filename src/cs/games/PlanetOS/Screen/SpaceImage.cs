// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct SpaceImage
{
    private const int FramesInFlight = 2;
    private const int MostBodies = 64;
    private const int VerticesPerBody = 6 * 24 * 24 * 6;
    private const int VerticesPerOrbit = 192 * 6;
    private const long BodiesOffset = 256;
    private const long OrbitsOffset = BodiesOffset + (MostBodies * 48);
    private const long FrameSize = OrbitsOffset + (MostBodies * 16);

    private GpuHeap _heap;
    private GpuRenderPipeline _bodiesPipeline;
    private GpuRenderPipeline _orbitsPipeline;
    private long _drawCount;

    public static Result<SpaceImage> Create()
    {
        var heap = GpuDevice.CreateHeap(FramesInFlight * FrameSize);
        if (heap.IsError)
        {
            return heap.Error;
        }

        var shader = GpuShader.ReadFromFile("Shaders/Space.shader"u8);
        var bodiesOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "bodiesVertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Bgra8Srgb,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        var bodiesPipeline = GpuDevice.CreateRenderPipeline(bodiesOptions);
        if (bodiesPipeline.IsError)
        {
            shader.Destroy();
            heap.Value.Destroy();
            return bodiesPipeline.Error;
        }

        var orbitsOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "orbitsVertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Bgra8Srgb,
            DepthCompare = GpuCompare.Greater,
            Blend = GpuBlend.Alpha
        };
        var orbitsPipeline = GpuDevice.CreateRenderPipeline(orbitsOptions);
        shader.Destroy();
        if (orbitsPipeline.IsError)
        {
            bodiesPipeline.Value.Destroy();
            heap.Value.Destroy();
            return orbitsPipeline.Error;
        }

        return new SpaceImage
        {
            _heap = heap.Value,
            _bodiesPipeline = bodiesPipeline.Value,
            _orbitsPipeline = orbitsPipeline.Value
        };
    }

    public void Draw(
        GpuCommands commands,
        World world,
        in Sky sky,
        in Camera camera,
        Vector2 imageSize)
    {
        var orbitOpacity = camera.OrbitOpacity;
        var frameOffset = _drawCount % FramesInFlight * FrameSize;
        _drawCount++;
        var bodyCount = WriteBodies(
            world,
            sky,
            _heap.GetSpan<SpaceBody>(frameOffset + BodiesOffset, MostBodies));
        var orbitCount = WriteOrbits(
            world,
            sky,
            _heap.GetSpan<Vector4>(frameOffset + OrbitsOffset, MostBodies));
        _heap.Get<Space>(frameOffset) = new Space
        {
            SpaceToScreen = Matrix4x4.CreateFromQuaternion(sky.SpaceToPlanet) * camera.GetPlanetToScreen(imageSize, sky),
            SunPosition = new Vector4(-sky.HomePosition, 0),
            CameraPosition = new Vector4(Vector3.Transform(camera.GetPosition(sky), Quaternion.Inverse(sky.SpaceToPlanet)), 0),
            Bodies = _heap.GetGpuSpan<SpaceBody>(frameOffset + BodiesOffset, MostBodies),
            Orbits = _heap.GetGpuSpan<Vector4>(frameOffset + OrbitsOffset, MostBodies),
            OrbitOpacity = orbitOpacity
        };
        commands.BindPipeline(_bodiesPipeline);
        commands.Draw(_heap.GpuAddressAt(frameOffset), VerticesPerBody, bodyCount);
        if (orbitOpacity > 0)
        {
            commands.BindPipeline(_orbitsPipeline);
            commands.Draw(_heap.GpuAddressAt(frameOffset), VerticesPerOrbit, orbitCount);
        }
    }

    private static int WriteBodies(
        World world,
        in Sky sky,
        Span<SpaceBody> spaceBodies)
    {
        var count = 0;
        var otherBodies = world.Query<Body, SpacePosition>().Without<Home>();
        foreach (var table in otherBodies)
        {
            ReadOnlySpan<Body> bodies = table.GetSpan<Body>();
            ReadOnlySpan<SpacePosition> positions = table.GetSpan<SpacePosition>();
            for (var row = 0; row < bodies.Length && count < spaceBodies.Length; row++)
            {
                ref readonly var body = ref bodies[row];
                spaceBodies[count] = new SpaceBody
                {
                    PositionAndRadius = new Vector4(positions[row].GetAt(sky.StepFraction) - sky.HomePosition, body.Radius),
                    ColorAndKind = new Vector4(body.Color, (float)body.Kind),
                    SecondColorAndPattern = new Vector4(body.SecondColor, body.Pattern)
                };
                count++;
            }
        }

        return count;
    }

    private static int WriteOrbits(
        World world,
        in Sky sky,
        Span<Vector4> centersAndRadii)
    {
        var count = 0;
        foreach (var table in world.Query<Orbit>())
        {
            ReadOnlySpan<Orbit> orbits = table.GetSpan<Orbit>();
            var planets = table.Has<ChildOf>() ? table.GetTargets<ChildOf>() : default;
            for (var row = 0; row < orbits.Length && count < centersAndRadii.Length; row++)
            {
                var center = planets.IsEmpty ? Vector3.Zero : planets[row].Get<SpacePosition>().GetAt(sky.StepFraction);
                centersAndRadii[count] = new Vector4(center - sky.HomePosition, orbits[row].Radius);
                count++;
            }
        }

        return count;
    }
}
