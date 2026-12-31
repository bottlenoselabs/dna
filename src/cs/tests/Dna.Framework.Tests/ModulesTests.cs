// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class ModulesTests : IDisposable
{
    public void Dispose()
    {
        Modules.Shutdown();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void WhenTheModulesStartAndStop_ThenEachStartsWithoutAWindowAndAllStop()
    {
        Memory.Shutdown();

        var initialized = Modules.Initialize(new ModulesOptions());
        var isEachStarted = Modules.IsInitialized && Memory.IsInitialized && Jobs.IsInitialized && Input.IsInitialized && Audio.IsInitialized && GpuDevice.IsInitialized;
        var hasWindow = Display.IsInitialized || Display.Window.IsAlive;
        Modules.Shutdown();

        Assert.False(initialized.IsError);
        Assert.True(isEachStarted);
        Assert.False(hasWindow);
        Assert.False(Modules.IsInitialized || Memory.IsInitialized || Jobs.IsInitialized || Input.IsInitialized || Audio.IsInitialized || GpuDevice.IsInitialized);
    }

    [Fact]
    public void GivenAGameMenuAndBlockKinds_WhenTheModulesStop_ThenBothAreForgotten()
    {
        Memory.Shutdown();
        Assert.False(Modules.Initialize(new ModulesOptions()).IsError);
        Assert.SkipWhen(GpuDevice.Api == GpuApi.None, "The Ui needs a GPU.");
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        DevUi.SetBlockKind("Cells"u8, "Ground"u8);
        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen("Game"u8);
        GameUi.BeginMenu();
        GameUi.EndMenu();
        GameUi.EndScreen();
        var isKept = GameUi.Screen.Hint.IsAlive && DevUi.State.Kinds.Numbers.IsAlive;

        Modules.Shutdown();

        Assert.True(isKept);
        Assert.Equal(0u, GameUi.Screen.Id);
        Assert.Equal(0, DevUi.State.Kinds.Names.Count);
    }

    [Fact]
    public void GivenAMemoryThatIsTooSmall_WhenTheModulesStart_ThenItIsWritten()
    {
        Memory.Shutdown();
        LogMessages.Capture();
        var options = new ModulesOptions
        {
            Memory = new MemoryOptions { Size = 1 }
        };

        var initialized = Modules.Initialize(options);

        var messages = LogMessages.Messages.ToArray();
        LogMessages.Release();
        Assert.False(initialized.IsError);
        _ = Assert.Single(messages, static message => message.Contains("is less than the game needs", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAMemoryBudgetThatWentOver_WhenTheModulesStop_ThenItIsWritten()
    {
        Memory.Shutdown();
        LogMessages.Capture();
        var initialized = Modules.Initialize(new ModulesOptions());
        Memory.GpuBudget.SetMeasured(Memory.GpuBudget.Limit + 1);

        Modules.Shutdown();

        var messages = LogMessages.Messages.ToArray();
        LogMessages.Release();
        Assert.False(initialized.IsError);
        _ = Assert.Single(messages, static message => message.Contains("'GPU' went over its", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAModuleThatIsInitialized_WhenTheModulesStart_ThenTheyDoNotTakeItOver()
    {
        var initialized = Modules.Initialize(new ModulesOptions());

        Assert.True(initialized.IsError);
        Assert.Equal(ErrorCode.NotSupported, initialized.Error.Code);
        Assert.False(Modules.IsInitialized);
        Assert.True(Memory.IsInitialized);
    }

    [Fact]
    public void GivenAMemoryThatCannotStart_WhenTheModulesStart_ThenNoneIsLeftInitialized()
    {
        Memory.Shutdown();
        var options = new ModulesOptions
        {
            Memory = new MemoryOptions { MinimumSize = long.MaxValue }
        };

        var initialized = Modules.Initialize(options);

        Assert.True(initialized.IsError);
        Assert.False(Modules.IsInitialized || Memory.IsInitialized || Jobs.IsInitialized || Input.IsInitialized || Audio.IsInitialized || GpuDevice.IsInitialized);
    }

    [Fact]
    public void GivenMacOS_WhenTheModulesStart_ThenTheyLeaveCtrlCToTheGame()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "Only macOS has a signal's action to read.");
        Memory.Shutdown();
        var actionBefore = SignalledGame.GetInterruptAction();

        var initialized = Modules.Initialize(new ModulesOptions());
        var actionWhileInitialized = SignalledGame.GetInterruptAction();
        Modules.Shutdown();

        Assert.False(initialized.IsError);
        Assert.Equal(actionBefore.Handler, actionWhileInitialized.Handler);
    }
}
