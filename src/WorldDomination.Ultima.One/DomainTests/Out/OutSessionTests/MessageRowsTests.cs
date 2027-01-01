using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutFurnitureFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// OUT screen furniture: the four-row scrolling message area (add3, ac0a), the prompt marker and caps (a3ea, a48c)
/// and the blinking cursor (c5bc, c655). Synthetic data only.
/// </summary>
public sealed class MessageRowsTests
{
    [Fact]
    public void MessageRows_GivenRepeatedCommands_ShouldScrollEachFinishedLineUp()
    {
        // Arrange.
        var session = Start();
        string[] first = [.. session.MessageRows];

        // Act.
        session.Pass();
        string[] one = [.. session.MessageRows];
        session.Pass();
        string[] two = [.. session.MessageRows];
        session.Pass();
        session.Pass();
        string[] four = [.. session.MessageRows];

        // Assert. 16c1 ends each line; the four rows keep the newest three above an empty prompt row.
        first.ShouldBe(["", "", "", ""]);
        one.ShouldBe(["", "", OutText.PassWord, ""]);
        two.ShouldBe(["", OutText.PassWord, OutText.PassWord, ""]);
        four.ShouldBe([OutText.PassWord, OutText.PassWord, OutText.PassWord, ""]);
    }

    [Fact]
    public void MessageRows_GivenPromptAndTurnMessages_ShouldShowTheMessagesAboveTheTypedLine()
    {
        // Arrange. Z) shows its title on the command line while it waits; T) away from a counter prints a line below Transact.
        var session = Start();
        session.Interact('Z').ShouldBeTrue();

        // Act and assert. cmd_ztats ends the Ztats line (ac0a); ab39 prints DS:19d2 on row 24 with the cursor after it.
        session.MessageRows[2].ShouldBe("Ztats");
        session.MessageRows[3].ShouldBe(OutText.ContinuePrompt);
        session.CursorCell.ShouldBe((1 + OutText.ContinuePrompt.Length, 24));
        session.Interact(' ').ShouldBeTrue();
        session.CursorCell.ShouldBe((1, 24));
    }
}
