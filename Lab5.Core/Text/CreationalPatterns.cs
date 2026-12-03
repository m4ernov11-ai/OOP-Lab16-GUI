using System.Text;

namespace Lab5.Core.Text;

// ============================================================================
// ПАТЕРН 1: ПРОТОТИП (Prototype) — глибоке клонування вузлів і піддерев
// ============================================================================

public static class TextPrototypeExtensions
{
    public static IText CloneElement(this IText element, string? newName = null) => element switch
    {
        HtmlRoot hr => CloneContainer(hr, new HtmlRoot(newName ?? hr.Name)),
        Root r => CloneContainer(r, new Root(newName ?? r.Name)),
        HtmlHeading hh => CloneContainer(hh, new HtmlHeading(newName ?? hh.Name, hh.Rank)),
        Heading h => CloneContainer(h, new Heading(newName ?? h.Name, h.Rank)),
        HtmlParagraph hp => new HtmlParagraph(newName ?? hp.Name, hp.Body),
        HtmlLink hl => new HtmlLink(newName ?? hl.Name, hl.LinkText, hl.Href),
        HtmlImage hi => new HtmlImage(newName ?? hi.Name, hi.Alt, hi.Src),
        Paragraph p => new Paragraph(newName ?? p.Name, p.Render(false).Trim()),
        Link l => CloneLink(l, newName),
        Image img => CloneImage(img, newName),
        _ => throw new NotSupportedException($"Cloning not supported for {element.GetType().Name}")
    };

    private static Link CloneLink(Link l, string? newName = null)
    {
        string name = newName ?? l.Name;
        string raw = l.Render(false).Trim();
        int closeBracket = raw.IndexOf("](");
        if (raw.StartsWith('[') && closeBracket > 0 && raw.EndsWith(')'))
        {
            string label = raw[1..closeBracket];
            string url = raw[(closeBracket + 2)..^1];
            return new Link(name, label, url);
        }
        return new Link(name, name, raw);
    }

    private static Image CloneImage(Image img, string? newName = null)
    {
        string name = newName ?? img.Name;
        string raw = img.Render(false).Trim();
        int closeBracket = raw.IndexOf("](");
        if (raw.StartsWith("![") && closeBracket > 1 && raw.EndsWith(')'))
        {
            string alt = raw[2..closeBracket];
            string src = raw[(closeBracket + 2)..^1];
            return new Image(name, alt, src);
        }
        return new Image(name, name, raw);
    }

    private static T CloneContainer<T>(Container source, T target) where T : Container
    {
        foreach (var child in source.Children)
        {
            target.AddChild(child.CloneElement());
        }
        return target;
    }
}

// ============================================================================
// ПАТЕРН 2: АБСТРАКТНА ФАБРИКА (Abstract Factory) — PlainText та HTML формати
// ============================================================================

public interface ITextElementFactory
{
    string FormatName { get; }
    Root CreateRoot(string title);
    Heading CreateHeading(string title, int rank = 0, Container? parent = null);
    Leaf CreateParagraph(string name, string content);
    Leaf CreateLink(string name, string text, string url);
    Leaf CreateImage(string name, string altText, string source);
}

public class PlainTextFactory : ITextElementFactory
{
    public string FormatName => "PlainText";
    public Root CreateRoot(string title) => new(title);
    public Heading CreateHeading(string title, int rank = 0, Container? parent = null) => new(title, rank, parent);
    public Leaf CreateParagraph(string name, string content) => new Paragraph(name, content);
    public Leaf CreateLink(string name, string text, string url) => new Link(name, text, url);
    public Leaf CreateImage(string name, string altText, string source) => new Image(name, altText, source);
}

public class HtmlRoot(string title) : Root(title)
{
    public override string Render(bool showId = false)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"<article data-title=\"{Name}\">");
        foreach (var child in Children)
            sb.AppendLine("  " + child.Render(showId));
        sb.Append("</article>");
        return sb.ToString();
    }
}

public class HtmlHeading(string title, int rank = 0, Container? parent = null) : Heading(title, rank, parent)
{
    public override string Render(bool showId = false)
    {
        int tag = Math.Clamp(Rank + 1, 1, 6);
        var sb = new StringBuilder();
        sb.AppendLine($"<h{tag}>{Name}</h{tag}>");
        foreach (var child in Children)
            sb.AppendLine("  " + child.Render(showId));
        return sb.ToString().TrimEnd();
    }
}

public class HtmlParagraph(string name, string body) : Leaf(name, body)
{
    public string Body { get; } = body;
    public override string Render(bool showId = false) =>
        showId ? $"<p data-id=\"{Id}\">{Body}</p>" : $"<p>{Body}</p>";
}

public class HtmlLink(string name, string linkText, string href) : Leaf(name, linkText)
{
    public string LinkText { get; } = linkText;
    public string Href { get; } = href;
    public override string Render(bool showId = false) =>
        showId ? $"<a data-id=\"{Id}\" href=\"{Href}\">{LinkText}</a>" : $"<a href=\"{Href}\">{LinkText}</a>";
}

public class HtmlImage(string name, string alt, string src) : Leaf(name, alt)
{
    public string Alt { get; } = alt;
    public string Src { get; } = src;
    public override string Render(bool showId = false) =>
        showId ? $"<img data-id=\"{Id}\" src=\"{Src}\" alt=\"{Alt}\" />" : $"<img src=\"{Src}\" alt=\"{Alt}\" />";
}

public class HtmlTextFactory : ITextElementFactory
{
    public string FormatName => "HTML";
    public Root CreateRoot(string title) => new HtmlRoot(title);
    public Heading CreateHeading(string title, int rank = 0, Container? parent = null) => new HtmlHeading(title, rank, parent);
    public Leaf CreateParagraph(string name, string content) => new HtmlParagraph(name, content);
    public Leaf CreateLink(string name, string text, string url) => new HtmlLink(name, text, url);
    public Leaf CreateImage(string name, string altText, string source) => new HtmlImage(name, altText, source);
}

// ============================================================================
// ПАТЕРН 3: БУДІВНИК (Builder) — покрокове конструювання дерева документа
// ============================================================================

public class DocumentBuilder
{
    private readonly ITextElementFactory _factory;
    private readonly Root _root;
    private Container _current;

    public DocumentBuilder(string title = "Document", ITextElementFactory? factory = null)
    {
        _factory = factory ?? new PlainTextFactory();
        _root = _factory.CreateRoot(title);
        _current = _root;
    }

    public DocumentBuilder AddSection(string title)
    {
        int rank = _current is Heading h ? h.Rank + 1 : 0;
        var heading = _factory.CreateHeading(title, rank, _current);
        _current.AddChild(heading);
        _current = heading;
        return this;
    }

    public DocumentBuilder EndSection()
    {
        if (_current.Parent is not null)
            _current = _current.Parent;
        return this;
    }

    public DocumentBuilder AddParagraph(string name, string content)
    {
        _current.AddChild(_factory.CreateParagraph(name, content));
        return this;
    }

    public DocumentBuilder AddLink(string name, string text, string url)
    {
        _current.AddChild(_factory.CreateLink(name, text, url));
        return this;
    }

    public DocumentBuilder AddImage(string name, string altText, string source)
    {
        _current.AddChild(_factory.CreateImage(name, altText, source));
        return this;
    }

    public Root Build() => _root;
}
