using System.Text;

namespace Lab5.CLI.Editor;

// ============================================================================
// 1. ВІРТУАЛЬНИЙ КОНСОЛЬНИЙ КАНВАС (абстракція для рендерингу та мок-тестів)
// ============================================================================

public interface IConsoleCanvas
{
    void RenderScreen(string header, IReadOnlyList<string> bodyLines, string footer, string? statusMessage = null);
    string? ReadCommand(string prompt);
}

public class ConsoleCanvas : IConsoleCanvas
{
    public void RenderScreen(string header, IReadOnlyList<string> bodyLines, string footer, string? statusMessage = null)
    {
        string border = new string('=', 74);
        string subBorder = new string('-', 74);

        Console.WriteLine();
        Console.WriteLine(border);
        Console.WriteLine($" {header}");
        Console.WriteLine(border);

        foreach (var line in bodyLines)
        {
            Console.WriteLine($" {line}");
        }

        Console.WriteLine(subBorder);
        if (!string.IsNullOrWhiteSpace(statusMessage))
        {
            Console.WriteLine($" [STATUS]: {statusMessage}");
            Console.WriteLine(subBorder);
        }
        Console.WriteLine($" {footer}");
        Console.WriteLine(border);
    }

    public string? ReadCommand(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine();
    }
}

// ============================================================================
// 2. КОНТЕКСТ МАШИНИ СТАНІВ (State Machine Context)
// ============================================================================

public class FileEditorContext
{
    private IEditorState _currentState;
    public IConsoleCanvas Canvas { get; }
    public string CurrentDirectory { get; set; }
    public string? ActiveFilePath { get; set; }
    public List<string> FileBuffer { get; set; } = new();
    public bool IsDirty { get; set; }
    public bool IsRunning { get; private set; } = true;
    public string? StatusMessage { get; set; }

    public IEditorState CurrentState => _currentState;

    public FileEditorContext(IConsoleCanvas canvas, string? initialDirectory = null)
    {
        Canvas = canvas;
        CurrentDirectory = Path.GetFullPath(initialDirectory ?? Directory.GetCurrentDirectory());
        _currentState = new DirectoryBrowserState();
    }

    public void TransitionTo(IEditorState nextState, string? status = null)
    {
        _currentState = nextState;
        StatusMessage = status;
    }

    public void Exit() => IsRunning = false;

    public void RenderCurrentView() => _currentState.Render(this);

    public void ProcessInput(string? rawInput)
    {
        if (rawInput is null)
        {
            Exit();
            return;
        }
        _currentState.HandleCommand(this, rawInput.Trim());
    }

    public void RunLoop()
    {
        while (IsRunning)
        {
            RenderCurrentView();
            string? input = Canvas.ReadCommand($"[{_currentState.ModeTitle}] > ");
            ProcessInput(input);
        }
    }
}

// ============================================================================
// 3. ІНТЕРФЕЙС СТАНУ ТА ТРИ РЕЖИМИ РОБОТИ (Переглядач ФС, Перегляд, Редактор)
// ============================================================================

public interface IEditorState
{
    string ModeTitle { get; }
    void Render(FileEditorContext ctx);
    void HandleCommand(FileEditorContext ctx, string input);
}

/// <summary>
/// РЕЖИМ 1: Переглядач файлової системи (Directory Browser State)
/// </summary>
public class DirectoryBrowserState : IEditorState
{
    public string ModeTitle => "DIR BROWSER";

    public void Render(FileEditorContext ctx)
    {
        var lines = new List<string>();
        try
        {
            var dirs = Directory.GetDirectories(ctx.CurrentDirectory)
                .Select(Path.GetFileName)
                .OrderBy(n => n)
                .ToList();

            var files = Directory.GetFiles(ctx.CurrentDirectory)
                .Select(Path.GetFileName)
                .OrderBy(n => n)
                .ToList();

            if (dirs.Count == 0 && files.Count == 0)
            {
                lines.Add("(Empty directory)");
            }
            else
            {
                foreach (var d in dirs) lines.Add($"[DIR]  {d}/");
                foreach (var f in files) lines.Add($"[FILE] {f}");
            }
        }
        catch (Exception ex)
        {
            lines.Add($"Error reading directory: {ex.Message}");
        }

        string header = $"MODE: {ModeTitle} | PATH: {ctx.CurrentDirectory}";
        string footer = "Commands: cd <dir> | up | open <file> | new <file> | exit";
        ctx.Canvas.RenderScreen(header, lines, footer, ctx.StatusMessage);
        ctx.StatusMessage = null;
    }

