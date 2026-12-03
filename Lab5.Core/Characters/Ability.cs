namespace Lab5.Core.Characters;

public class Ability
{
    private static int _nextId = 1;
    public int Id { get; set; }
    public string Name { get; }
    public int Power { get; }
    public string AllowedClass { get; }

    public Ability(string name, int power, string allowedClass = "Any", int? customId = null)
    {
        Id = customId ?? _nextId++;
        if (customId.HasValue && customId.Value >= _nextId) _nextId = customId.Value + 1;
        Name = name;
        Power = Math.Max(0, power);
        AllowedClass = allowedClass;
    }

    public override string ToString() => $"[ID:{Id}] {Name} (Power: {Power}, For: {AllowedClass})";
}
