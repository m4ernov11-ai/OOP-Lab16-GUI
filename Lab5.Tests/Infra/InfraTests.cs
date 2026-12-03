using Lab5.Core.Characters;
using Lab5.Core.Text;
using Lab5.Infra.Data;
using Lab5.Infra.Display;
using Xunit;

namespace Lab5.Tests.Infra;

public class InfraTests
{
    [Fact]
    public void CharacterDto_Render_FormatsCharacterInfoCorrectly()
    {
        // Arrange
        var warrior = new Warrior("Boromir");
        warrior.EquipItem(new Item("Shield", 0, 5));
        var dto = new CharacterDto(warrior);

        // Act
        string output = dto.Render();

        // Assert
        Assert.Contains("Boromir [Warrior]", output);
        Assert.Contains("DEF: 15", output);
        Assert.Contains("Shield", output);
    }

    [Fact]
    public void JsonRepositoryStorage_SaveAndLoadCharacters_RestoresStateAccurately()
    {
        // Arrange
        string tempFile = Path.Combine(Path.GetTempPath(), $"test_chars_{Guid.NewGuid()}.json");
        var storage = new JsonRepositoryStorage(tempFile);
        var warrior = new Warrior("Aragorn");
        warrior.TakeDamage(30); // Net damage 20 -> HP 130
        var save = StateMapper.ToCharacterSave("slot_test", new[] { warrior }, Array.Empty<Item>(), Array.Empty<Ability>());

        try
        {
            // Act
            storage.SaveToSlot("characters", save);
            var loaded = storage.LoadFromSlot<CharacterSave>("characters", "slot_test");

            // Assert
            Assert.NotNull(loaded);
            var restored = StateMapper.FromCharacterSave(loaded!);
            Assert.Single(restored.Chars);
            Assert.Equal("Aragorn", restored.Chars.First().Name);
            Assert.Equal(130, restored.Chars.First().Health);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public void JsonRepositoryStorage_SaveAndLoadTextTree_RestoresHierarchy()
    {
        // Arrange
        string tempFile = Path.Combine(Path.GetTempPath(), $"test_text_{Guid.NewGuid()}.json");
        var storage = new JsonRepositoryStorage(tempFile);
        var root = new Root("SavedDoc");
        var sec = new Heading("Section1", 0, root);
        sec.AddChild(new Paragraph("p1", "Saved content"));
        root.AddChild(sec);
        var save = new TextSave { SaveName = "doc_slot", TextRoot = StateMapper.ToTextData(root) };

        try
        {
            // Act
            storage.SaveToSlot("text", save);
            var loaded = storage.LoadFromSlot<TextSave>("text", "doc_slot");

            // Assert
            Assert.NotNull(loaded?.TextRoot);
            var restoredRoot = StateMapper.FromTextData(loaded!.TextRoot!);
            Assert.Equal("SavedDoc", restoredRoot.Name);
            Assert.Contains("Saved content", restoredRoot.Render());
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }
}