    public void HandleCommand(FileEditorContext ctx, string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return;

        var parts = input.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        string cmd = parts[0].ToLowerInvariant();
        string arg = parts.Length > 1 ? parts[1].Trim() : string.Empty;

        switch (cmd)
        {
            case "exit":
            case "quit":
                ctx.Exit();
                break;

            case "up":
            case "..":
                var parent = Directory.GetParent(ctx.CurrentDirectory);
                if (parent is not null)
                {
                    ctx.CurrentDirectory = parent.FullName;
                    ctx.StatusMessage = $"Moved to {ctx.CurrentDirectory}";
                }
                else
                {
                    ctx.StatusMessage = "Already at root drive.";
                }
                break;

            case "cd":
                if (string.IsNullOrEmpty(arg)) { ctx.StatusMessage = "Usage: cd <folder>"; return; }
                string targetDir = Path.GetFullPath(Path.Combine(ctx.CurrentDirectory, arg));
                if (Directory.Exists(targetDir))
                {
                    ctx.CurrentDirectory = targetDir;
                    ctx.StatusMessage = $"Entered {Path.GetFileName(targetDir)}";
                }
                else
                {
                    ctx.StatusMessage = $"Directory '{arg}' not found.";
                }
                break;

            case "open":
                if (string.IsNullOrEmpty(arg)) { ctx.StatusMessage = "Usage: open <filename>"; return; }
                string filePath = Path.GetFullPath(Path.Combine(ctx.CurrentDirectory, arg));
                if (!File.Exists(filePath))
                {
                    ctx.StatusMessage = $"File '{arg}' does not exist. Use 'new {arg}' to create it.";
                    return;
                }
                ctx.ActiveFilePath = filePath;
                ctx.FileBuffer = File.ReadAllLines(filePath, Encoding.UTF8).ToList();
                ctx.IsDirty = false;
                ctx.TransitionTo(new FileViewerState(), $"Opened '{Path.GetFileName(filePath)}'");
                break;

            case "new":
                if (string.IsNullOrEmpty(arg)) { ctx.StatusMessage = "Usage: new <filename>"; return; }
                string newPath = Path.GetFullPath(Path.Combine(ctx.CurrentDirectory, arg));
                File.WriteAllText(newPath, string.Empty, Encoding.UTF8);
                ctx.ActiveFilePath = newPath;
                ctx.FileBuffer = new List<string>();
                ctx.IsDirty = false;
                ctx.TransitionTo(new FileEditorState(), $"Created new file '{Path.GetFileName(newPath)}' in Editor mode.");
                break;

            default:
                ctx.StatusMessage = $"Unknown command '{cmd}' in Directory Browser mode.";
                break;
        }
    }
}

/// <summary>
/// РЕЖИМ 2: Перегляд вмісту файлу (File Viewer State) з пагінацією
/// </summary>
public class FileViewerState : IEditorState
{
    private const int PageSize = 10;
    private int _offset;

    public string ModeTitle => "FILE VIEWER";

    public void Render(FileEditorContext ctx)
    {
        var lines = new List<string>();
        int total = ctx.FileBuffer.Count;

        if (total == 0)
        {
            lines.Add("(File is empty. Type 'edit' to add lines.)");
        }
        else
        {
            int end = Math.Min(_offset + PageSize, total);
            for (int i = _offset; i < end; i++)
            {
                lines.Add($"{i + 1,3} | {ctx.FileBuffer[i]}");
            }
            lines.Add($"--- Showing lines {_offset + 1}..{end} of {total} ---");
        }

        string fileName = Path.GetFileName(ctx.ActiveFilePath ?? "Untitled");
        string header = $"MODE: {ModeTitle} | FILE: {fileName}";
        string footer = "Commands: next | prev | top | edit | back";
        ctx.Canvas.RenderScreen(header, lines, footer, ctx.StatusMessage);
        ctx.StatusMessage = null;
    }

