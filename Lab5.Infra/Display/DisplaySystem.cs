using System.Text;
using Lab5.Core.Characters;

namespace Lab5.Infra.Display;

public interface IDisplayable
{
    string Render();
}

public interface IDisplayer
{
    void Display(string line);
    void Display(IDisplayable displayable);
    string? ReadInput(string? prompt = null);
}

public class ConsoleDisplayer : IDisplayer
{
    public void Display(string line) => Console.WriteLine(line);

    public void Display(IDisplayable displayable) => Console.WriteLine(displayable.Render());

    public string? ReadInput(string? prompt = null)
    {
        if (!string.IsNullOrEmpty(prompt))
        {
            Console.Write(prompt);
        }
        return Console.ReadLine();
    }
}

public class CharacterDto(Character character) : IDisplayable
{
    public int Id { get; init; } = character.Id;
    public string Name { get; init; } = character.Name;
    public string ClassName { get; init; } = character.GetType().Name;
    public int Health { get; init; } = character.Health;
    public int MaxHealth { get; init; } = character.MaxHealth;
    public int TotalAttack { get; init; } = character.TotalAttack;
    public int TotalDefense { get; init; } = character.TotalDefense;
    public List<(int Id, string Name)> ItemNames { get; init; } =
        character.Inventory.Select(item => (item.Id, item.Name)).ToList();
    public List<(int Id, string Name)> AbilityNames { get; init; } =
        character.Abilities.Select(ab => (ab.Id, ab.Name)).ToList();

    public string Render()
    {
        if (Health <= 0)
            return $"Char [ID:{Id}]: {Name} ({ClassName}) is out of fight.";

        var sb = new StringBuilder();
        sb.AppendLine($"[ID:{Id}] {Name} [{ClassName}] | HP: {Health}/{MaxHealth} | ATK: {TotalAttack} | DEF: {TotalDefense}");
        sb.AppendLine("\tCurrent active items:");
        if (ItemNames.Count == 0) sb.AppendLine("\t\tNone");
        else foreach (var pair in ItemNames) sb.AppendLine($"\t\t{pair.Id}: {pair.Name}");

        sb.AppendLine("\tCurrent available abilities:");
        if (AbilityNames.Count == 0) sb.AppendLine("\t\tNone");
        else foreach (var pair in AbilityNames) sb.AppendLine($"\t\t{pair.Id}: {pair.Name}");

        return sb.ToString().TrimEnd();
    }
}
