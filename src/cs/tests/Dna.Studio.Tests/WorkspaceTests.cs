// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

public sealed class WorkspaceTests
{
    [Theory]
    [InlineData(0, 0, 0, true)]
    [InlineData(int.MaxValue, 0, 0, false)]
    [InlineData(0, (int)GameRunStep.Playing, 0, false)]
    [InlineData(0, 0, (int)SoundStep.Asking, true)]
    [InlineData(0, 0, (int)SoundStep.BuildingAssetyard, false)]
    [InlineData(0, 0, (int)SoundStep.Cooking, false)]
    public void GivenAChosenGameAndWhatIsRunning_WhenAskedIfAGameCanBePlayed_ThenItSaysSo(
        int chosenGame,
        int gameStep,
        int soundStep,
        bool canPlay)
    {
        TestMemory.InitializeShared();
        var workspace = new Workspace { GameRun = GameRun.Create() };
        workspace.GameRun.ChosenGame = chosenGame;
        workspace.GameRun.Step = (GameRunStep)gameStep;
        workspace.Sound.Step = (SoundStep)soundStep;

        var isPlayable = workspace.CanPlay;

        Assert.Equal(canPlay, isPlayable);
        workspace.GameRun.Destroy();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAClosedEntitiesPanel_WhenTheGameSelectsAnEntity_ThenItOpens(bool isSelected)
    {
        TestMemory.InitializeShared();
        var workspace = Workspace.Create();
        workspace.Panels.Entities.IsOpen = false;
        workspace.GameRun.Entities.IsSelectedInGame = isSelected;

        workspace.Update();

        var isOpen = workspace.Panels.Entities.IsOpen;
        workspace.Destroy();
        Assert.Equal(isSelected, isOpen);
    }
}