    public void HandleCommand(FileEditorContext ctx, string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return;
        string cmd = input.Split(' ', 2)[0].ToLowerInvariant();

        switch (cmd)
        {
            case "next":
                if (_offset + PageSize < ctx.FileBuffer.Count) _offset += PageSize;
                else ctx.StatusMessage = "End of file reached.";
                break;

            case "prev":
                _offset = Math.Max(0, _offset - PageSize);
                break;

            case "top":
                _offset = 0;
                break;

            case "edit":
                ctx.TransitionTo(new FileEditorState(), "Switched to File Editor mode.");
                break;

            case "back":
            case "close":
                ctx.ActiveFilePath = null;
                ctx.FileBuffer.Clear();
                ctx.TransitionTo(new DirectoryBrowserState(), "Returned to Directory Browser.");
                break;
                            default:
                ctx.StatusMessage = $"Unknown command '{cmd}' in File Viewer mode.";
                break;
        }
    }
}

/// <summary>
/// РЕЖИМ 3: Редагування файлу (File Editor State)
/// </summary>
public class FileEditorState : IEditorState
{
    public string ModeTitle => "FILE EDITOR";

    public void Render(FileEditorContext ctx)
    {
        var lines = new List<string>();
        if (ctx.FileBuffer.Count == 0)
        {
            lines.Add("(Buffer is empty. Use 'append <text>' to write first line.)");
        }
        else
        {
            for (int i = 0; i < ctx.FileBuffer.Count; i++)
            {
                lines.Add($"{i + 1,3} * {ctx.FileBuffer[i]}");
            }
        }

        string fileName = Path.GetFileName(ctx.ActiveFilePath ?? "Untitled");
        string dirtyFlag = ctx.IsDirty ? " [UNSAVED*]" : " [SAVED]";
        string header = $"MODE: {ModeTitle} | FILE: {fileName}{dirtyFlag}";
        string footer = "Commands: append <txt> | set <ln> <txt> | del <ln> | save | cancel";
        ctx.Canvas.RenderScreen(header, lines, footer, ctx.StatusMessage);
        ctx.StatusMessage = null;
    }

    public void HandleCommand(FileEditorContext ctx, string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return;

        var parts = input.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        string cmd = parts[0].ToLowerInvariant();
        string arg = parts.Length > 1 ? parts[1] : string.Empty;

        switch (cmd)
        {
            case "append":
                ctx.FileBuffer.Add(arg);
                ctx.IsDirty = true;
                ctx.StatusMessage = $"Appended line {ctx.FileBuffer.Count}.";
                break;

            case "set":
                var setParts = arg.Split(' ', 2);
                if (setParts.Length < 2 || !int.TryParse(setParts[0], out int setLine) ||
                    setLine < 1 || setLine > ctx.FileBuffer.Count)
                {
                    ctx.StatusMessage = "Usage: set <line_number> <new_text>";
                    return;
                }
                ctx.FileBuffer[setLine - 1] = setParts[1];
                ctx.IsDirty = true;
                ctx.StatusMessage = $"Updated line {setLine}.";
                break;

            case "del":
                if (!int.TryParse(arg.Trim(), out int delLine) ||
                    delLine < 1 || delLine > ctx.FileBuffer.Count)
                {
                    ctx.StatusMessage = "Usage: del <line_number>";
                    return;
                }
                ctx.FileBuffer.RemoveAt(delLine - 1);
                ctx.IsDirty = true;
                ctx.StatusMessage = $"Deleted line {delLine}.";
                break;

            case "save":
                if (ctx.ActiveFilePath is not null)
                {
                    File.WriteAllLines(ctx.ActiveFilePath, ctx.FileBuffer, Encoding.UTF8);
                    ctx.IsDirty = false;
                }
                ctx.TransitionTo(new FileViewerState(), "File saved successfully.");
                break;

            case "cancel":
            case "view":
                if (ctx.ActiveFilePath is not null && File.Exists(ctx.ActiveFilePath))
                {
                    ctx.FileBuffer = File.ReadAllLines(ctx.ActiveFilePath, Encoding.UTF8).ToList();
                }
                ctx.IsDirty = false;
                ctx.TransitionTo(new FileViewerState(), "Discarded unsaved edits; returned to Viewer.");
                break;

            default:
                ctx.StatusMessage = $"Unknown command '{cmd}' in File Editor mode.";
                break;
        }
    }
}
