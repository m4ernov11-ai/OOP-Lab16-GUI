namespace Lab5.Core.Text;

public interface IText
{
    int Id { get; }
    string Name { get; }
    string Render(bool showId = false);
}
