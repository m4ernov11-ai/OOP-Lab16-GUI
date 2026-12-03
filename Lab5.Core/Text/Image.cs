namespace Lab5.Core.Text;

public class Image : Leaf
{
    private readonly string _source;

    public Image(string name, string altText, string source) : base(name, altText)
    {
        _source = source;
    }

    public override string Render(bool showId = false)
    {
        string idTag = showId ? $" [ID:{Id}]" : "";
        return $"![{_content}]({_source}){idTag}";
    }
}
