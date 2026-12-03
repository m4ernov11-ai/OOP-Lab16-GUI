using Lab5.CLI.Editor;
using Xunit;

namespace Lab5.Tests;

public class MockConsoleCanvas : IConsoleCanvas
{
    public string LastHeader { get; private set; } = string.Empty;
    public List<string> LastBody { get; private set; } = new();
    public string LastFooter { get; private set; } = string.Empty;
    public string? LastStatus { get; private set; }

    public void RenderScreen(string header, IReadOnlyList<string> bodyLines, string footer, string? statusMessage = null)
    {
        LastHeader = header;
        LastBody = bodyLines.ToList();
        LastFooter = footer;
        LastStatus = statusMessage;
    }

    public string? ReadCommand(string prompt) => "exit";
}

public class FileEditorStateTests
{
    [Fact]
    public void StateMachine_TransitionsThroughBrowser_Editor_And_Viewer()
    {
        // Arrange: створюємо ізольовану тимчасову директорію та мок-канвас
        string tempDir = Path.Combine(Path.GetTempPath(), $"Lab12Test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var mockCanvas = new MockConsoleCanvas();
            var ctx = new FileEditorContext(mockCanvas, tempDir);

            // 1. Початковий стан — переглядач файлової системи
            Assert.IsType<DirectoryBrowserState>(ctx.CurrentState);
            ctx.RenderCurrentView();
            Assert.Contains("DIR BROWSER", mockCanvas.LastHeader);

            // 2. Створення нового файлу переводить систему в режим редагування (FileEditorState)
            ctx.ProcessInput("new notes.txt");
            Assert.IsType<FileEditorState>(ctx.CurrentState);

            // 3. Редагування буфера (append, set, del) та збереження на диск
            ctx.ProcessInput("append First line");
            ctx.ProcessInput("append Second line");
            ctx.ProcessInput("set 2 Updated second line");
            Assert.True(ctx.IsDirty);

            ctx.ProcessInput("save");
            Assert.False(ctx.IsDirty);
            Assert.IsType<FileViewerState>(ctx.CurrentState);

            // 4. Перевірка режиму перегляду та повернення в директорію
            ctx.RenderCurrentView();
            Assert.Contains("FILE VIEWER", mockCanvas.LastHeader);
            Assert.Contains(mockCanvas.LastBody, l => l.Contains("Updated second line"));

            ctx.ProcessInput("back");
            Assert.IsType<DirectoryBrowserState>(ctx.CurrentState);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }
}
