// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

[AllowCopy]
internal readonly struct Cells
{
    public EntityQuery Query { get; private init; }

    public EntityTable Table { get; private init; }

    public ReadOnlySpan<Ground> Ground => Table.GetSpan<Ground>();

    public ReadOnlySpan<Neighbors> Neighbors => Table.GetSpan<Neighbors>();

    public static Cells Create(World world, uint seed)
    {
        var heights = ArrayFrozen.Create<float>(Memory.Allocator, Grid.CellCount);
        var centers = ArrayFrozen.Create<Vector3>(Memory.Allocator, Grid.CellCount);
        Terrain.Fill(heights, seed);
        var kind = default(EntityKind)
            .With<Ground>()
            .With<Neighbors>()
            .With<WindPlace>()
            .With<AirMotion>()
            .With<AirFlow>()
            .With<Moisture>()
            .With<Wetness>()
            .With<CloudCover>()
            .With<CloudsOfDay>()
            .With<SeaLevelTemperature>()
            .With<SeaLevelTemperatureOfDay>()
            .With<Ice>()
            .With<IceOfDay>()
            .With<LayerTemperatures>()
            .With<PlantCover>()
            .With<PlantCarbon>()
            .With<Grazing>();
        var totalArea = 0f;
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            totalArea += Grid.GetArea(cell);
            centers[cell] = Grid.GetCenter(cell);
        }

        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            var ground = new Ground
            {
                Height = heights[cell],
                Share = Grid.GetArea(cell) / totalArea,
                Center = centers[cell]
            };
            var neighbors = Grid.GetNeighbors(cell);
            var place = WindPlace.Create(centers.AsSpan(), cell, neighbors);
            Add(
                world,
                kind,
                ground,
                neighbors,
                place);
        }

        heights.Destroy();
        centers.Destroy();
        world.KeepEntities<Ground>();
        var query = world.Query<Ground>();
        var cells = default(Cells);
        foreach (var table in query)
        {
            cells = new Cells
            {
                Query = query,
                Table = table
            };
        }

        return cells;
    }

    private static void Add(
        World world,
        in EntityKind kind,
        in Ground ground,
        in Neighbors neighbors,
        in WindPlace place)
    {
        var seaLevelTemperature = Climate.GetFirstSeaLevelTemperature(ground.Center);
        var temperature = Climate.GetTemperature(seaLevelTemperature, ground.Height);
        var moisture = Air.GetFirstMoisture(temperature);
        var cloudCover = Clouds.GetCover(moisture, Air.GetCapacity(temperature));
        var ice = Climate.GetIce(seaLevelTemperature, ground.Height);
        var layers = Climate.GetFirstLayerTemperatures(seaLevelTemperature, ground.Height, moisture);
        var moistureOfSteps = new Moisture
        {
            OfEvenSteps = moisture,
            OfOddSteps = moisture
        };
        var seaLevelTemperatureOfSteps = new SeaLevelTemperature
        {
            OfEvenSteps = seaLevelTemperature,
            OfOddSteps = seaLevelTemperature
        };
        _ = world.CreateEntity(kind)
            .Set(ground)
            .Set(neighbors)
            .Set(place)
            .Set(moistureOfSteps)
            .Set(new CloudCover { Value = cloudCover })
            .Set(new CloudsOfDay { Value = cloudCover })
            .Set(seaLevelTemperatureOfSteps)
            .Set(new SeaLevelTemperatureOfDay { Value = seaLevelTemperature })
            .Set(new Ice { Value = ice })
            .Set(new IceOfDay { Value = ice })
            .Set(layers);
    }
}
