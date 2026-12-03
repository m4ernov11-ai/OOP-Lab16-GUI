using Lab5.CLI.Commands;
using Lab5.Core.Text;
using Lab5.Infra.Data;
using Lab5.Infra.Display;

namespace Lab5.CLI.Presenter;

public static class TextPresenter
{
    public static void Configure(CommandEngine engine, IDisplayer displayer, JsonRepositoryStorage storage)
    {
        ITextElementFactory factory = new PlainTextFactory();

        // Використовуємо патерн Будівник (Builder) + Абстрактну Фабрику для початкового дерева
        Root root = new DocumentBuilder("Architecture & Patterns Document", factory)
            .AddSection("Introduction")
                .AddParagraph("p1", "Creational patterns decouple tree construction from representation.")
            .EndSection()
            .Build();

        Container current = root;

        engine.AddCommand("format", "format <plain|html> - Switch document representation via Abstract Factory", req =>
        {
            if (req.Args.Count == 0)
            {
                displayer.Display($"Current format: {factory.FormatName}. Usage: format <plain|html>");
                return;
            }

            string targetFormat = req.Args.First().ToLowerInvariant();
            factory = targetFormat == "html" ? new HtmlTextFactory() : new PlainTextFactory();

            // Перебудовуємо поточне дерево через нову фабрику
            root = RebuildWithFactory(root, factory);
            current = root;
            displayer.Display($"Switched representation factory to: {factory.FormatName}");
        });

        engine.AddCommand("clone", "clone <elem_name> - Deep-clone an element or subtree using Prototype pattern", req =>
        {
            if (req.Args.Count == 0) { displayer.Display("Usage: clone <elem_name>"); return; }
            string targetName = req.Args.First();
            var target = current.Children.FirstOrDefault(c => c.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase));
            if (target is null) { displayer.Display($"Element '{targetName}' not found."); return; }

                       var copy = target.CloneElement($"{target.Name}_copy");

            current.AddChild(copy);
            displayer.Display($"Cloned '{target.Name}' -> '{copy.Name}' [ID:{copy.Id}].");
        });

        engine.AddCommand("pwd", "pwd - Print current path in the document tree", _ =>
        {
            displayer.Display(current.GetPath());
        });

        engine.AddCommand("print", "print [--whole] [--id] - Render current element or whole document", req =>
        {
            bool whole = req.Options.ContainsKey("--whole");
            bool showId = req.Options.ContainsKey("--id");
            displayer.Display(whole ? root.Render(showId) : current.Render(showId));
        });

        engine.AddCommand("add", "add <container|leaf> <type> - Create a new element via current Factory", req =>
        {
            if (req.Args.Count < 2)
            {
                displayer.Display("Usage: add <container|leaf> <heading|paragraph|link|image>");
                return;
            }

            string kind = req.Args.ElementAt(0).ToLowerInvariant();
            string type = req.Args.ElementAt(1).ToLowerInvariant();

            if (kind == "container" && type == "heading")
            {
                string title = displayer.ReadInput("Enter heading title: ")?.Trim() ?? "Section";
                int rank = current is Heading h ? h.Rank + 1 : 0;
                var heading = factory.CreateHeading(title, rank, current);
                current.AddChild(heading);
                displayer.Display($"Added heading '{title}' [ID:{heading.Id}] ({factory.FormatName}).");
            }
            else if (kind == "leaf")
            {
                string elemName = displayer.ReadInput("Enter element short name (for rm/clone): ")?.Trim() ?? "elem";

                switch (type)
                {
                    case "paragraph":
                        string text = displayer.ReadInput("Enter paragraph text: ") ?? "";
                        var p = factory.CreateParagraph(elemName, text);
                        current.AddChild(p);
                        displayer.Display($"Added paragraph '{elemName}' [ID:{p.Id}].");
                        break;

                    case "link":
                        string label = displayer.ReadInput("Enter link label: ") ?? "Link";
                        string url = displayer.ReadInput("Enter URL: ") ?? "https://example.com";
                        var l = factory.CreateLink(elemName, label, url);
                        current.AddChild(l);
                        displayer.Display($"Added link '{elemName}' [ID:{l.Id}].");
                        break;

                    case "image":
                        string alt = displayer.ReadInput("Enter alt text: ") ?? "Image";
                        string src = displayer.ReadInput("Enter image path/URL: ") ?? "image.png";
                        var img = factory.CreateImage(elemName, alt, src);
                        current.AddChild(img);
                        displayer.Display($"Added image '{elemName}' [ID:{img.Id}].");
                        break;

                    default:
                        displayer.Display("Unknown leaf type. Use: paragraph, link, or image.");
                        break;
                }
            }
            else
            {
                displayer.Display("Invalid arguments. Example: add container heading OR add leaf paragraph");
            }
        });

