using Lab5.Infra.Display;

namespace Lab5.CLI.Commands;

public record CommandRequest(string Command, List<string> Args, Dictionary<string, string?> Options);

public static class CommandParser
{
    public static CommandRequest Parse(string input)
    {
        var tokens = Tokenize(input);
        if (tokens.Count == 0)
            return new CommandRequest(string.Empty, new List<string>(), new Dictionary<string, string?>());

        string command = tokens.First().ToLowerInvariant();
        var args = new List<string>();
        var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < tokens.Count; i++)
        {
            string token = tokens.ElementAt(i);
            bool isShortOption = token.StartsWith("-") && token.Length == 2 && !char.IsDigit(token.ElementAt(1));
            if (token.StartsWith("--") || isShortOption)
            {
                if (i + 1 < tokens.Count && !tokens.ElementAt(i + 1).StartsWith("-"))
                {
                    options[token] = tokens.ElementAt(i + 1);
                    i++;
                }
                else
                {
                    options[token] = null;
                }
            }
            else
            {
                args.Add(token);
            }
        }

        return new CommandRequest(command, args, options);
    }

    private static List<string> Tokenize(string input)
    {
        var result = new List<string>();
        bool inQuotes = false;
        var current = new System.Text.StringBuilder();

        foreach (char c in input)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (char.IsWhiteSpace(c) && !inQuotes)
            {
                if (current.Length > 0)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0) result.Add(current.ToString());
        return result;
    }
}

public class CommandEngine(IDisplayer displayer)
{
    private readonly Dictionary<string, Action<CommandRequest>> _commands = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _descriptions = new(StringComparer.OrdinalIgnoreCase);

    public void AddCommand(string name, string description, Action<CommandRequest> handler)
    {
        _commands[name] = handler;
        _descriptions[name] = description;
    }

    public bool Execute(string rawInput)
    {
        var request = CommandParser.Parse(rawInput);
        if (string.IsNullOrWhiteSpace(request.Command)) return true;

        if (request.Command is "exit" or "quit") return false;

        if (request.Command == "help")
        {
            displayer.Display("Available commands:");
            foreach (var kv in _descriptions)
            {
                displayer.Display($"  {kv.Key,-10} - {kv.Value}");
            }
            displayer.Display("  help       - Show this help message");
            displayer.Display("  exit       - Exit the program");
            return true;
        }

        if (_commands.TryGetValue(request.Command, out var action))
        {
            try
            {
                action(request);
            }
            catch (Exception ex)
            {
                displayer.Display($"Error: {ex.Message}");
            }
        }
        else
        {
            displayer.Display($"Unknown command '{request.Command}'. Type 'help' to see available commands.");
        }

        return true;
    }
}
