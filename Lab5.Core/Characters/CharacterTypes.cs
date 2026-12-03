namespace Lab5.Core.Characters;

public class Warrior : Character
{
    public Warrior(string name) : base(name, 150, 20, 10) { }
}

public class Mage : Character
{
    public Mage(string name) : base(name, 90, 30, 4) { }
}

public class Archer : Character
{
    public Archer(string name) : base(name, 110, 24, 6) { }
}