        engine.AddCommand("rm", "rm [<elem_name>] - Remove child element or current container", req =>
        {
            if (req.Args.Count > 0)
            {
                string targetName = req.Args.First();
                var target = current.Children.FirstOrDefault(c => c.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase));
                if (target is null) { displayer.Display($"Element '{targetName}' not found."); return; }

                if (displayer.ReadInput($"Delete '{target.Name}'? (y/n): ")?.Trim().ToLowerInvariant() == "y")
                {
                    current.RemoveChild(target);
                    displayer.Display($"Removed '{target.Name}'.");
                }
            }
            else
            {
                if (current.IsRoot() || current.Parent is null) { displayer.Display("Cannot delete root."); return; }
                if (displayer.ReadInput($"Delete '{current.Name}' and move up? (y/n): ")?.Trim().ToLowerInvariant() == "y")
                {
                    var toDelete = current;
                    current = current.Parent;
                    current.RemoveChild(toDelete);
                    displayer.Display($"Removed '{toDelete.Name}'. Path: {current.GetPath()}");
                }
            }
        });

        engine.AddCommand("up", "up - Move to parent container", _ =>
        {
            if (current.Parent is not null)
            {
                current = current.Parent;
                displayer.Display($"Moved to: {current.GetPath()}");
            }
            else displayer.Display("Already at root.");
        });

        engine.AddCommand("cd", "cd <path> | [--id <container_id>] - Navigate to container", req =>
        {
            if (req.Options.TryGetValue("--id", out string? idStr) && int.TryParse(idStr, out int targetId))
            {
                var found = FindContainerById(root, targetId);
                if (found is not null) { current = found; displayer.Display($"Moved to: {current.GetPath()}"); }
                else displayer.Display($"Container with ID {targetId} not found.");
                return;
            }

            if (req.Args.Count == 0) { displayer.Display("Usage: cd <path> OR cd --id <container_id>"); return; }

            string path = req.Args.First();
            if (path == "/") { current = root; displayer.Display("/"); return; }

            Container start = path.StartsWith("/") ? root : current;
            Container? node = start;
            foreach (var part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                node = part == ".." ? (node?.Parent ?? root) : node?.Children.OfType<Container>().FirstOrDefault(c => c.Name.Equals(part, StringComparison.OrdinalIgnoreCase));
                if (node is null) break;
            }

            if (node is not null) { current = node; displayer.Display($"Moved to: {current.GetPath()}"); }
            else displayer.Display($"Path '{path}' not found.");
        });

        engine.AddCommand("save", "save <slot_name> - Serialize document tree to JSON", req =>
        {
            string slot = req.Args.Count > 0 ? req.Args.First() : (displayer.ReadInput("Enter save name: ")?.Trim() ?? "docsave");
            var saveObj = new TextSave { SaveName = slot, LastModified = DateTime.Now, TextRoot = StateMapper.ToTextData(root) };
            storage.SaveToSlot("text", saveObj);
            displayer.Display($"Saved document tree to slot '{slot}'.");
        });

        engine.AddCommand("load", "load <slot_name> - Restore document tree from JSON", req =>
        {
            string slot = req.Args.Count > 0 ? req.Args.First() : (displayer.ReadInput("Enter save name to load: ")?.Trim() ?? "docsave");
            var loaded = storage.LoadFromSlot<TextSave>("text", slot);
            if (loaded?.TextRoot is null) { displayer.Display($"Save slot '{slot}' not found."); return; }

            root = RebuildWithFactory(StateMapper.FromTextData(loaded.TextRoot), factory);
            current = root;
            displayer.Display($"Loaded document tree from slot '{slot}'.");
        });

        engine.AddCommand("saves", "saves - List all saved document slots", _ =>
        {
            var names = storage.GetSaveNames("text");
            if (names.Count == 0) displayer.Display("No document saves found.");
            else foreach (var n in names) displayer.Display($"  - {n}");
        });
    }

    private static Root RebuildWithFactory(Root source, ITextElementFactory factory)
    {
        var newRoot = factory.CreateRoot(source.Name);
        foreach (var child in source.Children)
        {
            newRoot.AddChild(ConvertNode(child, factory, newRoot));
        }
        return newRoot;
    }

    private static IText ConvertNode(IText node, ITextElementFactory factory, Container parent) => node switch
    {
        Heading h => BuildHeading(h, factory, parent),
        HtmlParagraph hp => factory.CreateParagraph(hp.Name, hp.Body),
        HtmlLink hl => factory.CreateLink(hl.Name, hl.LinkText, hl.Href),
        HtmlImage hi => factory.CreateImage(hi.Name, hi.Alt, hi.Src),
        Paragraph p => factory.CreateParagraph(p.Name, p.Render(false).Trim()),
        Link l => ConvertLink(l, factory),
        Image img => ConvertImage(img, factory),
        _ => node.CloneElement()
    };

    private static Leaf ConvertLink(Link l, ITextElementFactory factory)
    {
        string raw = l.Render(false).Trim();
        int closeBracket = raw.IndexOf("](");
        if (raw.StartsWith('[') && closeBracket > 0 && raw.EndsWith(')'))
            return factory.CreateLink(l.Name, raw[1..closeBracket], raw[(closeBracket + 2)..^1]);
        return factory.CreateLink(l.Name, l.Name, raw);
    }

    private static Leaf ConvertImage(Image img, ITextElementFactory factory)
    {
        string raw = img.Render(false).Trim();
        int closeBracket = raw.IndexOf("](");
        if (raw.StartsWith("![") && closeBracket > 1 && raw.EndsWith(')'))
            return factory.CreateImage(img.Name, raw[2..closeBracket], raw[(closeBracket + 2)..^1]);
        return factory.CreateImage(img.Name, img.Name, raw);
    }

    private static Heading BuildHeading(Heading source, ITextElementFactory factory, Container parent)
    {
        var newHeading = factory.CreateHeading(source.Name, source.Rank, parent);
        foreach (var child in source.Children)
        {
            newHeading.AddChild(ConvertNode(child, factory, newHeading));
        }
        return newHeading;
    }

    private static Container? FindContainerById(Container node, int id)
    {
        if (node.Id == id) return node;
        foreach (var child in node.Children.OfType<Container>())
        {
            var found = FindContainerById(child, id);
            if (found is not null) return found;
        }
        return null;
    }
}
