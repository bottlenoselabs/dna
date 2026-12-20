// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

[AllowCopy]
internal readonly struct Grazing
{
    public ArrayFixed<int> Counts { get; private init; }

    public ArrayFixed<int> FoodOfEach { get; private init; }

    public static Grazing Create()
    {
        return new Grazing
        {
            Counts = Grazers.CreateCellNumbers(),
            FoodOfEach = Grazers.CreateCellNumbers()
        };
    }

    public void Destroy()
    {
        FoodOfEach.Destroy();
        Counts.Destroy();
    }
}
