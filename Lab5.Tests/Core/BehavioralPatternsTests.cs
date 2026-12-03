using Lab5.Core.Behavioral;
using Lab5.Core.Characters;
using Lab5.Core.Text;
using Xunit;

namespace Lab5.Tests.Core;

public class BehavioralPatternsTests
{
    [Fact]
    public void Memento_SavesAndRestoresCharacterHealthSnapshot()
    {
        // Arrange
        var hero = new Warrior("Arthur");
        var caretaker = new CharacterCaretaker();
        caretaker.CreateSnapshot(hero, "before_boss");

        // Act
        hero.TakeDamage(50);
        Assert.True(hero.Health < hero.MaxHealth);
        bool restored = caretaker.RestoreSnapshot(hero, "before_boss");

        // Assert
        Assert.True(restored);
        Assert.Equal(hero.MaxHealth, hero.Health);
    }

    [Fact]
    public void State_ChangesAttackModifierBasedOnHealthThreshold()
    {
        // Arrange
        var hero = new Warrior("Leon");

        // Act & Assert (HP > 70% -> Enraged)
        var initialState = CharacterStateResolver.ResolveState(hero);
        Assert.IsType<EnragedCombatState>(initialState);
        Assert.True(initialState.ModifyOutgoingDamage(100) > 100);

        // Act & Assert (HP < 30% -> Weakened)
        hero.TakeDamage(hero.MaxHealth - 5);
        var lowHpState = CharacterStateResolver.ResolveState(hero);
        Assert.IsType<WeakenedCombatState>(lowHpState);
        Assert.True(lowHpState.ModifyOutgoingDamage(100) < 100);
    }

    [Fact]
    public void MediatorAndObserver_CoordinateBattleAndNotifySubscribers()
    {
        // Arrange
        var attacker = new Warrior("Diluc");
        var defender = new Mage("Mona");
        var mediator = new BattleArenaMediator();
        var logObserver = new CombatLogObserver();

        mediator.Register(attacker);
        mediator.Register(defender);
        mediator.Subscribe(logObserver);

        // Act
        string report = mediator.ExecuteAttack("Diluc", "Mona");

        // Assert
        Assert.Contains("via Mediator", report);
        Assert.Single(logObserver.Logs);
        Assert.Contains("Diluc", logObserver.Logs[0]);
    }

    [Fact]
    public void Visitor_TraversesDocumentTreeAndCollectsStatistics()
    {
        // Arrange
        Root doc = new DocumentBuilder("Behavioral Patterns")
            .AddSection("Overview")
                .AddParagraph("p1", "Visitor separates algorithms from object structure.")
                .AddLink("l1", "Docs", "https://example.com")
            .EndSection()
            .Build();

        var visitor = new DocumentStatisticsVisitor();

        // Act
        doc.Accept(visitor);

        // Assert
        Assert.Equal(1, visitor.HeadingsCount);
        Assert.Equal(1, visitor.ParagraphsCount);
        Assert.Equal(1, visitor.LinksCount);
        Assert.True(visitor.TotalWords >= 8);
    }
}
