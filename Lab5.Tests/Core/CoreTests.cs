using Lab5.Core.Characters;
using Lab5.Core.Text;
using Xunit;

namespace Lab5.Tests.Core;

public class CoreTests
{
    [Fact]
    public void Warrior_EquipItem_IncreasesTotalAttackAndDefense()
    {
        // Arrange
        var warrior = new Warrior("Aragorn");
        var sword = new Item("Iron Sword", 8, 2, "Warrior");

        // Act
        warrior.EquipItem(sword);

        // Assert
        Assert.Equal(28, warrior.TotalAttack);
        Assert.Equal(12, warrior.TotalDefense);
    }

    [Theory]
    [InlineData(20, 4, 16)]
    [InlineData(5, 10, 1)]
    [InlineData(30, 10, 20)]
    public void Character_TakeDamage_CalculatesNetDamageProperly(int rawDamage, int defense, int expectedDamage)
    {
        // Arrange
        var target = new Mage("Gandalf");
        if (defense > 4) target.EquipItem(new Item("Shield", 0, defense - 4));
        int initialHp = target.Health;

        // Act
        target.TakeDamage(rawDamage);

        // Assert
        Assert.Equal(initialHp - expectedDamage, target.Health);
    }

    [Fact]
    public void Character_UseAbility_DealsCombinedDamage()
    {
        // Arrange
        var mage = new Mage("Gandalf");
        var warrior = new Warrior("Aragorn");
        var fireball = new Ability("Fireball", 20, "Mage");

        // Act
        mage.UseAbility(fireball, warrior);

        // Assert
        Assert.Equal(110, warrior.Health);
    }

    [Fact]
    public void TextTree_GetPathAndRender_ReturnsExpectedHierarchy()
    {
        // Arrange
        var root = new Root("Doc");
        var h1 = new Heading("Intro", 0, root);
        var p1 = new Paragraph("p1", "Hello SOLID");
        root.AddChild(h1);
        h1.AddChild(p1);

        // Act
        string path = h1.GetPath();
        string rendered = root.Render(showId: false);

        // Assert
        Assert.Equal("/Intro", path);
        Assert.Contains("Document: Doc", rendered);
        Assert.Contains("Intro", rendered);
        Assert.Contains("Hello SOLID", rendered);
    }
}
