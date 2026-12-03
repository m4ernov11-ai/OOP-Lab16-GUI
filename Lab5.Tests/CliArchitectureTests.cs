using Lab5.CLI.Architecture;
using Xunit;

namespace Lab5.Tests;

public class CliArchitectureTests
{
    [Fact]
    public void ArgParser_ParsesCommandPositionalArgsAndOptions()
    {
        var parsed = ArgParser.ParseArgs("inspect \"Arthur\" --format table --verbose");

        Assert.Equal("inspect", parsed.CommandName);
        Assert.Single(parsed.Positional);
        Assert.Equal("Arthur", parsed.Positional[0]);
        Assert.Equal("table", parsed.Options["--format"]);
        Assert.Equal("true", parsed.Options["--verbose"]);
    }

    [Fact]
    public void CliFacade_ExecutesInfoGameplayAndInfrastructureStrategies()
    {
        var outputs = new List<string>();
        var world = new GameWorldState();
        var facade = new CliFacade(msg => outputs.Add(msg));

        var dialogAnswers = new Queue<string>(new[] { "Valkyrie", "Warrior", "https://example.com" });
        string tempSave = Path.Combine(Path.GetTempPath(), $"cli_test_{Guid.NewGuid():N}.json");

        try
        {
            facade.UseStrategy(new InfoCommandStrategy(world, facade));
            facade.UseStrategy(new GameplayActionStrategy(world, _ => dialogAnswers.Dequeue()));
            facade.UseStrategy(new InfrastructureCommandStrategy(world, tempSave));

            string catalogTable = facade.ExecCommand("catalog");
            Assert.Contains("Arthur", catalogTable);
            Assert.Contains("https://game-catalog.io", catalogTable);

            string createRes = facade.ExecCommand("create");
            Assert.Contains("Valkyrie", createRes);
            Assert.Equal(4, world.Catalog.Count);

            string selectRes = facade.ExecCommand("select Valkyrie");
            Assert.Contains("Game started", selectRes);

            string actRes = facade.ExecCommand("act attack");
            Assert.Contains("strikes Shadow Beast", actRes);
            Assert.True(world.Score > 0);

            string saveRes = facade.ExecCommand("save-cli");
            Assert.Contains("Saved 4 catalog entries", saveRes);

            world.Catalog.Clear();
            world.Score = 0;

            string loadRes = facade.ExecCommand("load-cli");
            Assert.Contains("Loaded 4 characters", loadRes);
            Assert.Equal(4, world.Catalog.Count);
            Assert.True(world.Score > 0);
        }
        finally
        {
            if (File.Exists(tempSave))
                File.Delete(tempSave);
        }
    }
}
