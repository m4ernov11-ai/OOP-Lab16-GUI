using System.Text;
using System.Text.Json;

namespace Lab5.Core.Business;

// ============================================================================
// ТЕМА 2: ПОКРОКОВА ТЕКСТОВА ГРА ЗА UML-ДІАГРАМОЮ (Game, GameConfig, Turn, Combatant)
// ============================================================================

public enum CombatActionType
{
    PhysicalAttack,
    MagicAttack,
    Heal
}

public sealed class Combatant
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Team { get; set; } // "Player" або "Enemy"
    public double Hp { get; set; }
    public double MaxHp { get; set; }
    public double PhysicalAttack { get; set; }
    public double MagicAttack { get; set; }
    public double Armor { get; set; }
    public double PhysicalResist { get; set; }
    public double MagicResist { get; set; }
    public double ResistPenetration { get; set; }
    public double ProficiencyBonus { get; set; } = 1.15;
    public int Speed { get; set; }
    public int ActionGauge { get; set; }

    public bool IsAlive => Hp > 0;
    public Combatant() { Id = string.Empty; Name = string.Empty; Team = "Player"; }

    public Combatant(string id, string name, string team, double maxHp, double physAtk, double magAtk,
        double armor, double physRes, double magRes, int speed)
    {
        Id = id;
        Name = name;
        Team = team;
        MaxHp = maxHp;
        Hp = maxHp;
        PhysicalAttack = physAtk;
        MagicAttack = magAtk;
        Armor = armor;
        PhysicalResist = physRes;
        MagicResist = magRes;
        Speed = Math.Max(10, speed);
    }

    public static Combatant FromProfile(CharacterProfile p, string team = "Player") =>
        new(p.Id, p.Name, team, p.MaxHp, p.PhysicalAttack, p.MagicAttack,
            p.Armor, p.PhysicalResist, p.MagicResist, p.Speed);
}

public sealed record Turn(
    int TurnNumber,
    string ActorName,
    string TargetName,
    CombatActionType Action,
    double ValueApplied,
    double TargetRemainingHp,
    string Summary
);

public sealed class GameConfig
{
    public string SessionName { get; set; } = "Main Campaign";
    public int ActionThreshold { get; set; } = 100;
    public int CurrentRound { get; set; } = 1;
    public List<Combatant> Combatants { get; set; } = new();
}

public sealed class TurnBasedGame
{
    public GameConfig Config { get; private set; }
    private readonly List<Turn> _turnHistory = new();

    public IReadOnlyList<Turn> TurnHistory => _turnHistory.AsReadOnly();
    public bool IsFinished => !Config.Combatants.Any(c => c.Team == "Player" && c.IsAlive)
                           || !Config.Combatants.Any(c => c.Team != "Player" && c.IsAlive);

    public TurnBasedGame(GameConfig? config = null)
    {
        Config = config ?? CreateDefaultConfig();
    }

    public static GameConfig CreateDefaultConfig()
    {
        var cfg = new GameConfig { SessionName = "Abyssal Trial" };
        cfg.Combatants.Add(new Combatant("hero_1", "Keqing", "Player", 130, 34, 28, 10, 0.12, 0.15, speed: 200));
        cfg.Combatants.Add(new Combatant("enemy_1", "Ruin Guard", "Enemy", 180, 30, 12, 14, 0.25, 0.10, speed: 100));
        return cfg;
    }

    /// <summary>
    /// Завантаження нового персонажа з CharacterProfile у поточну сесію гри
    /// </summary>
    public void LoadCharacterFromProfile(CharacterProfile profile, string team = "Player")
    {
        Config.Combatants.Add(Combatant.FromProfile(profile, team));
    }

    /// <summary>
    /// Визначає наступного учасника за шкалою швидкості (Speed).
    /// Персонаж зі швидкістю 200 отримує 2 ходи на 1 хід противника зі швидкістю 100.
    /// </summary>
    public Combatant? GetNextReadyCombatant()
    {
        var alive = Config.Combatants.Where(c => c.IsAlive).ToList();
        if (alive.Count == 0) return null;

        while (true)
        {
            var ready = alive
                .Where(c => c.ActionGauge >= Config.ActionThreshold)
                .OrderByDescending(c => c.ActionGauge)
                .ThenByDescending(c => c.Speed)
                .FirstOrDefault();

            if (ready is not null)
                return ready;

            foreach (var c in alive)
                c.ActionGauge += c.Speed;
        }
    }

