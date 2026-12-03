using System.Text;
using System.Text.Json;
using Lab5.Core.Business;

namespace Lab5.Infra.Persistence;

// ============================================================================
// 1. СИСТЕМНЕ РОЗТАШУВАННЯ ДАНИХ У AppData/Local (згідно з методичкою №15)
// ============================================================================

public sealed class AppStoragePaths
{
    public string BaseDirectory { get; }
    public string PortraitCacheDirectory { get; }
    public string SavesDirectory { get; }
    public string LatestSaveMetadataPath { get; }

    public AppStoragePaths(string? customBaseDirectory = null)
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        BaseDirectory = customBaseDirectory ?? Path.Combine(localAppData, "ChernovOopApp");
        PortraitCacheDirectory = Path.Combine(BaseDirectory, "cache", "portraits");
        SavesDirectory = Path.Combine(BaseDirectory, "saves");
        LatestSaveMetadataPath = Path.Combine(SavesDirectory, "latest_save.json");

        Directory.CreateDirectory(PortraitCacheDirectory);
        Directory.CreateDirectory(SavesDirectory);
    }
}

// ============================================================================
// 2. ТЕМА 1: БУФЕРИЗАЦІЯ (КЕШУВАННЯ) ПОРТРЕТІВ ПЕРСОНАЖІВ У ЛОКАЛЬНІ ФАЙЛИ
// ============================================================================

public sealed record CachedPortraitResult(
    string CharacterId,
    string LocalFilePath,
    bool LoadedFromCache,
    int BytesSize
);

public sealed class PortraitCacheService : IDisposable
{
    private readonly AppStoragePaths _paths;
    private readonly Func<string, CancellationToken, Task<byte[]>> _downloader;
    private readonly HttpClient? _ownedHttpClient;

    public int NetworkFetchCount { get; private set; }
    public int CacheHitCount { get; private set; }

    public PortraitCacheService(
        AppStoragePaths? paths = null,
        Func<string, CancellationToken, Task<byte[]>>? customDownloader = null)
    {
        _paths = paths ?? new AppStoragePaths();
        if (customDownloader is not null)
        {
            _downloader = customDownloader;
        }
        else
        {
            _ownedHttpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            _downloader = (url, ct) => _ownedHttpClient.GetByteArrayAsync(url, ct);
        }
    }

    /// <summary>
    /// Повертає шлях до локального файлу портрета. Якщо файл уже закешовано на диску —
    /// повертає його миттєво без мережевого запиту до сервера.
    /// </summary>
    public async Task<CachedPortraitResult> GetOrDownloadPortraitAsync(
        CharacterProfile profile,
        CancellationToken cancellationToken = default)
    {
        string safeId = SanitizeFileName(string.IsNullOrWhiteSpace(profile.Id) ? profile.Name : profile.Id);
        string localPath = Path.Combine(_paths.PortraitCacheDirectory, $"{safeId}.png");

        if (File.Exists(localPath))
        {
            var info = new FileInfo(localPath);
            if (info.Length > 0)
            {
                CacheHitCount++;
                return new CachedPortraitResult(safeId, localPath, LoadedFromCache: true, (int)info.Length);
            }
        }

        byte[] imageBytes = await _downloader(profile.PortraitUrl, cancellationToken);
        await File.WriteAllBytesAsync(localPath, imageBytes, cancellationToken);
        NetworkFetchCount++;

        return new CachedPortraitResult(safeId, localPath, LoadedFromCache: false, imageBytes.Length);
    }

    private static string SanitizeFileName(string raw)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(raw.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray()).ToLowerInvariant();
    }

    public void Dispose() => _ownedHttpClient?.Dispose();
}

// ============================================================================
// 3. ТЕМА 2: ЗБЕРЕЖЕННЯ (SAVE) ТА ПРОДОВЖЕННЯ З ОСТАННЬОГО СЕЙВУ (LOAD)
// ============================================================================

public sealed class GameSaveSnapshot
{
    public string SaveSlotName { get; set; } = "quicksave";
    public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
    public GameConfig GameConfiguration { get; set; } = new();
    public List<CharacterProfile> CustomCreatedProfiles { get; set; } = new();
    public List<Turn> RecordedTurns { get; set; } = new();
}

internal sealed record LatestSavePointer(string SaveSlotName, string FilePath, DateTime SavedAtUtc);

public sealed class GamePersistenceService
{
    private readonly AppStoragePaths _paths;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public GamePersistenceService(AppStoragePaths? paths = null)
    {
        _paths = paths ?? new AppStoragePaths();
    }

    /// <summary>
    /// Зберігає поточний стан гри та створених користувачем персонажів і оновлює покажчик «останнього сейву».
    /// </summary>
    public string SaveGame(
        TurnBasedGame game,
        IEnumerable<CharacterProfile>? customProfiles = null,
        string slotName = "autosave")
    {
        string safeSlot = string.IsNullOrWhiteSpace(slotName) ? "autosave" : slotName.Trim();
        string filePath = Path.Combine(_paths.SavesDirectory, $"{safeSlot}.json");

        var snapshot = new GameSaveSnapshot
        {
            SaveSlotName = safeSlot,
            SavedAtUtc = DateTime.UtcNow,
            GameConfiguration = game.Config,
            CustomCreatedProfiles = customProfiles?.ToList() ?? new List<CharacterProfile>(),
            RecordedTurns = game.TurnHistory.ToList()
        };

        File.WriteAllText(filePath, JsonSerializer.Serialize(snapshot, JsonOptions), Encoding.UTF8);

        var pointer = new LatestSavePointer(safeSlot, filePath, snapshot.SavedAtUtc);
        File.WriteAllText(_paths.LatestSaveMetadataPath, JsonSerializer.Serialize(pointer, JsonOptions), Encoding.UTF8);

        return filePath;
    }

    /// <summary>
    /// Відновлює гру з «останнього сейву», щоб продовжити її з того самого місця.
    /// </summary>
    public (TurnBasedGame Game, GameSaveSnapshot Snapshot) LoadLatestGame()
    {
        if (!File.Exists(_paths.LatestSaveMetadataPath))
            throw new FileNotFoundException("No latest save found.", _paths.LatestSaveMetadataPath);

        var pointer = JsonSerializer.Deserialize<LatestSavePointer>(
            File.ReadAllText(_paths.LatestSaveMetadataPath, Encoding.UTF8))
            ?? throw new InvalidDataException("Corrupted latest_save.json pointer.");

        if (!File.Exists(pointer.FilePath))
            throw new FileNotFoundException("Save slot file is missing.", pointer.FilePath);

        var snapshot = JsonSerializer.Deserialize<GameSaveSnapshot>(
            File.ReadAllText(pointer.FilePath, Encoding.UTF8))
            ?? throw new InvalidDataException("Corrupted save snapshot.");

        var restoredGame = new TurnBasedGame(snapshot.GameConfiguration);
        return (restoredGame, snapshot);
    }

    public bool HasLatestSave() => File.Exists(_paths.LatestSaveMetadataPath);
}
