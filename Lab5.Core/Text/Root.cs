using System.Text;

namespace Lab5.Core.Text;

public class Root : Container
{
    public Root(string title) : base(title, null) { }

    public override string Render(bool showId = false)
    {
        var sb = new StringBuilder();
        string idTag = showId ? $" [ID:{Id}]" : "";
        sb.AppendLine($"Document: {Name}{idTag}");
        foreach (var child in _children)
        {
            sb.AppendLine(child.Render(showId));
        }
        return sb.ToString().TrimEnd();
    }
}
