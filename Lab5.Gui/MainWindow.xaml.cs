using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Lab5.Core.Business;
using Lab5.Infra.Persistence;

namespace Lab5.Gui;

public sealed class GuiCharacterCardItem
{
    public required CharacterProfile Profile { get; init; }
    public required CharacterViewModel ViewModel { get; init; }
    public string DisplayName => ViewModel.DisplayName;
    public string Subtitle => ViewModel.Subtitle;
    public string ElementBadge => ViewModel.ElementBadge;
    public string RarityStars => ViewModel.RarityStars;
    public string StatsSummary => ViewModel.StatsSummary;
    public string Bio => ViewModel.Bio;
    public ImageSource? PortraitBitmap { get; set; }
}

public partial class MainWindow : Window
{
    private readonly AppStoragePaths _storagePaths = new();
    private readonly PortraitCacheService _portraitCache;
    private readonly GamePersistenceService _gamePersistence;
    private readonly ObservableCollection<GuiCharacterCardItem> _cards = new();
    private TurnBasedGame _game = new();

    public MainWindow()
    {
        InitializeComponent();
        _portraitCache = new PortraitCacheService(_storagePaths);
        _gamePersistence = new GamePersistenceService(_storagePaths);
        CharactersItemsControl.ItemsSource = _cards;

        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await InitializeCatalogAsync();
        RefreshGameUi("=== Бій розпочато! Оберіть дію знизу або завантажте збережений сейв. ===");
    }

    private async Task InitializeCatalogAsync()
    {
        string[] initialSamples =
        {
            """{"id":"keqing","name":"Keqing","title":"Driving Thunder","vision":"Electro","weapon":"Sword","rarity":5,"description":"Yuheng of the Liyue Qixing. High-speed Electro swordswoman."}""",
            """{"id":"zhongli","name":"Zhongli","title":"Vago Mundo","vision":"Geo","weapon":"Polearm","rarity":5,"description":"Consultant of the Wangsheng Funeral Parlor with impenetrable defense."}""",
            """{"id":"fischl","name":"Fischl","title":"Prinzessin der Verurteilung","vision":"Electro","weapon":"Bow","rarity":4,"description":"Investigator for the Adventurers' Guild accompanied by Oz."}"""
        };

        foreach (string json in initialSamples)
        {
            var profile = CharacterCatalogParser.ParseFromJson(json);
            await AddCardToCatalogAsync(profile);
        }

        CacheStatusText.Text = $"Локальний кеш портретів: {_storagePaths.PortraitCacheDirectory}";
    }

    private async Task AddCardToCatalogAsync(CharacterProfile profile)
    {
        var vm = CharacterCatalogParser.ToViewModel(profile);
        var card = new GuiCharacterCardItem
        {
            Profile = profile,
            ViewModel = vm,
            PortraitBitmap = await LoadOrGeneratePortraitAsync(profile)
        };
        _cards.Add(card);
    }

    private async Task<ImageSource> LoadOrGeneratePortraitAsync(CharacterProfile profile)
    {
        try
        {
            var cached = await _portraitCache.GetOrDownloadPortraitAsync(profile);
            return LoadBitmapFromFile(cached.LocalFilePath);
        }
        catch
        {
            // Якщо мережа недоступна — генеруємо локальний портрет-аватар у кеш AppData/Local
            string fallbackPath = Path.Combine(_storagePaths.PortraitCacheDirectory, $"{profile.Id.ToLowerInvariant()}_avatar.png");
            if (!File.Exists(fallbackPath))
                SaveGeneratedAvatarPng(fallbackPath, profile);
            return LoadBitmapFromFile(fallbackPath);
        }
    }

    private static BitmapImage LoadBitmapFromFile(string path)
    {
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.UriSource = new Uri(path, UriKind.Absolute);
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }

    private static void SaveGeneratedAvatarPng(string filePath, CharacterProfile profile)
    {
        Color bg = profile.ElementOrClass.ToLowerInvariant() switch
        {
            "electro" => Color.FromRgb(124, 58, 237),
            "pyro" => Color.FromRgb(220, 38, 38),
            "hydro" => Color.FromRgb(37, 99, 235),
            "cryo" => Color.FromRgb(6, 182, 212),
            _ => Color.FromRgb(5, 150, 105)
        };

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(bg), null, new Rect(0, 0, 96, 96));
            var formatted = new FormattedText(
                profile.Name.Length >= 2 ? profile.Name[..2].ToUpperInvariant() : "HR",
                System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),
                34,
                Brushes.White,
                1.0);
            dc.DrawText(formatted, new Point((96 - formatted.Width) / 2, (96 - formatted.Height) / 2));
        }

        var rtb = new RenderTargetBitmap(96, 96, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(filePath);
        encoder.Save(fs);
    }

    private async void AddCharacter_Click(object sender, RoutedEventArgs e)
    {
        string name = string.IsNullOrWhiteSpace(NewNameBox.Text) ? "Traveler" : NewNameBox.Text.Trim();
        string element = (NewElementBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Pyro";
        int rarity = int.TryParse((NewRarityBox.SelectedItem as ComboBoxItem)?.Content?.ToString(), out int r) ? r : 5;

        string json = $$"""{"id":"{{name.ToLowerInvariant().Replace(' ', '-')}}","name":"{{name}}","title":"Custom GUI Hero","vision":"{{element}}","weapon":"Sword","rarity":{{rarity}},"description":"Створено через нативний WPF інтерфейс."}""";
        var profile = CharacterCatalogParser.ParseFromJson(json);
        await AddCardToCatalogAsync(profile);
        NewNameBox.Clear();
    }

    private void SelectHeroForGame_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: GuiCharacterCardItem card })
        {
            _game = new TurnBasedGame();
            _game.Config.Combatants.RemoveAll(c => c.Team == "Player");
            _game.LoadCharacterFromProfile(card.Profile, "Player");
            GameTabItem.IsSelected = true;
            RefreshGameUi($"=== Обрано героя {card.DisplayName} ({card.ElementBadge})! Новий бій розпочато. ===");
        }
    }

    private void PhysicalAttack_Click(object sender, RoutedEventArgs e) => PerformTurn(CombatActionType.PhysicalAttack);
    private void MagicAttack_Click(object sender, RoutedEventArgs e) => PerformTurn(CombatActionType.MagicAttack);
    private void Heal_Click(object sender, RoutedEventArgs e) => PerformTurn(CombatActionType.Heal);

    private void PerformTurn(CombatActionType playerAction)
    {
        if (_game.IsFinished)
        {
            RefreshGameUi("=== Бій вже завершено! Натисніть 'Новий бій' або завантажте сейв. ===");
            return;
        }

        // Якщо наступний хід належить ворогу за швидкістю — спочатку ходить ворог
        while (!_game.IsFinished && _game.GetNextReadyCombatant()?.Team != "Player")
        {
            _game.ExecuteStep();
        }

        if (!_game.IsFinished)
            _game.ExecuteStep(playerAction);

        while (!_game.IsFinished && _game.GetNextReadyCombatant()?.Team != "Player")
        {
            _game.ExecuteStep();
        }

        string status = _game.IsFinished ? "=== БІЙ ЗАВЕРШЕНО! ===" : string.Empty;
        RefreshGameUi(status);
    }

    private void SaveGame_Click(object sender, RoutedEventArgs e)
    {
        var profiles = _cards.Select(c => c.Profile);
        string path = _gamePersistence.SaveGame(_game, profiles, "gui_quicksave");
        RefreshGameUi($"[SAVE] Стан гри та каталогу збережено у: {path}");
    }

    private void LoadLatestSave_Click(object sender, RoutedEventArgs e)
    {
        if (!_gamePersistence.HasLatestSave())
        {
            RefreshGameUi("[LOAD] Збережених сейвів ще немає. Спочатку натисніть 'Зберегти гру'.");
            return;
        }

        var (restoredGame, snapshot) = _gamePersistence.LoadLatestGame();
        _game = restoredGame;
        RefreshGameUi($"[LOAD] Завантажено останній сейв '{snapshot.SaveSlotName}' (ходів у історії: {snapshot.RecordedTurns.Count}).");
    }

    private void ResetGame_Click(object sender, RoutedEventArgs e)
    {
        _game = new TurnBasedGame();
        RefreshGameUi("=== Розпочато новий бій! ===");
    }

    private void RefreshGameUi(string? footerNote = null)
    {
        var player = _game.Config.Combatants.FirstOrDefault(c => c.Team == "Player");
        var enemy = _game.Config.Combatants.FirstOrDefault(c => c.Team == "Enemy");
        GameStatusBanner.Text = $"Герой: {player?.Name} ({player?.Hp:F1}/{player?.MaxHp:F0} HP, SPD {player?.Speed})   VS   Ворог: {enemy?.Name} ({enemy?.Hp:F1}/{enemy?.MaxHp:F0} HP, SPD {enemy?.Speed})";

        string history = _game.FormatTurnHistory();
        GameLogBox.Text = string.IsNullOrWhiteSpace(footerNote)
            ? history
            : $"{history}\n\n{footerNote}".Trim();
        GameLogBox.ScrollToEnd();
    }
}
