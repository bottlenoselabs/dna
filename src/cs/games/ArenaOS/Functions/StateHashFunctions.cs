// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class StateHashFunctions
{
    public static void Add(
        GameFrame frame,
        in GameClock clock,
        World world)
    {
        if (!Game.IsRecordingOrReplaying)
        {
            return;
        }

        frame.AddToStateHash(clock.StepCount);
        AddCharacters(frame, world);
        AddEnemies(frame, world);
        AddBullets(frame, world);
        AddParts(frame, world);
    }

    private static void AddCharacters(GameFrame frame, World world)
    {
        var charactersWithGuns = CharacterFunctions.Query(world).With<Gun>();
        foreach (var table in charactersWithGuns)
        {
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            ReadOnlySpan<Velocity> velocities = table.GetSpan<Velocity>();
            ReadOnlySpan<Gun> guns = table.GetSpan<Gun>();
            frame.AddToStateHash(table.Has<Hidden>());
            frame.AddToStateHash(transforms);
            frame.AddToStateHash(velocities);
            frame.AddToStateHash(guns);
            foreach (ref readonly var character in table.GetSpan<Character>())
            {
                AddCharacter(frame, character);
            }
        }
    }

    private static void AddCharacter(GameFrame frame, in Character character)
    {
        frame.AddToStateHash(character.AimDirection);
        frame.AddToStateHash(character.StartPosition);
        frame.AddToStateHash(character.PushUnitsPerSecond);
        frame.AddToStateHash(character.RunUnitsPerSecond);
        frame.AddToStateHash(character.JumpUnitsPerSecond);
        frame.AddToStateHash(character.FullHealth);
        frame.AddToStateHash(character.Health);
        frame.AddToStateHash(character.StepsUntilBack);
        frame.AddToStateHash(character.Across);
        frame.AddToStateHash(character.GroundNormal);
    }

    private static void AddEnemies(GameFrame frame, World world)
    {
        foreach (var table in world.Query<Enemy>())
        {
            ReadOnlySpan<Enemy> enemies = table.GetSpan<Enemy>();
            frame.AddToStateHash(enemies);
        }

        foreach (var table in world.Query<Chase>())
        {
            ReadOnlySpan<Chase> chases = table.GetSpan<Chase>();
            frame.AddToStateHash(chases);
        }
    }

    private static void AddBullets(GameFrame frame, World world)
    {
        foreach (var table in BulletFunctions.Query(world))
        {
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            ReadOnlySpan<Velocity> velocities = table.GetSpan<Velocity>();
            frame.AddToStateHash(transforms);
            frame.AddToStateHash(velocities);
            foreach (ref readonly var bullet in table.GetSpan<Bullet>())
            {
                frame.AddToStateHash(bullet.Shooter.Slot);
                frame.AddToStateHash(bullet.Damage);
                frame.AddToStateHash(bullet.IsFromEnemy);
            }
        }
    }

    private static void AddParts(GameFrame frame, World world)
    {
        foreach (var table in world.Query<AnimationPart, Transform>())
        {
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            frame.AddToStateHash(transforms);
        }
    }
}
