namespace Lab5.Core.Characters;

public class Item
{
    private static int _nextId = 1;
    public int Id { get; }
    public string Name { get; }
    public int AttackBonus { get; }
    public int DefenseBonus { get; }
    public string AllowedClass { get; }

    public Item(string name, int attackBonus, int defenseBonus, string allowedClass = "Any")
    {
        Id = _nextId++;
        Name = name;
        AttackBonus = Math.Max(0, attackBonus);
        DefenseBonus = Math.Max(0, defenseBonus);
        AllowedClass = allowedClass;
    }

    public override string ToString() => $"[ID:{Id}] {Name} (+{AttackBonus} ATK, +{DefenseBonus} DEF, For: {AllowedClass})";
}
