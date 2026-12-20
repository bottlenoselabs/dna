// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Crowding : ISystem
{
    private const int ColumnCount = 19;
    private const int RowCount = 3;
    private const float UnitsBetweenColumns = 60;
    private const float UnitsBetweenRows = 56;
    private const float LowestRow = 120;
    private const int PatrolStepsBetweenCharacters = 23;

    private readonly EntityQuery _characters;
    private readonly EntityQuery _crowd;
    private readonly GpuTexture _picture;
    private int _madeCount;

    public Crowding(World world, GpuTexture picture)
    {
        _characters = CharacterFunctions.Query(world);
        _crowd = CharacterFunctions.Query(world).With<InCrowd>();
        _picture = picture;
        _madeCount = 0;
    }

    public void Run(World world)
    {
        if (!world.Get<Crowd>().IsOn)
        {
            foreach (var table in _crowd)
            {
                var entities = table.GetEntities();
                for (var row = 0; row < entities.Length; row++)
                {
                    entities[row].Destroy();
                }
            }

            return;
        }

        var missingCount = CharacterFunctions.CountInACrowd - _characters.Count;
        for (var i = 0; i < missingCount; i++)
        {
            var column = _madeCount % ColumnCount;
            var row = _madeCount / ColumnCount % RowCount;
            var columnsFromMiddle = column - (ColumnCount / 2);
            var position = new Vector2(columnsFromMiddle * UnitsBetweenColumns, LowestRow + (row * UnitsBetweenRows));
            var character = CharacterFunctions.CreateTarget(
                world,
                _picture,
                position,
                _madeCount * PatrolStepsBetweenCharacters);
            _ = character.Add<InCrowd>();
            _madeCount++;
        }
    }

    public readonly void Destroy()
    {
    }
}
