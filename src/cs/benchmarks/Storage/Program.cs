// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Benchmarks.Storage;

const int ItemCount = 1_000_000;
const int ArrayCount = 10_000;
const int ItemsPerArray = 16;
const int EntityCount = 100_000;
const int ReplacedCount = 10_000;
const int RepeatCount = 100;

var result = Memory.Initialize(new MemoryOptions());
if (result.IsError)
{
    Log.Error("The benchmarks couldn't start: {0}"u8, result.Error);
    return 1;
}

BenchmarkRunner.Run(new ArrayAdding(1, ItemCount, isOnSharedStack: false), "Add to an array that grows"u8, ItemCount);
BenchmarkRunner.Run(new ArrayRefilling(ItemCount, hasAdder: false), "Add to an array with room"u8, ItemCount);
BenchmarkRunner.Run(new ArrayRefilling(ItemCount, hasAdder: true), "Add to an array with an adder"u8, ItemCount);
BenchmarkRunner.Run(new PlainAdding(ItemCount), "Add to plain memory"u8, ItemCount);
BenchmarkRunner.Run(new ArrayAdding(ArrayCount, ItemsPerArray, isOnSharedStack: false), "Make an array, add 16 items, destroy it"u8, ArrayCount);
BenchmarkRunner.Run(new ArrayAdding(ArrayCount, ItemsPerArray, isOnSharedStack: true), "Make one on a stack, add 16, destroy it"u8, ArrayCount);
BenchmarkRunner.Run(new ArrayReading(ItemCount, isSpan: false), "Read an array by index"u8, ItemCount);
BenchmarkRunner.Run(new ArrayReading(ItemCount, isSpan: true), "Read an array by span"u8, ItemCount);
BenchmarkRunner.Run(new EntityMaking(EntityCount, isKind: false, isWarm: false), "Make an entity and set 3 components"u8, EntityCount);
BenchmarkRunner.Run(new EntityMaking(EntityCount, isKind: true, isWarm: false), "Make an entity from a kind and set 3"u8, EntityCount);
BenchmarkRunner.Run(new EntityMaking(EntityCount, isKind: true, isWarm: true), "Make one from a kind, with room"u8, EntityCount);
BenchmarkRunner.Run(new EntityDestroying(EntityCount), "Destroy an entity, in random order"u8, EntityCount);
BenchmarkRunner.Run(new EntityReplacing(EntityCount, ReplacedCount), "Replace an entity, one of 100000"u8, ReplacedCount);
BenchmarkRunner.Run(new EntityChanging(EntityCount), "Add and remove a tag, in random order"u8, EntityCount);
BenchmarkRunner.Run(new EntityGetting(EntityCount), "Get a component, in random order"u8, EntityCount);
BenchmarkRunner.Run(new EntityLooping(EntityCount, RepeatCount), "Loop over entities"u8, EntityCount * RepeatCount);
BenchmarkRunner.Run(new PlainLooping(EntityCount, RepeatCount), "Loop over plain arrays"u8, EntityCount * RepeatCount);

Memory.Shutdown();
return 0;
