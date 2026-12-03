namespace Lab5.Core.Text;

public abstract class Container : IText
{
    private static int _nextId = 1;
    protected readonly List<IText> _children = new();

    public int Id { get; }
    public string Name { get; }
    public Container? Parent { get; }
    public IReadOnlyList<IText> Children => _children.AsReadOnly();

    protected Container(string name, Container? parent = null)
    {
        Id = _nextId++;
        Name = name;
        Parent = parent;
    }

    public void AddChild(IText child)
    {
        ArgumentNullException.ThrowIfNull(child);
        _children.Add(child);
    }

    public bool RemoveChild(IText child) => _children.Remove(child);

    public bool IsRoot() => Parent is null;

    public string GetPath()
    {
        if (IsRoot()) return "/";
        var segments = new Stack<string>();
        Container? curr = this;
        while (curr is not null && !curr.IsRoot())
        {
            segments.Push(curr.Name);
            curr = curr.Parent;
        }
        return "/" + string.Join("/", segments);
    }

    public abstract string Render(bool showId = false);
}
