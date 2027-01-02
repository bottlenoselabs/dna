// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameEntities
{
    public const int EntitiesPerPage = 16;
    public const int MaximumComponentCount = 128;
    public const int MaximumFieldCount = 512;
    public const long PollTicks = TimeSpan.TicksPerSecond / 2;

    private const int MaximumInspectTextBytes = 32 * 1024;
    private const int MaximumLabelBytes = 256;
    private const int MaximumSearchBytes = 64;

    public GameWorldList Shown;
    public GameWorldList Reading;
    public ArrayBounded<GameEntityRow> PageEntities;
    public ArrayBounded<GameInspectedComponent> InspectedComponents;
    public ArrayBounded<GameInspectedField> InspectedFields;
    public StringBounded InspectText;
    public StringBounded Label;
    public StringBounded Search;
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
    public bool HasPage;
    public bool IsReadingPage;
    public bool IsReadingSelection;
    public bool IsPageShown;
    public bool WasPageShown;
    public bool CanDestroySelection;
    public bool HasWorlds;
    public bool IsWaiting;
    public bool IsSelectionUntold;
    public bool IsShowUntold;
    public bool IsSelectedInGame;

    public readonly bool IsAlive =>
        Shown.IsAlive
        && Reading.IsAlive
        && PageEntities.IsAlive
        && InspectedComponents.IsAlive
        && InspectedFields.IsAlive
        && InspectText.IsAlive
        && Label.IsAlive
        && Search.IsAlive;

    public static GameEntities Create()
    {
        return new GameEntities
        {
            Shown = GameWorldList.Create(),
            Reading = GameWorldList.Create(),
            PageEntities = ArrayBounded.Create<GameEntityRow>(Memory.Allocator, EntitiesPerPage),
            InspectedComponents = ArrayBounded.Create<GameInspectedComponent>(Memory.Allocator, MaximumComponentCount),
            InspectedFields = ArrayBounded.Create<GameInspectedField>(Memory.Allocator, MaximumFieldCount),
            InspectText = StringBounded.Create(Memory.Allocator, MaximumInspectTextBytes),
            Label = StringBounded.Create(Memory.Allocator, MaximumLabelBytes),
            Search = StringBounded.Create(Memory.Allocator, MaximumSearchBytes),
            SelectedWorldIndex = -1,
            SelectedSlot = -1,
            SelectedSingleton = -1
        };
    }

    public void Destroy()
    {
        Search.Destroy();
        Label.Destroy();
        InspectText.Destroy();
        InspectedFields.Destroy();
        InspectedComponents.Destroy();
        PageEntities.Destroy();
        Reading.Destroy();
        Shown.Destroy();
        this = default;
    }
}
