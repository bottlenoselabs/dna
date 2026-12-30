// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly ref struct GlobeArrays
{
    private const int MostGrazersDrawn = 16384;

    public GlobeArrays(MemoryAllocatorLinearGpu memory)
    {
        Ice = memory.CreateArray<Ice>(Grid.CellCount);
        IceOfDay = memory.CreateArray<IceOfDay>(Grid.CellCount);
        Plants = memory.CreateArray<PlantCover>(Grid.CellCount);
        Temperatures = memory.CreateArray<float>(Grid.CellCount);
        Clouds = memory.CreateArray<CloudCover>(Grid.CellCount);
        CloudsOfDay = memory.CreateArray<CloudsOfDay>(Grid.CellCount);
        Winds = memory.CreateArray<Vector4>(Grid.CellCount);
        Grazers = memory.CreateArray<Vector4>(MostGrazersDrawn);
    }

    public bool IsAlive => Ice.IsAlive
        && IceOfDay.IsAlive
        && Plants.IsAlive
        && Temperatures.IsAlive
        && Clouds.IsAlive
        && CloudsOfDay.IsAlive
        && Winds.IsAlive
        && Grazers.IsAlive;

    public GpuArray<Ice> Ice { get; }

    public GpuArray<IceOfDay> IceOfDay { get; }

    public GpuArray<PlantCover> Plants { get; }

    public GpuArray<float> Temperatures { get; }

    public GpuArray<CloudCover> Clouds { get; }

    public GpuArray<CloudsOfDay> CloudsOfDay { get; }

    public GpuArray<Vector4> Winds { get; }

    public GpuArray<Vector4> Grazers { get; }
}
