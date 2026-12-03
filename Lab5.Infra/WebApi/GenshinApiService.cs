using System.Text.Json;
using System.Text.Json.Serialization;
using Lab5.Core.Characters;
using Lab5.Core.Text;

namespace Lab5.Infra.WebApi;

public class GenshinTalentDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
}

public class GenshinCharacterResponse
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("vision")]
    public string Vision { get; set; } = string.Empty;

    [JsonPropertyName("weapon")]
    public string Weapon { get; set; } = string.Empty;

    [JsonPropertyName("nation")]
    public string Nation { get; set; } = string.Empty;

    [JsonPropertyName("rarity")]
    public int Rarity { get; set; } = 4;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("skillTalents")]
    public List<GenshinTalentDto> SkillTalents { get; set; } = new();
}

public class GenshinWeaponResponse
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("rarity")]
    public int Rarity { get; set; } = 3;

    [JsonPropertyName("baseAttack")]
    public int BaseAttack { get; set; } = 40;

    [JsonPropertyName("passiveDesc")]
    public string PassiveDesc { get; set; } = string.Empty;
}

public interface IExternalGameApi
{
    Task<List<string>> GetCharacterIdsAsync();
    Task<GenshinCharacterResponse?> GetCharacterAsync(string id);
    Task<List<string>> GetWeaponIdsAsync();
    Task<GenshinWeaponResponse?> GetWeaponAsync(string id);
}

public class GenshinApiClient : IExternalGameApi
{
    private readonly HttpClient _httpClient;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public GenshinApiClient(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        if (_httpClient.BaseAddress is null)
        {
            _httpClient.BaseAddress = new Uri("https://jmp.blue");
        }
    }

    public async Task<List<string>> GetCharacterIdsAsync()
    {
        try
        {
            string json = await _httpClient.GetStringAsync("characters");
            return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? new List<string>();
        }
        catch (Exception)
        {
            return new List<string> { "amber", "barbara", "diluc", "fischl", "ganyu", "hu-tao", "kaeya", "keqing", "lisa", "mona", "raiden", "venti", "xiao", "zhongli" };
        }
    }

    public async Task<GenshinCharacterResponse?> GetCharacterAsync(string id)
    {
        string slug = id.Trim().ToLowerInvariant().Replace(' ', '-');
        try
        {
            string json = await _httpClient.GetStringAsync($"characters/{slug}");
            return JsonSerializer.Deserialize<GenshinCharacterResponse>(json, JsonOptions);
        }
        catch (Exception)
        {
            return GetFallbackCharacter(slug);
        }
    }

    public async Task<List<string>> GetWeaponIdsAsync()
    {
        try
        {
            string json = await _httpClient.GetStringAsync("weapons");
            return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? new List<string>();
        }
        catch (Exception)
        {
            return new List<string> { "amos-bow", "aquila-favonia", "favonius-sword", "jade-cutter", "skyward-harp", "staff-of-homa", "wolfs-gravestone" };
        }
    }

    public async Task<GenshinWeaponResponse?> GetWeaponAsync(string id)
    {
        string slug = id.Trim().ToLowerInvariant().Replace(' ', '-');
        try
        {
            string json = await _httpClient.GetStringAsync($"weapons/{slug}");
            return JsonSerializer.Deserialize<GenshinWeaponResponse>(json, JsonOptions);
        }
        catch (Exception)
        {
            return GetFallbackWeapon(slug);
        }
    }

    private static GenshinCharacterResponse? GetFallbackCharacter(string slug) => slug switch
    {
        "diluc" => new GenshinCharacterResponse
        {
            Name = "Diluc",
            Title = "The Dark Side of Dawn",
            Vision = "Pyro",
            Weapon = "Claymore",
            Nation = "Mondstadt",
            Rarity = 5,
            Description = "The tycoon of a winery empire in Mondstadt, unmatched in every possible way.",
            SkillTalents =
            [
                new GenshinTalentDto { Name = "Tempered Sword", Description = "Performs up to 4 consecutive strikes." },
                new GenshinTalentDto { Name = "Searing Onslaught", Description = "Performs a forward slash that deals Pyro DMG." },
                new GenshinTalentDto { Name = "Dawn", Description = "Releases intense flames to knock back nearby opponents." }
            ]
        },
        "ganyu" => new GenshinCharacterResponse
        {
            Name = "Ganyu",
            Title = "Plenilune Gaze",
            Vision = "Cryo",
            Weapon = "Bow",
            Nation = "Liyue",
            Rarity = 5,
            Description = "The secretary at Yuehai Pavilion. The blood of the qilin, an illuminated beast, flows within her veins.",
            SkillTalents =
            [
                new GenshinTalentDto { Name = "Liutian Archery", Description = "Performs up to 6 consecutive shot strikes with a bow." },
                new GenshinTalentDto { Name = "Trail of the Qilin", Description = "Leaves a single Ice Lotus behind and dashes backward." },
                new GenshinTalentDto { Name = "Celestial Shower", Description = "Coalesces atmospheric frost and snow to summon a Sacred Cryo Pearl." }
            ]
        },
        _ => null
    };

