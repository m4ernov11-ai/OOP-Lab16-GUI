namespace Lab5.Core.Characters;

public abstract class Character
{
    private static int _nextId = 1;
    private readonly List<Item> _inventory = new();
    private readonly List<Ability> _abilities = new();

    public int Id { get; }
    public string Name { get; }
    public int Health { get; private set; }
    public int MaxHealth { get; }
    public int BaseAttack { get; }
    public int BaseDefense { get; }
    public IReadOnlyList<Item> Inventory => _inventory.AsReadOnly();
    public IReadOnlyList<Ability> Abilities => _abilities.AsReadOnly();
    public int TotalAttack => BaseAttack + _inventory.Sum(i => i.AttackBonus);
    public int TotalDefense => BaseDefense + _inventory.Sum(i => i.DefenseBonus);
    public bool IsAlive => Health > 0;

    protected Character(string name, int maxHealth, int baseAttack, int baseDefense)
    {
        Id = _nextId++;
        Name = name;
        MaxHealth = Math.Max(1, maxHealth);
        Health = MaxHealth;
        BaseAttack = Math.Max(0, baseAttack);
        BaseDefense = Math.Max(0, baseDefense);
    }

    public string EquipItem(Item item)
    {
        _inventory.Add(item);
        return $"{Name} equipped {item.Name}.";
    }

    public string LearnAbility(Ability ability)
    {
        _abilities.Add(ability);
        return $"{Name} learned ability '{ability.Name}' [ID:{ability.Id}].";
    }

    public string Heal(int amount)
    {
        int valid = Math.Max(0, amount);
        int old = Health;
        Health = Math.Min(MaxHealth, Health + valid);
        return $"{Name} healed for {Health - old} HP (HP: {Health}/{MaxHealth}).";
    }

    public string Attack(Character target)
    {
        string dmg = target.TakeDamage(TotalAttack);
        return $"{Name} attacks {target.Name}! {dmg}";
    }

    public string UseAbility(Ability ability, Character target)
    {
        string dmg = target.TakeDamage(TotalAttack + ability.Power);
        return $"{Name} uses '{ability.Name}' on {target.Name}! {dmg}";
    }

    public string TakeDamage(int rawDamage)
    {
        int final = Math.Max(1, rawDamage - TotalDefense);
        Health = Math.Max(0, Health - final);
        return $"{Name} takes {final} damage (HP: {Health}/{MaxHealth}).";
    }

    public string ShortInfo() => $"[ID:{Id}] {Name} ({GetType().Name}) - HP: {Health}/{MaxHealth}";

    public string FullInfo()
    {
        string items = _inventory.Count == 0 ? "None" : string.Join(", ", _inventory.Select(i => i.Name));
        string skills = _abilities.Count == 0 ? "None" : string.Join(", ", _abilities.Select(a => $"{a.Name}[ID:{a.Id}]"));
        return $"[ID:{Id}] {Name} [{GetType().Name}]\n  HP: {Health}/{MaxHealth} | ATK: {TotalAttack} | DEF: {TotalDefense}\n  Items: {items}\n  Abilities: {skills}";
    }
}
