using System.Text.Json;
using System.Text.Json.Serialization;
using Lab5.Core.Characters;
using Lab5.Core.Text;

namespace Lab5.Infra.Data;

public record CharacterData(int Id, string Name, string ClassName, int Health, int MaxHealth, int BaseAttack, int BaseDefense);
public record ItemData(int Id, string Name, int AttackBonus, int DefenseBonus, string AllowedClass);
public record AbilityData(int Id, string Name, int Power, string AllowedClass);
public record CharacterItems(int Id, int CharacterId, int ItemId);
public record CharacterAbilities(int Id, int CharacterId, int AbilityId);

public record TextNodeData(string NodeType, string Name, int Rank, string? Content, string? Extra, List<TextNodeData> Children);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(CharacterSave), "characters")]
[JsonDerivedType(typeof(TextSave), "text")]
public abstract class SaveBase
{
    public string SaveName { get; set; } = string.Empty;
    public DateTime LastModified { get; set; } = DateTime.Now;
}

public class CharacterSave : SaveBase
{
    public List<CharacterData> Characters { get; set; } = new();
    public List<ItemData> Items { get; set; } = new();
    public List<AbilityData> Abilities { get; set; } = new();
    public List<CharacterItems> EquippedItems { get; set; } = new();
    public List<CharacterAbilities> LearnedAbilities { get; set; } = new();
}

public class TextSave : SaveBase
{
    public TextNodeData? TextRoot { get; set; }
}

public class Repository
{
    public DateTime LastModified { get; set; } = DateTime.Now;
    public Dictionary<string, List<SaveBase>> Saves { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class JsonRepositoryStorage(string filePath = "repository.json")
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public Repository LoadRepository()
    {
        if (!File.Exists(filePath)) return new Repository();
        string json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<Repository>(json, Options) ?? new Repository();
    }

    public void SaveToSlot(string systemKey, SaveBase save)
    {
        var repo = LoadRepository();
        if (!repo.Saves.ContainsKey(systemKey))
        {
            repo.Saves[systemKey] = new List<SaveBase>();
        }
        repo.Saves[systemKey].RemoveAll(s => s.SaveName.Equals(save.SaveName, StringComparison.OrdinalIgnoreCase));
        repo.Saves[systemKey].Add(save);
        repo.LastModified = DateTime.Now;

        File.WriteAllText(filePath, JsonSerializer.Serialize(repo, Options));
    }

    public T? LoadFromSlot<T>(string systemKey, string saveName) where T : SaveBase
    {
        var repo = LoadRepository();
        if (!repo.Saves.TryGetValue(systemKey, out var list)) return null;
        return list.OfType<T>().FirstOrDefault(s => s.SaveName.Equals(saveName, StringComparison.OrdinalIgnoreCase));
    }

    public List<string> GetSaveNames(string systemKey)
    {
        var repo = LoadRepository();
        if (!repo.Saves.TryGetValue(systemKey, out var list)) return new List<string>();
        return list.Select(s => $"{s.SaveName} ({s.LastModified:yyyy-MM-dd HH:mm})").ToList();
    }
}

public static class StateMapper
{
    public static CharacterSave ToCharacterSave(string saveName, IEnumerable<Character> chars, IEnumerable<Item> items, IEnumerable<Ability> abilities)
    {
        var save = new CharacterSave { SaveName = saveName, LastModified = DateTime.Now };
        int linkId = 1;
        foreach (var c in chars)
        {
            save.Characters.Add(new CharacterData(c.Id, c.Name, c.GetType().Name, c.Health, c.MaxHealth, c.BaseAttack, c.BaseDefense));
            foreach (var it in c.Inventory) save.EquippedItems.Add(new CharacterItems(linkId++, c.Id, it.Id));
            foreach (var ab in c.Abilities) save.LearnedAbilities.Add(new CharacterAbilities(linkId++, c.Id, ab.Id));
        }
        save.Items = items.Select(i => new ItemData(i.Id, i.Name, i.AttackBonus, i.DefenseBonus, i.AllowedClass)).ToList();
        save.Abilities = abilities.Select(a => new AbilityData(a.Id, a.Name, a.Power, a.AllowedClass)).ToList();
        return save;
    }

    public static (List<Character> Chars, List<Item> Items, List<Ability> Abilities) FromCharacterSave(CharacterSave save)
    {
        var itemMap = new Dictionary<int, Item>();
        foreach (var i in save.Items) itemMap[i.Id] = new Item(i.Name, i.AttackBonus, i.DefenseBonus, i.AllowedClass);

        var abMap = new Dictionary<int, Ability>();
        foreach (var a in save.Abilities) abMap[a.Id] = new Ability(a.Name, a.Power, a.AllowedClass, a.Id);

        var charMap = new Dictionary<int, Character>();
        foreach (var cd in save.Characters)
        {
            Character c = cd.ClassName.ToLowerInvariant() switch
            {
                "mage" => new Mage(cd.Name),
                "archer" => new Archer(cd.Name),
                _ => new Warrior(cd.Name)
            };
            int dmg = c.MaxHealth - cd.Health;
            if (dmg > 0) c.TakeDamage(dmg + c.TotalDefense);
            charMap[cd.Id] = c;
        }

        foreach (var link in save.EquippedItems)
            if (charMap.TryGetValue(link.CharacterId, out var c) && itemMap.TryGetValue(link.ItemId, out var it))
                c.EquipItem(it);

        foreach (var link in save.LearnedAbilities)
            if (charMap.TryGetValue(link.CharacterId, out var c) && abMap.TryGetValue(link.AbilityId, out var ab))
                c.LearnAbility(ab);

        return (charMap.Values.ToList(), itemMap.Values.ToList(), abMap.Values.ToList());
    }

    public static TextNodeData ToTextData(IText node)
    {
        if (node is Root r)
            return new TextNodeData("Root", r.Name, 0, null, null, r.Children.Select(ToTextData).ToList());
        if (node is Heading h)
            return new TextNodeData("Heading", h.Name, h.Rank, null, null, h.Children.Select(ToTextData).ToList());
        return new TextNodeData("Paragraph", node.Name, 0, node.Render(false), null, new List<TextNodeData>());
    }

    public static Root FromTextData(TextNodeData data)
    {
        var root = new Root(data.Name);
        foreach (var child in data.Children) AddRestoredChild(root, child);
        return root;
    }

    private static void AddRestoredChild(Container parent, TextNodeData data)
    {
        if (data.NodeType == "Heading")
        {
            var h = new Heading(data.Name, data.Rank, parent);
            parent.AddChild(h);
            foreach (var c in data.Children) AddRestoredChild(h, c);
        }
        else
        {
            parent.AddChild(new Paragraph(data.Name, data.Content ?? string.Empty));
        }
    }
}