    private static GenshinWeaponResponse? GetFallbackWeapon(string slug) => slug switch
    {
        "wolfs-gravestone" => new GenshinWeaponResponse
        {
            Name = "Wolf's Gravestone",
            Type = "Claymore",
            Rarity = 5,
            BaseAttack = 46,
            PassiveDesc = "Increases Base ATK by 20%."
        },
        "amos-bow" => new GenshinWeaponResponse
        {
            Name = "Amos' Bow",
            Type = "Bow",
            Rarity = 5,
            BaseAttack = 46,
            PassiveDesc = "Increases Normal Attack and Charged Attack DMG by 12%."
        },
        _ => null
    };
}

public static class GenshinModelAdapter
{
    public static Character TranslateCharacter(GenshinCharacterResponse apiChar, Random? rng = null)
    {
        rng ??= Random.Shared;
        string weaponType = apiChar.Weapon.ToLowerInvariant();

        Character character = weaponType switch
        {
            "bow" => new Archer(apiChar.Name),
            "catalyst" => new Mage(apiChar.Name),
            _ => new Warrior(apiChar.Name)
        };

        int rarityBonus = apiChar.Rarity >= 5 ? rng.Next(12, 21) : rng.Next(5, 13);
        character.EquipItem(new Item($"{apiChar.Rarity}★ Vision Resonance ({apiChar.Vision})", rarityBonus, rarityBonus / 2));

        foreach (var talent in apiChar.SkillTalents.Where(t => !string.IsNullOrWhiteSpace(t.Name)).Take(3))
        {
            int power = (apiChar.Rarity >= 5 ? 18 : 12) + rng.Next(1, 8);
            character.LearnAbility(new Ability(talent.Name, power, character.GetType().Name));
        }

        return character;
    }

    public static Item TranslateWeapon(GenshinWeaponResponse apiWeapon)
    {
        string allowed = apiWeapon.Type.ToLowerInvariant() switch
        {
            "bow" => "Archer",
            "catalyst" => "Mage",
            _ => "Warrior"
        };
        int atkBonus = Math.Max(5, apiWeapon.BaseAttack / 3) + (apiWeapon.Rarity * 2);
        int defBonus = apiWeapon.Rarity >= 4 ? 3 : 1;
        return new Item(apiWeapon.Name, atkBonus, defBonus, allowed);
    }

    public static Root BuildStructuredCharacterCard(Character character, GenshinCharacterResponse apiChar)
    {
        var doc = new Root($"Character Profile: {character.Name}");

        var overview = new Heading("Overview & Lore", 0, doc);
        overview.AddChild(new Paragraph("title", $"Title: {(string.IsNullOrWhiteSpace(apiChar.Title) ? "Traveler" : apiChar.Title)} | Vision: {apiChar.Vision} | Rarity: {apiChar.Rarity}★ | Nation: {apiChar.Nation}"));
        overview.AddChild(new Paragraph("desc", string.IsNullOrWhiteSpace(apiChar.Description) ? "No description provided by API." : apiChar.Description));
        doc.AddChild(overview);

        var stats = new Heading("Combat Stats", 0, doc);
        stats.AddChild(new Paragraph("hp_atk_def", $"Class: {character.GetType().Name} | HP: {character.Health}/{character.MaxHealth} | ATK: {character.TotalAttack} | DEF: {character.TotalDefense}"));
        doc.AddChild(stats);

        var equipment = new Heading("Equipped Items", 0, doc);
        if (character.Inventory.Count == 0)
            equipment.AddChild(new Paragraph("no_items", "No items equipped."));
        else
            foreach (var item in character.Inventory)
                equipment.AddChild(new Paragraph($"item_{item.Id}", item.ToString()));
        doc.AddChild(equipment);

        var abilities = new Heading("Learned Abilities", 0, doc);
        if (character.Abilities.Count == 0)
            abilities.AddChild(new Paragraph("no_abilities", "No abilities learned."));
        else
            foreach (var ab in character.Abilities)
                abilities.AddChild(new Paragraph($"ab_{ab.Id}", ab.ToString()));
        doc.AddChild(abilities);

        return doc;
    }
}