    /// <summary>
    /// Виконує один покроковий хід гравця або AI та записує його в історію
    /// </summary>
    public Turn ExecuteStep(CombatActionType? forcedAction = null)
    {
        var actor = GetNextReadyCombatant()
            ?? throw new InvalidOperationException("No alive combatants remaining.");

        actor.ActionGauge -= Config.ActionThreshold;

        var enemies = Config.Combatants.Where(c => c.IsAlive && c.Team != actor.Team).ToList();
        var target = enemies.FirstOrDefault() ?? actor;

        CombatActionType action = forcedAction ?? ChooseDefaultAction(actor);
        int stepNum = _turnHistory.Count + 1;
        Turn turn;

        if (action == CombatActionType.Heal)
        {
            double healAmt = Math.Round(actor.MagicAttack * 0.85, 2);
            actor.Hp = Math.Min(actor.MaxHp, Math.Round(actor.Hp + healAmt, 2));
            turn = new Turn(stepNum, actor.Name, actor.Name, action, healAmt, actor.Hp,
                $"Turn #{stepNum}: {actor.Name} (SPD {actor.Speed}) heals self for +{healAmt} HP (HP: {actor.Hp}/{actor.MaxHp}).");
        }
        else if (action == CombatActionType.MagicAttack)
        {
            double dmg = DamageCalculator.CalculateMagicDamage(new MagicAttackParams(
                FlatDamage: actor.MagicAttack,
                TargetMagicResist: target.MagicResist,
                ResistPenetration: actor.ResistPenetration,
                FlatBonus: 6.0,
                ProficiencyBonus: actor.ProficiencyBonus,
                AbilityDamageDebuff: 0.05));

            target.Hp = Math.Max(0, Math.Round(target.Hp - dmg, 2));
            turn = new Turn(stepNum, actor.Name, target.Name, action, dmg, target.Hp,
                $"Turn #{stepNum}: {actor.Name} (SPD {actor.Speed}) casts Magic on {target.Name} for {dmg} DMG (HP: {target.Hp}/{target.MaxHp}).");
        }
        else
        {
            double dmg = DamageCalculator.CalculatePhysicalDamage(new PhysicalAttackParams(
                BaseDamage: actor.PhysicalAttack,
                TargetArmor: target.Armor,
                TargetResistance: target.PhysicalResist));

            target.Hp = Math.Max(0, Math.Round(target.Hp - dmg, 2));
            turn = new Turn(stepNum, actor.Name, target.Name, action, dmg, target.Hp,
                $"Turn #{stepNum}: {actor.Name} (SPD {actor.Speed}) strikes {target.Name} for {dmg} PHYS DMG (HP: {target.Hp}/{target.MaxHp}).");
        }

        _turnHistory.Add(turn);
        return turn;
    }

    private static CombatActionType ChooseDefaultAction(Combatant actor)
    {
        if (actor.Hp < actor.MaxHp * 0.35 && actor.MagicAttack >= 20)
            return CombatActionType.Heal;
        return actor.MagicAttack > actor.PhysicalAttack
            ? CombatActionType.MagicAttack
            : CombatActionType.PhysicalAttack;
    }

    public string FormatTurnHistory()
    {
        if (_turnHistory.Count == 0) return "(No turns executed yet)";
        var sb = new StringBuilder();
        foreach (var t in _turnHistory)
            sb.AppendLine(t.Summary);
        return sb.ToString().TrimEnd();
    }

    public void SaveState(string filePath)
    {
        string json = JsonSerializer.Serialize(Config, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(filePath, json, Encoding.UTF8);
    }

    public void LoadState(string filePath)
    {
        string json = File.ReadAllText(filePath, Encoding.UTF8);
        Config = JsonSerializer.Deserialize<GameConfig>(json) ?? CreateDefaultConfig();
        _turnHistory.Clear();
    }
}
