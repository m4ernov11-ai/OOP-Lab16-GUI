using System.Text;

namespace Lab5.Core.Text;

public class Heading : Container
{
    public int Rank { get; }

    public Heading(string name, int rank = 0, Container? parent = null) : base(name, parent)
    {
        Rank = Math.Max(0, rank);
    }

    public override string Render(bool showId = false)
    {
        var sb = new StringBuilder();
        string indent = new string('\t', Rank);
        string idTag = showId ? $" [ID:{Id}]" : "";
        sb.AppendLine($"{indent}{Name}{idTag}");
        foreach (var child in _children)
        {
            sb.AppendLine($"{new string('\t', Rank + 1)}{child.Render(showId)}");
        }
        return sb.ToString().TrimEnd();
    }
}
