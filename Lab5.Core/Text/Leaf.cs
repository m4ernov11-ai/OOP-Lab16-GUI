namespace Lab5.Core.Text;

public abstract class Leaf : IText
{
    private static int _nextId = 100;
    protected readonly string _content;

    public int Id { get; }
    public string Name { get; }

    protected Leaf(string name, string content)
    {
        Id = _nextId++;
        Name = name;
        _content = content;
    }

    public abstract string Render(bool showId = false);
}
