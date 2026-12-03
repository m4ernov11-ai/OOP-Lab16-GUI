using System.Net;
using System.Text;
using Lab5.CLI.Commands;
using Lab5.CLI.Presenter;
using Lab5.Infra.Data;
using Lab5.Infra.Display;
using Lab5.Infra.WebApi;
using Moq;
using Moq.Protected;
using Xunit;

namespace Lab5.Tests.WebApi;

public class GenshinApiFixture
{
    public GenshinCharacterResponse SampleDiluc { get; } = new()
    {
        Name = "Diluc",
        Title = "The Dark Side of Dawn",
        Vision = "Pyro",
        Weapon = "Claymore",
        Nation = "Mondstadt",
        Rarity = 5,
        Description = "The tycoon of a winery empire in Mondstadt.",
        SkillTalents =
        [
            new GenshinTalentDto { Name = "Tempered Sword", Description = "Normal Attack" },
            new GenshinTalentDto { Name = "Searing Onslaught", Description = "Elemental Skill" }
        ]
    };

    public GenshinWeaponResponse SampleWolfGravestone { get; } = new()
    {
        Name = "Wolf's Gravestone",
        Type = "Claymore",
        Rarity = 5,
        BaseAttack = 46
    };
}

public class WebApiTests(GenshinApiFixture fixture) : IClassFixture<GenshinApiFixture>
{
    [Fact]
    public async Task GenshinApiClient_GetCharacterAsync_DeserializesHttpJsonResponse()
    {
        // Arrange
        string json = """
        {
            "name": "Amber",
            "title": "Outrider",
            "vision": "Pyro",
            "weapon": "Bow",
            "nation": "Mondstadt",
            "rarity": 4,
            "description": "Always energetic and full of life."
        }
        """;

        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });

        var client = new GenshinApiClient(new HttpClient(handlerMock.Object));

        // Act
        var result = await client.GetCharacterAsync("amber");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Amber", result!.Name);
        Assert.Equal("Bow", result.Weapon);
    }

    [Fact]
    public void GenshinModelAdapter_TranslatesCharacterAndBuildsStructuredTextCard()
    {
        // Act
        var character = GenshinModelAdapter.TranslateCharacter(fixture.SampleDiluc, new Random(42));
        var cardDoc = GenshinModelAdapter.BuildStructuredCharacterCard(character, fixture.SampleDiluc);
        string rendered = cardDoc.Render(false);

        // Assert
        Assert.Equal("Diluc", character.Name);
        Assert.Equal(2, character.Abilities.Count);
        Assert.Contains("Document: Character Profile: Diluc", rendered);
        Assert.Contains("The Dark Side of Dawn", rendered);
        Assert.Contains("Searing Onslaught", rendered);
    }

    [Fact]
    public void CliApiCommands_ImportAndEquip_DisplaysStructuredCharacterProfile()
    {
        // Arrange
        var apiMock = new Mock<IExternalGameApi>();
        apiMock.Setup(a => a.GetCharacterAsync("diluc")).ReturnsAsync(fixture.SampleDiluc);
        apiMock.Setup(a => a.GetWeaponAsync("wolfs-gravestone")).ReturnsAsync(fixture.SampleWolfGravestone);

        var displayerMock = new Mock<IDisplayer>();
        string tempFile = Path.Combine(Path.GetTempPath(), $"api_cli_{Guid.NewGuid()}.json");
        var engine = new CommandEngine(displayerMock.Object);
        CharactersPresenter.Configure(engine, displayerMock.Object, new JsonRepositoryStorage(tempFile), apiMock.Object);

        // Act
        engine.Execute("api import diluc");
        engine.Execute("api equip Diluc wolfs-gravestone");

        // Assert
        displayerMock.Verify(d => d.Display(It.Is<string>(s => s.Contains("Character Profile: Diluc"))), Times.AtLeastOnce);
        displayerMock.Verify(d => d.Display(It.Is<string>(s => s.Contains("Wolf's Gravestone"))), Times.AtLeastOnce);
    }
}
