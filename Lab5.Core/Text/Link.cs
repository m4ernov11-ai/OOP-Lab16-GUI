namespace Lab5.Core.Text;

public class Link : Leaf
{
    private readonly string _url;

    public Link(string name, string text, string url) : base(name, text)
    {
        _url = url;
    }

    public override string Render(bool showId = false)
    {
        string idTag = showId ? $" [ID:{Id}]" : "";
        return $"[{_content}]({_url}){idTag}";
    }
}
