// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

[StructLayout(LayoutKind.Sequential)]
internal struct Globe
{
    public Matrix4x4 WorldToScreen;
    public Vector4 SunDirection;
    public float FractionOfAverageDaylight;
    public int IsTemperatureShown;
    public GpuSpan<Tile> Tiles;
    public GpuSpan<float> Heights;
    public GpuSpan<Ice> Ice;
    public GpuSpan<IceOfDay> IceOfDay;
    public GpuSpan<PlantCover> Plants;
    public GpuSpan<float> Temperatures;
    public GpuSpan<Neighbors> Neighbors;
    public GpuSpan<CloudCover> Clouds;
    public GpuSpan<CloudsOfDay> CloudsOfDay;
    public GpuSpan<Vector4> Winds;
    public GpuSpan<Vector4> Grazers;
    public GpuSpan<ModelVertex> GrazerVertices;
    public float CloudDriftDays;
    public int FirstHungryGrazer;
    public int FirstHunter;
    public int FirstDot;
}
