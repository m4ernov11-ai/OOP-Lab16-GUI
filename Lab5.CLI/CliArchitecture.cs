using System.Text;
using System.Text.Json;

namespace Lab5.CLI.Architecture;

// ============================================================================
// 1. ЛОКАЛЬНІ МОДЕЛІ CLI: Args, Command та CliGraphic (таблиці, банери)
// ============================================================================

public sealed record Args(
    string CommandName,
    IReadOnlyList<string> Positional,
    IReadOnlyDictionary<string, string?> Options);

public static class ArgParser
{
    public static Args ParseArgs(string rawInput)
    {
        var tokens = Tokenize(rawInput);
        if (tokens.Count == 0)
            return new Args(string.Empty, Array.Empty<string>(), new Dictionary<string, string?>());

        string cmdName = tokens[0].ToLowerInvariant();
        var positional = new List<string>();
        var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < tokens.Count; i++)
        {
            string token = tokens[i];
            if (token.StartsWith("--"))
            {
                if (i + 1 < tokens.Count && !tokens[i + 1].StartsWith("--"))
                {
                    options[token] = tokens[++i];
                }
                else
                {
                    options[token] = "true";
                }
            }
            else
            {
                positional.Add(token);
            }
        }

        return new Args(cmdName, positional, options);
    }

    private static List<string> Tokenize(string input)
    {
        var list = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        foreach (char ch in input)
        {
            if (ch == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (char.IsWhiteSpace(ch) && !inQuotes)
            {
                if (current.Length > 0)
                {
                    list.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(ch);
            }
        }

        if (current.Length > 0) list.Add(current.ToString());
        return list;
    }
}

public sealed class CliCommand
{
    public string Name { get; }
    public string Category { get; }
    public string Description { get; }
    private readonly Func<Args, string> _handler;

    public CliCommand(string name, string category, string description, Func<Args, string> handler)
    {
        Name = name;
        Category = category;
        Description = description;
        _handler = handler;
    }

    public string Execute(Args args) => _handler(args);
}

public static class CliGraphic
{
    public static string BoxBanner(string title)
    {
        string line = new string('═', Math.Max(40, title.Length + 6));
        return $"╔{line}╗\n║   {title.PadRight(line.Length - 3)}║\n╚{line}╝";
    }

    public static string Table(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
    {
        var allRows = rows.ToList();
        int cols = headers.Count;
        int[] widths = new int[cols];

        for (int c = 0; c < cols; c++)
            widths[c] = headers[c].Length;

        foreach (var r in allRows)
        {
            for (int c = 0; c < Math.Min(cols, r.Count); c++)
                widths[c] = Math.Max(widths[c], r[c].Length);
        }

        string sep = "+" + string.Join("+", widths.Select(w => new string('-', w + 2))) + "+";
        var sb = new StringBuilder();
        sb.AppendLine(sep);
        sb.AppendLine("| " + string.Join(" | ", headers.Select((h, i) => h.PadRight(widths[i]))) + " |");
        sb.AppendLine(sep);

        foreach (var r in allRows)
        {
            var cells = Enumerable.Range(0, cols)
                .Select(i => (i < r.Count ? r[i] : string.Empty).PadRight(widths[i]));
            sb.AppendLine("| " + string.Join(" | ", cells) + " |");
        }
        sb.Append(sep);
        return sb.ToString();
    }
}

// ============================================================================
// 2. ПАТЕРН ВІДОБРАЖЕННЯ (IRenderer<T> + IRenderable<T> — інверсія залежностей)
// ============================================================================

public interface IRenderer<in T>
{
    string Render(T item);
}

public interface IRenderable<out T>
{
    string Render(IRenderer<T> renderer);
}

// ============================================================================
// 3. МОДЕЛЬ КАТАЛОГУ ПЕРСОНАЖІВ І ТЕКСТОВОЇ ГРИ (Тема 1 + Тема 2)
// ============================================================================

public sealed class CatalogCharacter : IRenderable<CatalogCharacter>
{
    public string Name { get; set; }
    public string RoleClass { get; set; }
    public int Level { get; set; }
    public int Health { get; set; }
    public int MaxHealth { get; set; }
    public int AttackPower { get; set; }
    public string GraphicsUrl { get; set; }

    public CatalogCharacter(
        string name,
        string roleClass,
        int level = 1,
        int maxHealth = 100,
        int attackPower = 20,
        string? graphicsUrl = null)
    {
        Name = name;
        RoleClass = roleClass;
        Level = level;
        MaxHealth = maxHealth;
        Health = maxHealth;
        AttackPower = attackPower;
        GraphicsUrl = graphicsUrl ?? $"https://example.org{roleClass.ToLowerInvariant()}_{name.ToLowerInvariant()}.png";
    }

    public string Render(IRenderer<CatalogCharacter> renderer) => renderer.Render(this);
}

public sealed class CharacterCardConsoleRenderer : IRenderer<CatalogCharacter>
{
    public string Render(CatalogCharacter c)
    {
        return CliGraphic.Table(
            new[] { "Field", "Value" },
            new[]
            {
                new[] { "Name", c.Name },
                new[] { "Class", $"{c.RoleClass} (Lvl {c.Level})" },
                new[] { "HP / ATK", $"{c.Health}/{c.MaxHealth} HP | {c.AttackPower} ATK" },
                new[] { "Graphics URL", c.GraphicsUrl }
            });
    }
}

public sealed class CatalogRosterConsoleRenderer : IRenderer<IReadOnlyList<CatalogCharacter>>
{
    public string Render(IReadOnlyList<CatalogCharacter> roster)
    {
        if (roster.Count == 0) return "(Catalog is empty)";
        return CliGraphic.Table(
            new[] { "Name", "Class", "HP", "ATK", "Graphics Link" },
            roster.Select(c => new[]
            {
                c.Name,
                c.RoleClass,
                $"{c.Health}/{c.MaxHealth}",
                c.AttackPower.ToString(),
                c.GraphicsUrl
            }));
    }
}

public sealed class GameWorldState
{
    public List<CatalogCharacter> Catalog { get; } = new()
    {
        new CatalogCharacter("Arthur", "Warrior", 5, 150, 28, "https://game-catalog.io"),
        new CatalogCharacter("Lyra", "Mage", 4, 95, 36, "https://game-catalog.io"),
        new CatalogCharacter("Kael", "Rogue", 4, 110, 32, "https://game-catalog.io")
    };

    public CatalogCharacter? ActiveHero { get; set; }
    public string CurrentLocation { get; set; } = "Training Grounds";
    public int TurnNumber { get; set; }
    public int Score { get; set; }
    public List<string> BattleHistory { get; } = new();
}

// ============================================================================
// 4. ПАТЕРН СТРАТЕГІЯ КОМАНД (ICommandStrategy — 3 категорії дій)
// ============================================================================

public interface ICommandStrategy
{
    string StrategyName { get; }
    IEnumerable<string> GetCommandSelectors();
    void RegisterCommand(CliCommand command);
    bool CanHandle(string commandName);
    string ExecCommand(string commandName, Args args);
}

public abstract class CommandStrategyBase : ICommandStrategy
{
    private readonly Dictionary<string, CliCommand> _commands = new(StringComparer.OrdinalIgnoreCase);

    public abstract string StrategyName { get; }
    public IEnumerable<string> GetCommandSelectors() => _commands.Keys;
    public void RegisterCommand(CliCommand command) => _commands[command.Name] = command;
    public bool CanHandle(string commandName) => _commands.ContainsKey(commandName);

    public string ExecCommand(string commandName, Args args)
    {
        if (_commands.TryGetValue(commandName, out var cmd))
            return cmd.Execute(args);
        return $"Unknown command '{commandName}' in strategy '{StrategyName}'.";
    }
}

/// <summary>
/// Стратегія 1: Вивід інформації (список каталогу, картка з посиланням на графіку, статус гри)
/// </summary>
public sealed class InfoCommandStrategy : CommandStrategyBase
{
    public override string StrategyName => "Information & Catalog Inspection";

    public InfoCommandStrategy(GameWorldState state, CliFacade cli)
    {
        RegisterCommand(new CliCommand("catalog", "Info", "List all characters in catalog with graphics URLs", _ =>
            cli.Display<IReadOnlyList<CatalogCharacter>>(new CatalogRosterConsoleRenderer(), state.Catalog)));

        RegisterCommand(new CliCommand("inspect", "Info", "inspect <name> - Show detailed character card & graphics link", args =>
        {
            if (args.Positional.Count == 0) return "Usage: inspect <character_name>";
            var found = state.Catalog.FirstOrDefault(c => c.Name.Equals(args.Positional[0], StringComparison.OrdinalIgnoreCase));
            if (found is null) return $"Character '{args.Positional[0]}' not found in catalog.";
            return found.Render(new CharacterCardConsoleRenderer());
        }));

        RegisterCommand(new CliCommand("status", "Info", "Show current text-game session state & score", _ =>
        {
            string heroInfo = state.ActiveHero is null
                ? "None selected (use: select <name>)"
                                : $"{state.ActiveHero.Name} [{state.ActiveHero.RoleClass}] HP: {state.ActiveHero.Health}/{state.ActiveHero.MaxHealth}";
            return $"Location: {state.CurrentLocation} | Turn: {state.TurnNumber} | Score: {state.Score} | Hero: {heroInfo}";
        }));
    }
}

/// <summary>
/// Стратегія 2: Трансформативні дії та основний цикл текстової гри
/// </summary>
public sealed class GameplayActionStrategy : CommandStrategyBase
{
    public override string StrategyName => "Catalog Creation & Text Game Actions";

    public GameplayActionStrategy(GameWorldState state, Func<string, string?> promptReader)
    {
        RegisterCommand(new CliCommand("create", "Action", "Create a new character via interactive dialog", _ =>
        {
            string name = promptReader("Character name: ")?.Trim() ?? "Novice";
            if (string.IsNullOrWhiteSpace(name)) name = "Novice";
            string role = promptReader("Class (Warrior/Mage/Rogue): ")?.Trim() ?? "Warrior";
            if (string.IsNullOrWhiteSpace(role)) role = "Warrior";
            string gfx = promptReader("Graphics URL (Enter for auto): ")?.Trim() ?? string.Empty;

            var created = new CatalogCharacter(
                name,
                role,
                level: 1,
                maxHealth: 110,
                attackPower: 22,
                graphicsUrl: string.IsNullOrWhiteSpace(gfx) ? null : gfx);

            state.Catalog.Add(created);
            return $"Created character '{created.Name}' ({created.RoleClass}) with graphics link: {created.GraphicsUrl}";
        }));

        RegisterCommand(new CliCommand("select", "Action", "select <name> - Choose a hero for the text game", args =>
        {
            if (args.Positional.Count == 0) return "Usage: select <character_name>";
            var hero = state.Catalog.FirstOrDefault(c => c.Name.Equals(args.Positional[0], StringComparison.OrdinalIgnoreCase));
            if (hero is null) return $"Hero '{args.Positional[0]}' not found.";
            state.ActiveHero = hero;
            state.TurnNumber = 1;
            state.CurrentLocation = "Whispering Forest";
            return $"Selected hero '{hero.Name}'! Game started at '{state.CurrentLocation}'.";
        }));

        RegisterCommand(new CliCommand("act", "Action", "act <explore|attack|rest> - Perform a turn action in the text game", args =>
        {
            if (state.ActiveHero is null)
                return "Select a hero first using: select <name>";

            string action = args.Positional.Count > 0 ? args.Positional[0].ToLowerInvariant() : "explore";
            state.TurnNumber++;

            string outcome = action switch
            {
                "attack" => ExecuteCombatTurn(state),
                "rest" => ExecuteRestTurn(state),
                _ => ExecuteExploreTurn(state)
            };

            state.BattleHistory.Add($"Turn {state.TurnNumber}: {outcome}");
            return outcome;
        }));
    }

    private static string ExecuteCombatTurn(GameWorldState state)
    {
        var hero = state.ActiveHero!;
        int monsterDmg = 12;
        hero.Health = Math.Max(1, hero.Health - monsterDmg);
        state.Score += hero.AttackPower * 2;
        return $"[Turn {state.TurnNumber}] {hero.Name} strikes Shadow Beast for {hero.AttackPower} DMG! Took {monsterDmg} DMG (HP: {hero.Health}/{hero.MaxHealth}). Score: {state.Score}";
    }

    private static string ExecuteRestTurn(GameWorldState state)
    {
        var hero = state.ActiveHero!;
        int healed = Math.Min(25, hero.MaxHealth - hero.Health);
        hero.Health += healed;
        return $"[Turn {state.TurnNumber}] {hero.Name} rests at camp and recovers +{healed} HP (HP: {hero.Health}/{hero.MaxHealth}).";
    }

    private static string ExecuteExploreTurn(GameWorldState state)
    {
        state.CurrentLocation = state.TurnNumber % 2 == 0 ? "Ancient Ruins" : "Crystal Cavern";
        state.Score += 15;
        return $"[Turn {state.TurnNumber}] {state.ActiveHero!.Name} advances to {state.CurrentLocation} and discovers an artifact (+15 Score).";
    }
}

/// <summary>
/// Стратегія 3: Інфраструктурні дії (збереження/завантаження каталогу та прогресу гри)
/// </summary>
public sealed class InfrastructureCommandStrategy : CommandStrategyBase
{
    public override string StrategyName => "Persistence & Infrastructure";

    public InfrastructureCommandStrategy(GameWorldState state, string storagePath = "cli_catalog_save.json")
    {
        RegisterCommand(new CliCommand("save-cli", "Infra", "Persist character catalog & game state to JSON", _ =>
        {
            var dto = new
            {
                SavedAt = DateTime.Now,
                state.CurrentLocation,
                state.TurnNumber,
                state.Score,
                ActiveHeroName = state.ActiveHero?.Name,
                state.Catalog
            };
            string json = JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(storagePath, json, Encoding.UTF8);
            return $"Saved {state.Catalog.Count} catalog entries & game state to '{storagePath}'.";
        }));

        RegisterCommand(new CliCommand("load-cli", "Infra", "Restore character catalog & game state from JSON", _ =>
        {
            if (!File.Exists(storagePath))
                return $"Save file '{storagePath}' not found.";

            using var doc = JsonDocument.Parse(File.ReadAllText(storagePath, Encoding.UTF8));
            var root = doc.RootElement;
            state.CurrentLocation = root.GetProperty("CurrentLocation").GetString() ?? "Training Grounds";
            state.TurnNumber = root.GetProperty("TurnNumber").GetInt32();
            state.Score = root.GetProperty("Score").GetInt32();

            if (root.TryGetProperty("Catalog", out var catArr))
            {
                state.Catalog.Clear();
                foreach (var item in catArr.EnumerateArray())
                {
                    state.Catalog.Add(new CatalogCharacter(
                        item.GetProperty("Name").GetString() ?? "Hero",
                        item.GetProperty("RoleClass").GetString() ?? "Warrior",
                        item.GetProperty("Level").GetInt32(),
                        item.GetProperty("MaxHealth").GetInt32(),
                        item.GetProperty("AttackPower").GetInt32(),
                        item.GetProperty("GraphicsUrl").GetString()));
                }
            }

            string? activeName = root.GetProperty("ActiveHeroName").GetString();
            state.ActiveHero = activeName is null
                ? null
                : state.Catalog.FirstOrDefault(c => c.Name.Equals(activeName, StringComparison.OrdinalIgnoreCase));

            return $"Loaded {state.Catalog.Count} characters and game state (Score: {state.Score}) from '{storagePath}'.";
        }));
    }
}

// ============================================================================
// 5. ФАСАД CLI (CliFacade) — центральний вузол із UML-діаграми
// ============================================================================

public sealed class CliFacade
{
    private readonly List<ICommandStrategy> _strategies = new();
    private readonly Action<string> _outputWriter;

    public CliFacade(Action<string>? outputWriter = null)
    {
        _outputWriter = outputWriter ?? Console.WriteLine;
    }

    public void UseStrategy(ICommandStrategy strategy)
    {
        _strategies.Add(strategy);
    }

    public string Display<T>(IRenderer<T> renderer, T data)
    {
        string rendered = renderer.Render(data);
        _outputWriter(rendered);
        return rendered;
    }

    public string ExecCommand(string rawInput)
    {
        var args = ArgParser.ParseArgs(rawInput);
        if (string.IsNullOrEmpty(args.CommandName))
            return string.Empty;

        if (args.CommandName == "help")
            return BuildHelpText();

        foreach (var strategy in _strategies)
        {
            if (strategy.CanHandle(args.CommandName))
            {
                return strategy.ExecCommand(args.CommandName, args);
            }
        }

        return $"Unknown command '{args.CommandName}'. Type 'help' to see registered strategies.";
    }

    public string BuildHelpText()
    {
        var sb = new StringBuilder();
        sb.AppendLine(CliGraphic.BoxBanner("CLI Facade — Registered Command Strategies"));
        foreach (var s in _strategies)
        {
            sb.AppendLine($"* [{s.StrategyName}]: {string.Join(", ", s.GetCommandSelectors())}");
        }
        sb.Append("Type 'exit' to return or quit.");
        return sb.ToString();
    }
}
