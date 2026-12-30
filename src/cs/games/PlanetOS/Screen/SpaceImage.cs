// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct SpaceImage
{
    private const int FramesInFlight = 2;
    private const int MostBodies = 64;
    private const int VerticesPerBody = 6 * 24 * 24 * 6;
    private const long BodiesOffset = 256;
    private const long FrameSize = BodiesOffset + (MostBodies * 48);
    private const float OrbitWidthOfImageHeight = 0.0027f;

    private static readonly Vector3 OrbitColor = new(0.63f, 0.7f, 0.83f);

    private GpuHeap _heap;
    private GpuRenderPipeline _bodiesPipeline;
    private ShapeBatch _orbits;
    private long _drawCount;

    public static Result<SpaceImage> Create()
    {
        var heap = GpuDevice.CreateHeap(FramesInFlight * FrameSize);
        if (heap.IsError)
        {
            return heap.Error;
        }

        var shader = GpuShader.ReadFromFile("shaders/space.shader"u8);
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
        shader.Destroy();
        if (bodiesPipeline.IsError)
        {
            heap.Value.Destroy();
            return bodiesPipeline.Error;
        }

        var orbitsOptions = new ShapeBatchOptions
        {
            ColorFormat = GpuFormat.Bgra8Srgb,
            DepthCompare = GpuCompare.Greater
        };
        var orbits = ShapeBatch.Create(orbitsOptions);
        if (orbits.IsError)
        {
            bodiesPipeline.Value.Destroy();
            heap.Value.Destroy();
            return orbits.Error;
        }

        return new SpaceImage
        {
            _heap = heap.Value,
            _bodiesPipeline = bodiesPipeline.Value,
            _orbits = orbits.Value
        };
    }

    public void Destroy()
    {
        _orbits.Destroy();
        _bodiesPipeline.Destroy();
        _heap.Destroy();
    }

    public void Draw(
        GpuCommands commands,
        World world,
        in Sky sky,
        in Camera camera,
        Vector2 imageSize)
    {
        var frameOffset = _drawCount % FramesInFlight * FrameSize;
        _drawCount++;
        var bodyCount = WriteBodies(
            world,
            sky,
            _heap.GetSpan<SpaceBody>(frameOffset + BodiesOffset, MostBodies));
        _heap.Get<Space>(frameOffset) = new Space
        {
            SpaceToScreen = GetSpaceToScreen(sky, camera, imageSize),
            SunPosition = new Vector4(-sky.HomePosition, 0),
            Bodies = _heap.GetGpuSpan<SpaceBody>(frameOffset + BodiesOffset, MostBodies)
        };
        commands.BindPipeline(_bodiesPipeline);
        commands.Draw(_heap.GpuAddressAt(frameOffset), VerticesPerBody, bodyCount);
        if (camera.OrbitOpacity > 0)
        {
            AddOrbits(
                world,
                sky,
                camera.OrbitOpacity,
                imageSize.Y * OrbitWidthOfImageHeight);
            _orbits.Draw(commands, GetSpaceToScreen(sky, camera, imageSize), imageSize);
        }
    }

    private static Matrix4x4 GetSpaceToScreen(
        in Sky sky,
        in Camera camera,
        Vector2 imageSize)
    {
        return Matrix4x4.CreateFromQuaternion(sky.SpaceToPlanet) * camera.GetPlanetToScreen(imageSize, sky);
    }

    private static int WriteBodies(
        World world,
        in Sky sky,
        Span<SpaceBody> spaceBodies)
    {
        var count = 0;
        var bodyTables = world.Query<Body, SpacePosition>().Without<Home>();
        foreach (var table in bodyTables)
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

    private void AddOrbits(
        World world,
        in Sky sky,
        float opacity,
        float width)
    {
        var orbitOptions = new ShapeOptions
        {
            BorderColor = new Vector4(OrbitColor, opacity),
            BorderWidth = width
        };
        foreach (var table in world.Query<Orbit>())
        {
            ReadOnlySpan<Orbit> orbits = table.GetSpan<Orbit>();
            var planets = table.Has<ChildOf>() ? table.GetTargets<ChildOf>() : default;
            for (var row = 0; row < orbits.Length; row++)
            {
                var center = planets.IsEmpty ? Vector3.Zero : planets[row].Get<SpacePosition>().GetAt(sky.StepFraction);
                var orbitToSpace = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(center - sky.HomePosition);
                var plane = _orbits.AddPlane(orbitToSpace);
                _orbits.AddCircle(
                    plane,
                    Vector2.Zero,
                    orbits[row].Radius,
                    orbitOptions);
            }
        }
    }
}
