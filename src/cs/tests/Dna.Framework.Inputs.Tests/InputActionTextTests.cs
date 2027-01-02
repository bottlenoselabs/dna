// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class InputActionTextTests
{
    private const string DefaultKeys = "A / D / W / Left";
    private const string DefaultButtons = "- / - / West North / RightTrigger";

    private InputActionTable _table;

    public InputActionTextTests()
    {
        Assert.True(_table.Add(0, new InputControl(Key.A)));
        Assert.True(_table.Add(1, new InputControl(Key.D)));
        Assert.True(_table.Add(2, new InputControl(Key.W)));
        Assert.True(_table.Add(2, new InputControl(GamepadButton.West)));
        Assert.True(_table.Add(2, new InputControl(GamepadButton.North)));
        Assert.True(_table.Add(3, new InputControl(MouseButton.Left)));
        Assert.True(_table.Add(3, new InputControl(GamepadButton.RightTrigger)));
    }

    [Fact]
    public void WhenControlsAreWritten_ThenEachActionHasALine()
    {
        var text = Write();

        const string expected = """
            0 Key A
            1 Key D
            2 Key W GamepadButton West GamepadButton North
            3 MouseButton Left GamepadButton RightTrigger

            """;
        Assert.Equal(expected.ReplaceLineEndings("\n"), text);
    }

    [Fact]
    public void GivenChangedControls_WhenTheyAreWrittenAndRead_ThenTheyAreTheSame()
    {
        var read = _table;
        _ = _table.Change(2, new InputControl(Key.D));
        _ = _table.Change(2, new InputControl(GamepadButton.RightTrigger));

        InputActionText.Read(ref read, Encoding.UTF8.GetBytes(Write()));

        Assert.Equal("A / W / D / Left", InputActionTableText.Get(read, false));
        Assert.Equal("- / - / RightTrigger / West", InputActionTableText.Get(read, true));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n\n")]
    [InlineData("2")]
    [InlineData("2 Key")]
    [InlineData("2 Key Nothing")]
    [InlineData("2 Wheel Up")]
    [InlineData("2 Key Space Key")]
    [InlineData("2 Key Space Key Q Key E")]
    [InlineData("-1 Key Space")]
    [InlineData("4 Key Space")]
    [InlineData("16 Key Space")]
    [InlineData("2x Key Space")]
    [InlineData("Jump Key Space")]
    public void WhenALineCannotBeUsed_ThenTheDefaultsStay(string text)
    {
        InputActionText.Read(ref _table, Encoding.UTF8.GetBytes(text));

        Assert.Equal(DefaultKeys, InputActionTableText.Get(_table, false));
        Assert.Equal(DefaultButtons, InputActionTableText.Get(_table, true));
        Assert.True(_table.GetControl(4, false, 0).IsNone);
    }

    [Fact]
    public void GivenABadLine_WhenControlsAreRead_ThenTheOtherLinesAreUsed()
    {
        InputActionText.Read(ref _table, "0 Key Nothing\r\n2 Key Space\r\n"u8);

        Assert.Equal("A / D / Space / Left", InputActionTableText.Get(_table, false));
        Assert.Equal(DefaultButtons, InputActionTableText.Get(_table, true));
    }

    [Fact]
    public void GivenAnActionWithoutAButton_WhenOneIsRead_ThenItHasIt()
    {
        InputActionText.Read(ref _table, "0 Key A GamepadButton RightTrigger\n3 MouseButton Left"u8);

        Assert.Equal("RightTrigger / - / West North / -", InputActionTableText.Get(_table, true));
    }

    [Theory]
    [InlineData("2 Key A", "W / D / A / Left")]
    [InlineData("0 Key Nothing\n1 Key A", "D / A / W / Left")]
    [InlineData("0 Key D\n1 Key W\n2 Key A", "D / W / A / Left")]
    [InlineData("0 Key Q\n1 Key Q", "D / Q / W / Left")]
    [InlineData("0 Key Q Key W", "Q W / D / - / Left")]
    public void WhenAControlThatIsReadIsAnothersToo_ThenOnlyOneActionHasIt(string text, string controls)
    {
        InputActionText.Read(ref _table, Encoding.UTF8.GetBytes(text));

        Assert.Equal(controls, InputActionTableText.Get(_table, false));
    }

    private string Write()
    {
        var text = StringBounded.Create(Memory.Allocator, InputActionText.MostBytes);
        InputActionText.Write(_table, text);
        var written = Encoding.UTF8.GetString(text.AsUtf8());
        text.Destroy();
        return written;
    }
}
