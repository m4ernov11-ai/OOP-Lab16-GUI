using Lab5.Core.Characters;
using Lab5.Core.Text;

namespace Lab5.Core.Behavioral;

// ============================================================================
// 1. ПАТЕРН ЗБЕРІГАЧ (Memento) — інкапсульовані знімки стану персонажа
// ============================================================================

public sealed class CharacterMemento
{
    internal int Health { get; }
    internal IReadOnlyList<Item> Inventory { get; }
    internal IReadOnlyList<Ability> Abilities { get; }
    public string Label { get; }
    public DateTime CreatedAt { get; }

    internal CharacterMemento(Character character, string label)
    {
        Label = label;
        CreatedAt = DateTime.Now;
        Health = character.Health;
        Inventory = character.Inventory.ToList();
        Abilities = character.Abilities.ToList();
    }
}

public class CharacterCaretaker
{
    private readonly Dictionary<string, CharacterMemento> _snapshots = new(StringComparer.OrdinalIgnoreCase);

    public CharacterMemento CreateSnapshot(Character character, string label)
    {
        var memento = new CharacterMemento(character, label);
        _snapshots[label] = memento;
        return memento;
    }

    public bool RestoreSnapshot(Character character, string label)
    {
        if (!_snapshots.TryGetValue(label, out var memento))
            return false;

        // Відновлюємо здоров'я через публічний контракт персонажа без порушення інкапсуляції
        int diff = memento.Health - character.Health;
        if (diff > 0) character.Heal(diff);
        else if (diff < 0) character.TakeDamage((-diff) + character.TotalDefense);

        return true;
    }

    public IReadOnlyCollection<string> GetSnapshotLabels() => _snapshots.Keys;
}

// ============================================================================
// 2. ПАТЕРН СТАН (State) — поведінка персонажа залежно від рівня здоров'я
// ============================================================================

public interface ICharacterCombatState
{
    string StateName { get; }
    int ModifyOutgoingDamage(int baseAttack);
}

public class EnragedCombatState : ICharacterCombatState
{
    public string StateName => "Enraged (HP > 70%)";
    public int ModifyOutgoingDamage(int baseAttack) => (int)Math.Round(baseAttack * 1.25);
}

public class BalancedCombatState : ICharacterCombatState
{
    public string StateName => "Balanced (30% - 70% HP)";
    public int ModifyOutgoingDamage(int baseAttack) => baseAttack;
}

public class WeakenedCombatState : ICharacterCombatState
{
    public string StateName => "Weakened (HP < 30%)";
    public int ModifyOutgoingDamage(int baseAttack) => Math.Max(1, (int)Math.Round(baseAttack * 0.75));
}

public static class CharacterStateResolver
{
    public static ICharacterCombatState ResolveState(Character character)
    {
        double ratio = (double)character.Health / character.MaxHealth;
        if (ratio > 0.70) return new EnragedCombatState();
        if (ratio >= 0.30) return new BalancedCombatState();
        return new WeakenedCombatState();
    }
}

// ============================================================================
// 3. ПАТЕРН СПОСТЕРІГАЧ (Observer) — підписка на події бою та зміни стану
// ============================================================================

public interface IBattleObserver
{
    void OnBattleEvent(string eventMessage);
}

public class CombatLogObserver : IBattleObserver
{
    private readonly List<string> _logs = new();
    public IReadOnlyList<string> Logs => _logs.AsReadOnly();

    public void OnBattleEvent(string eventMessage) =>
        _logs.Add($"[{DateTime.Now:HH:mm:ss}] {eventMessage}");
}

// ============================================================================
// 4. ПАТЕРН ПОСЕРЕДНИК (Mediator) — децентралізація взаємодії між персонажами
// ============================================================================

public interface IBattleMediator
{
    void Register(Character participant);
    void Subscribe(IBattleObserver observer);
    string ExecuteAttack(string attackerName, string targetName);
}

public class BattleArenaMediator : IBattleMediator
{
    private readonly Dictionary<string, Character> _participants = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<IBattleObserver> _observers = new();

    public void Register(Character participant) => _participants[participant.Name] = participant;

    public void Subscribe(IBattleObserver observer) => _observers.Add(observer);

    private void Notify(string message)
    {
        foreach (var observer in _observers)
            observer.OnBattleEvent(message);
    }

    public string ExecuteAttack(string attackerName, string targetName)
    {
        if (!_participants.TryGetValue(attackerName, out var attacker) ||
            !_participants.TryGetValue(targetName, out var target))
        {
            return "Participant not found in mediator arena.";
        }

        var state = CharacterStateResolver.ResolveState(attacker);
        int modifiedAttack = state.ModifyOutgoingDamage(attacker.TotalAttack);
        string dmgReport = target.TakeDamage(modifiedAttack);

        string summary = $"{attacker.Name} [{state.StateName}] attacks via Mediator -> {dmgReport}";
        Notify(summary);

        if (!target.IsAlive)
            Notify($"{target.Name} has been defeated!");

        return summary;
    }
}

// ============================================================================
// 5. ПАТЕРН ВІДВІДУВАЧ (Visitor) — обхід різнорідного дерева тексту
// ============================================================================

public interface ITextElementVisitor
{
    void VisitRoot(Root root);
    void VisitHeading(Heading heading);
    void VisitParagraph(Paragraph paragraph);
    void VisitLink(Link link);
    void VisitImage(Image image);
}

public static class TextTreeWalker
{
    public static void Accept(this IText node, ITextElementVisitor visitor)
    {
        switch (node)
        {
            case Root r:
                visitor.VisitRoot(r);
                foreach (var child in r.Children) child.Accept(visitor);
                break;
            case Heading h:
                visitor.VisitHeading(h);
                foreach (var child in h.Children) child.Accept(visitor);
                break;
            case Paragraph p:
                visitor.VisitParagraph(p);
                break;
            case Link l:
                visitor.VisitLink(l);
                break;
            case Image img:
                visitor.VisitImage(img);
                break;
        }
    }
}

public class DocumentStatisticsVisitor : ITextElementVisitor
{
    public int HeadingsCount { get; private set; }
    public int ParagraphsCount { get; private set; }
    public int LinksCount { get; private set; }
    public int ImagesCount { get; private set; }
    public int TotalWords { get; private set; }

    public void VisitRoot(Root root) => CountWords(root.Name);

    public void VisitHeading(Heading heading)
    {
        HeadingsCount++;
        CountWords(heading.Name);
    }

    public void VisitParagraph(Paragraph paragraph)
    {
        ParagraphsCount++;
        CountWords(paragraph.Render(false));
    }

    public void VisitLink(Link link)
    {
        LinksCount++;
        CountWords(link.Name);
    }

    public void VisitImage(Image image)
    {
        ImagesCount++;
        CountWords(image.Name);
    }

    private void CountWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        TotalWords += text.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    public string GetReport() =>
        $"Document Stats (Visitor): Headings={HeadingsCount}, Paragraphs={ParagraphsCount}, Links={LinksCount}, Images={ImagesCount}, Words={TotalWords}";
}
