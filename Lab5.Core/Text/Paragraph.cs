namespace Lab5.Core.Text;

public class Paragraph : Leaf
{
    public Paragraph(string name, string content) : base(name, content) { }

    public override string Render(bool showId = false)
    {
        string idTag = showId ? $" [ID:{Id}]" : "";
        return $"{_content}{idTag}";
    }
}
