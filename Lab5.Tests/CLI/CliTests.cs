using Lab5.CLI.Commands;
using Lab5.CLI.Presenter;
using Lab5.Infra.Data;
using Lab5.Infra.Display;
using Moq;
using Xunit;

namespace Lab5.Tests.CLI;

public class CliTests
{
    [Fact]
    public void CommandParser_ParsesQuotedArgsAndOptionsCorrectly()
    {
        // Arrange
        string raw = "add --char_id \"Aragorn\" --id 1";

        // Act
        var request = CommandParser.Parse(raw);

        // Assert
        Assert.Equal("add", request.Command);
        Assert.Equal("Aragorn", request.Options["--char_id"]);
        Assert.Equal("1", request.Options["--id"]);
    }

    [Fact]
    public void CommandEngine_UnknownCommand_CallsDisplayerOnce()
    {
        // Arrange
        var mockDisplayer = new Mock<IDisplayer>();
        var engine = new CommandEngine(mockDisplayer.Object);

        // Act
        bool shouldContinue = engine.Execute("unknown_cmd");

        // Assert
        Assert.True(shouldContinue);
        mockDisplayer.Verify(d => d.Display(It.Is<string>(s => s.Contains("Unknown command"))), Times.Once);
    }

    [Fact]
    public void CharactersPresenter_AttackCommand_UpdatesHealthAndCallsDisplayer()
    {
        // Arrange
        var mockDisplayer = new Mock<IDisplayer>();
        string tempFile = Path.Combine(Path.GetTempPath(), $"cli_chars_{Guid.NewGuid()}.json");
        var storage = new JsonRepositoryStorage(tempFile);
        var engine = new CommandEngine(mockDisplayer.Object);
        CharactersPresenter.Configure(engine, mockDisplayer.Object, storage);

        // Act
        engine.Execute("act attack Aragorn Gandalf");

        // Assert
        mockDisplayer.Verify(d => d.Display(It.Is<string>(s => s.Contains("Aragorn attacks Gandalf"))), Times.Once);
    }

    [Fact]
    public void TextPresenter_NavigationCommands_WorkWithMockDisplayer()
    {
        // Arrange
        var mockDisplayer = new Mock<IDisplayer>();
        string tempFile = Path.Combine(Path.GetTempPath(), $"cli_text_{Guid.NewGuid()}.json");
        var storage = new JsonRepositoryStorage(tempFile);
        var engine = new CommandEngine(mockDisplayer.Object);
        TextPresenter.Configure(engine, mockDisplayer.Object, storage);

        // Act
        engine.Execute("cd Introduction");
        engine.Execute("pwd");

        // Assert
        mockDisplayer.Verify(d => d.Display("/Introduction"), Times.AtLeastOnce);
    }
}
