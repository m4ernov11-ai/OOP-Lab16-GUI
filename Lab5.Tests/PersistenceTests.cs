using Lab5.Core.Business;
using Lab5.Infra.Persistence;
using Xunit;

namespace Lab5.Tests;

public class PersistenceTests
{
    [Fact]
    public async Task PortraitCacheService_DownloadsOnce_ThenServesFromLocalDiskCache()
    {
        string tempAppDir = Path.Combine(Path.GetTempPath(), $"Lab15CacheTest_{Guid.NewGuid():N}");
        try
        {
            var paths = new AppStoragePaths(tempAppDir);
            byte[] fakePngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4 };

            using var cacheService = new PortraitCacheService(paths, (url, _) => Task.FromResult(fakePngBytes));
            var profile = new CharacterProfile
            {
                Id = "hu-tao",
                Name = "Hu Tao",
                PortraitUrl = "https://jmp.blue"
            };

            // 1-й запит: має завантажити з мережі та зберегти на диск
            var firstCall = await cacheService.GetOrDownloadPortraitAsync(profile);
            Assert.False(firstCall.LoadedFromCache);
            Assert.True(File.Exists(firstCall.LocalFilePath));
            Assert.Equal(1, cacheService.NetworkFetchCount);
            Assert.Equal(0, cacheService.CacheHitCount);

            // 2-й запит: має взяти миттєво з локального файлу без мережевого запиту
            var secondCall = await cacheService.GetOrDownloadPortraitAsync(profile);
            Assert.True(secondCall.LoadedFromCache);
            Assert.Equal(firstCall.LocalFilePath, secondCall.LocalFilePath);
            Assert.Equal(1, cacheService.NetworkFetchCount);
            Assert.Equal(1, cacheService.CacheHitCount);
        }
        finally
        {
            if (Directory.Exists(tempAppDir))
                Directory.Delete(tempAppDir, true);
        }
    }

    [Fact]
    public void GamePersistenceService_SavesCustomCharactersAndResumesFromLatestSave()
    {
        string tempAppDir = Path.Combine(Path.GetTempPath(), $"Lab15SaveTest_{Guid.NewGuid():N}");
        try
        {
            var paths = new AppStoragePaths(tempAppDir);
            var persistence = new GamePersistenceService(paths);
            Assert.False(persistence.HasLatestSave());

            // Створюємо гру, додаємо власного персонажа користувача і робимо 2 ходи
            var game = new TurnBasedGame();
            var customHero = new CharacterProfile
            {
                Id = "custom_paladin",
                Name = "Sir Galahad",
                MaxHp = 150,
                PhysicalAttack = 38,
                Speed = 120
            };
            game.LoadCharacterFromProfile(customHero, "Player");
            game.ExecuteStep(CombatActionType.PhysicalAttack);
            game.ExecuteStep(CombatActionType.MagicAttack);

            double enemyHpBeforeSave = game.Config.Combatants.First(c => c.Team == "Enemy").Hp;

            // Зберігаємо гру (останній сейв)
            persistence.SaveGame(game, new[] { customHero }, slotName: "slot_1");
            Assert.True(persistence.HasLatestSave());

            // Завантажуємо з останнього сейву та продовжуємо гру
            var (resumedGame, snapshot) = persistence.LoadLatestGame();
            Assert.Equal("slot_1", snapshot.SaveSlotName);
            Assert.Single(snapshot.CustomCreatedProfiles);
            Assert.Equal("Sir Galahad", snapshot.CustomCreatedProfiles[0].Name);
            Assert.Equal(2, snapshot.RecordedTurns.Count);
            Assert.Equal(enemyHpBeforeSave, resumedGame.Config.Combatants.First(c => c.Team == "Enemy").Hp);

            // Продовжуємо бій після завантаження сейву
            var nextTurn = resumedGame.ExecuteStep(CombatActionType.PhysicalAttack);
            Assert.NotNull(nextTurn);
        }
        finally
        {
            if (Directory.Exists(tempAppDir))
                Directory.Delete(tempAppDir, true);
        }
    }
}
