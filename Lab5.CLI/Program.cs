using Lab5.CLI.Architecture;
using Lab5.CLI.Commands;
using Lab5.CLI.Editor;
using Lab5.CLI.Presenter;
using Lab5.Infra.Data;
using Lab5.Infra.Display;

IDisplayer displayer = new ConsoleDisplayer();
var storage = new JsonRepositoryStorage("repository.json");

string? mode = null;
foreach (var arg in args)
{
    if (arg.Equals("--text", StringComparison.OrdinalIgnoreCase)) mode = "text";
    else if (arg.Equals("--chars", StringComparison.OrdinalIgnoreCase)) mode = "chars";
    else if (arg.Equals("--editor", StringComparison.OrdinalIgnoreCase)) mode = "editor";
    else if (arg.Equals("--facade", StringComparison.OrdinalIgnoreCase)) mode = "facade";
}

if (mode is null)
{
    displayer.Display("=== Select CLI Mode ===");
    displayer.Display("1. Text Document System (--text)");
    displayer.Display("2. Characters RPG System (--chars)");
    displayer.Display("3. Console File Browser & Editor (--editor)");
    displayer.Display("4. Strategy CLI Facade: Catalog & Text Game (--facade)");
    string? choice = displayer.ReadInput("Enter choice (1-4, default 4): ")?.Trim();
    mode = choice switch
    {
        "1" => "text",
        "2" => "chars",
        "3" => "editor",
        _ => "facade"
    };
}

if (mode == "facade")
{
    var worldState = new GameWorldState();
    var cliFacade = new CliFacade(msg =>
    {
        if (!string.IsNullOrWhiteSpace(msg))
            displayer.Display(msg);
    });

    cliFacade.UseStrategy(new InfoCommandStrategy(worldState, cliFacade));
    cliFacade.UseStrategy(new GameplayActionStrategy(worldState, prompt => displayer.ReadInput(prompt)));
    cliFacade.UseStrategy(new InfrastructureCommandStrategy(worldState));

    displayer.Display(cliFacade.BuildHelpText());
    while (true)
    {
        string? raw = displayer.ReadInput("cli> ");
        if (raw is null || raw.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
            break;

        // Для команди catalog рендерер сам виводить таблицю через CliFacade.Display
        string trimmed = raw.Trim();
        string output = cliFacade.ExecCommand(trimmed);
        if (!trimmed.Equals("catalog", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(output))
        {
            displayer.Display(output);
        }
    }
    return;
}

if (mode == "editor")
{
    var editorApp = new FileEditorContext(new ConsoleCanvas());
    editorApp.RunLoop();
    return;
}

var engine = new CommandEngine(displayer);

if (mode == "chars")
{
    CharactersPresenter.Configure(engine, displayer, storage);
    displayer.Display("\n[Characters Mode Active] Type 'help' for commands (including save/load) or 'exit' to quit.");
}
else
{
    TextPresenter.Configure(engine, displayer, storage);
    displayer.Display("\n[Text Mode Active] Type 'help' for commands (including save/load) or 'exit' to quit.");
}

while (true)
{
    string? input = displayer.ReadInput("> ");
    if (input is null || !engine.Execute(input))
    {
        break;
    }
}
