// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameEntities
{
    public const int EntitiesPerPage = 16;
    public const int MaximumWorldCount = 16;
    public const int MaximumSystemCount = 256;
    public const int MaximumSingletonCount = 256;
    public const int MaximumTableCount = 256;
    public const int MaximumComponentCount = 128;
    public const int MaximumFieldCount = 512;
    public const long PollTicks = TimeSpan.TicksPerSecond / 2;

    private const int MaximumWorldTextBytes = 32 * 1024;
    private const int MaximumInspectTextBytes = 32 * 1024;
    private const int MaximumLabelBytes = 256;

    public ArrayBounded<GameWorldSummary> Worlds;
    public ArrayBounded<GameNamedItem> Systems;
    public ArrayBounded<GameNamedItem> Singletons;
    public ArrayBounded<GameNamedItem> Tables;
    public ArrayBounded<GameEntityRow> PageEntities;
    public ArrayBounded<GameInspectedComponent> InspectedComponents;
    public ArrayBounded<GameInspectedField> InspectedFields;
    public StringBounded WorldText;
    public StringBounded InspectText;
    public StringBounded Label;
    public DateTime NextPollTime;
    public int PageWorldIndex;
    public int FirstEntity;
    public int TotalEntities;
    public int SelectedWorldIndex;
    public int SelectedSlot;
    public uint SelectedGeneration;
    public int SelectedSingleton;
    public GameEntitiesSelectionKind SelectionKind;
    public bool IsMissingSelection;
    public bool IsReadingPage;
    public bool IsReadingSelection;
    public bool IsPageShown;
    public bool WasPageShown;
    public bool CanDestroySelection;
    public bool HasWorlds;
    public bool IsWaiting;
    public bool IsSelectionUntold;
    public bool IsSelectedInGame;

    public readonly bool IsAlive =>
        Worlds.IsAlive
        && Systems.IsAlive
        && Singletons.IsAlive
        && Tables.IsAlive
        && PageEntities.IsAlive
        && InspectedComponents.IsAlive
        && InspectedFields.IsAlive
        && WorldText.IsAlive
        && InspectText.IsAlive
        && Label.IsAlive;

    public static GameEntities Create()
    {
        return new GameEntities
        {
            Worlds = ArrayBounded.Create<GameWorldSummary>(Memory.Allocator, MaximumWorldCount),
            Systems = ArrayBounded.Create<GameNamedItem>(Memory.Allocator, MaximumSystemCount),
            Singletons = ArrayBounded.Create<GameNamedItem>(Memory.Allocator, MaximumSingletonCount),
            Tables = ArrayBounded.Create<GameNamedItem>(Memory.Allocator, MaximumTableCount),
            PageEntities = ArrayBounded.Create<GameEntityRow>(Memory.Allocator, EntitiesPerPage),
            InspectedComponents = ArrayBounded.Create<GameInspectedComponent>(Memory.Allocator, MaximumComponentCount),
            InspectedFields = ArrayBounded.Create<GameInspectedField>(Memory.Allocator, MaximumFieldCount),
            WorldText = StringBounded.Create(Memory.Allocator, MaximumWorldTextBytes),
            InspectText = StringBounded.Create(Memory.Allocator, MaximumInspectTextBytes),
            Label = StringBounded.Create(Memory.Allocator, MaximumLabelBytes),
            SelectedWorldIndex = -1,
            SelectedSlot = -1,
            SelectedSingleton = -1
        };
    }

    public void Destroy()
    {
        Label.Destroy();
        InspectText.Destroy();
        WorldText.Destroy();
        InspectedFields.Destroy();
        InspectedComponents.Destroy();
        PageEntities.Destroy();
        Tables.Destroy();
        Singletons.Destroy();
        Systems.Destroy();
        Worlds.Destroy();
        this = default;
    }
}
