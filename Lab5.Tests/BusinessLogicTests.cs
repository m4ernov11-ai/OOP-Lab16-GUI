using Lab5.Core.Business;
using Xunit;

namespace Lab5.Tests;

public class BusinessLogicTests
{
    [Fact]
    public void DamageCalculator_ComputesPhysicalAndMagicFormulasAccurately()
    {
        // Фізична шкода: max(0, 50 - 10) * (1 - 0.25) = 40 * 0.75 = 30.0
        double phys = DamageCalculator.CalculatePhysicalDamage(new PhysicalAttackParams(
            BaseDamage: 50,
            TargetArmor: 10,
            TargetResistance: 0.25));
        Assert.Equal(30.0, phys);

        // Якщо броня більша за атаку -> шкода 0
        double blocked = DamageCalculator.CalculatePhysicalDamage(new PhysicalAttackParams(15, 25, 0.1));
        Assert.Equal(0.0, blocked);

        // Магічна шкода: (40 * (1 - 0.30 + 0.10) + 8) * (1.25 - 0.05) = (40 * 0.8 + 8) * 1.2 = 40 * 1.2 = 48.0
        double magic = DamageCalculator.CalculateMagicDamage(new MagicAttackParams(
            FlatDamage: 40,
            TargetMagicResist: 0.30,
            ResistPenetration: 0.10,
            FlatBonus: 8,
            ProficiencyBonus: 1.25,
            AbilityDamageDebuff: 0.05));
        Assert.Equal(48.0, magic);
    }

    [Fact]
    public void CharacterCatalogParser_ParsesApiJsonAndBuildsGuiViewModel()
    {
        string sampleApiJson = """
        {
          "id": "raiden-shogun",
          "name": "Raiden Shogun",
          "title": "Plane of Euthymia",
          "vision": "Electro",
          "weapon": "Polearm",
          "rarity": 5,
          "description": "Her Excellency, the Almighty Narukami Ogosho."
        }
        """;

        CharacterProfile profile = CharacterCatalogParser.ParseFromJson(sampleApiJson);
        CharacterViewModel vm = CharacterCatalogParser.ToViewModel(profile);

        Assert.Equal("Raiden Shogun", profile.Name);
        Assert.Equal(5, profile.Rarity);
        Assert.Contains("raiden-shogun", profile.PortraitUrl);
        Assert.Equal("★★★★★", vm.RarityStars);
        Assert.Equal("[ELECTRO]", vm.ElementBadge);
    }

    [Fact]
    public void TurnBasedGame_RespectsSpeedTurnOrder_LoadsProfiles_AndPersistsState()
    {
        var game = new TurnBasedGame();

        // Персонаж зі швидкістю 200 ходить двічі, перш ніж ворог зі швидкістю 100 зробить 1 хід
        var turn1 = game.ExecuteStep(CombatActionType.PhysicalAttack);
        var turn2 = game.ExecuteStep(CombatActionType.MagicAttack);
        var turn3 = game.ExecuteStep(CombatActionType.PhysicalAttack);

        Assert.Equal("Keqing", turn1.ActorName);
        Assert.Equal("Keqing", turn2.ActorName);
        Assert.Equal("Ruin Guard", turn3.ActorName);
        Assert.Equal(3, game.TurnHistory.Count);

        // Завантаження нового персонажа з профілю та серіалізація конфігурації
        var profile = new CharacterProfile { Id = "diluc", Name = "Diluc", MaxHp = 140, PhysicalAttack = 36, Speed = 110 };
        game.LoadCharacterFromProfile(profile, "Player");
        Assert.Equal(3, game.Config.Combatants.Count);

        string tempFile = Path.Combine(Path.GetTempPath(), $"lab14_save_{Guid.NewGuid():N}.json");
        try
        {
            game.SaveState(tempFile);
            var restoredGame = new TurnBasedGame();
            restoredGame.LoadState(tempFile);
            Assert.Equal(3, restoredGame.Config.Combatants.Count);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }
}
