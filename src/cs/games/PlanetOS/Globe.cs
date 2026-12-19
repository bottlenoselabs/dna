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
    public ulong Tiles;
    public ulong Heights;
    public ulong Ice;
    public ulong IceOfDay;
    public ulong Plants;
    public ulong Temperatures;
    public ulong Neighbors;
    public ulong Clouds;
    public ulong CloudsOfDay;
    public ulong Winds;
    public ulong Grazers;
    public float CloudDriftDays;
    public int FirstHungryGrazer;
    public int FirstHunter;
}
