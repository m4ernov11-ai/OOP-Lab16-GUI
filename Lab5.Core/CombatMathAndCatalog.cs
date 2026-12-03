using System.Text.Json;

namespace Lab5.Core.Business;

// ============================================================================
// 1. МАТЕМАТИЧНІ ФОРМУЛИ РОЗРАХУНКУ ШКОДИ (ТЗ Практичного заняття №14)
// ============================================================================

public sealed record PhysicalAttackParams(
    double BaseDamage,
    double TargetArmor,
    double TargetResistance // 0.0 .. 1.0 (наприклад, 0.25 = 25% резисту)
);

public sealed record MagicAttackParams(
    double FlatDamage,
    double TargetMagicResist, // res_tgt (0.0 .. 1.0)
    double ResistPenetration, // res_pen (0.0 .. 1.0)
    double FlatBonus,         // bonus_flat
    double ProficiencyBonus,  // bonus_prof (множник від майстерності/характеристики, напр. 1.2)
    double AbilityDamageDebuff // dmg_ability (зменшення ефективності здібності, напр. 0.1)
);

public static class DamageCalculator
{
    /// <summary>
    /// Формула фізичної шкоди:
    /// dmg_phys = max(0, Damage - Armor) * (1 - Resist)
    /// </summary>
    public static double CalculatePhysicalDamage(PhysicalAttackParams p)
    {
        double clampedResist = Math.Clamp(p.TargetResistance, 0.0, 1.0);
        double mitigated = Math.Max(0.0, p.BaseDamage - p.TargetArmor);
        double finalDamage = mitigated * (1.0 - clampedResist);
        return Math.Round(finalDamage, 2);
    }

    /// <summary>
    /// Формула магічної шкоди (ігнорує броню, враховує пробиття резисту та модифікатори):
    /// dmg_magic = (dmg_flat * max(0, 1 - res_tgt + res_pen) + bonus_flat) * max(0, bonus_prof - dmg_ability)
    /// </summary>
    public static double CalculateMagicDamage(MagicAttackParams p)
    {
        double resistMultiplier = Math.Max(0.0, 1.0 - p.TargetMagicResist + p.ResistPenetration);
        double basePlusBonus = (p.FlatDamage * resistMultiplier) + p.FlatBonus;
        double profMultiplier = Math.Max(0.0, p.ProficiencyBonus - p.AbilityDamageDebuff);
        double finalDamage = basePlusBonus * profMultiplier;
        return Math.Round(finalDamage, 2);
    }
}

// ============================================================================
// 2. ТЕМА 1: КАТАЛОГ ПЕРСОНАЖІВ — Профіль, Парсер JSON та ViewModel для GUI
// ============================================================================

public sealed class CharacterProfile
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string ElementOrClass { get; init; } = "Physical";
    public string WeaponType { get; init; } = "Sword";
    public int Rarity { get; init; } = 4;
    public string Description { get; init; } = string.Empty;
    public string PortraitUrl { get; init; } = string.Empty;

    // Базові бойові характеристики профілю
    public double MaxHp { get; init; } = 120;
    public double PhysicalAttack { get; init; } = 28;
    public double MagicAttack { get; init; } = 24;
    public double Armor { get; init; } = 8;
    public double PhysicalResist { get; init; } = 0.10;
    public double MagicResist { get; init; } = 0.15;
    public int Speed { get; init; } = 100;
}

/// <summary>
/// Модель представлення (ViewModel) для графічного інтерфейсу (GUI)
/// </summary>
public sealed record CharacterViewModel(
    string Id,
    string DisplayName,
    string Subtitle,
    string ElementBadge,
    string RarityStars,
    string StatsSummary,
    string PortraitUrl,
    string Bio
);

public static class CharacterCatalogParser
{
    /// <summary>
    /// Парсить JSON-відповідь API (у форматі genshin.jmp.blue або локального каталогу)
    /// у модель CharacterProfile.
    /// </summary>
    public static CharacterProfile ParseFromJson(string json, string? fallbackId = null)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        string id = ReadString(root, "id") ?? fallbackId ?? Guid.NewGuid().ToString("N")[..6];
        string name = ReadString(root, "name") ?? "Unknown Hero";
        string title = ReadString(root, "title") ?? "Adventurer";
        string vision = ReadString(root, "vision") ?? ReadString(root, "element") ?? "Neutral";
        string weapon = ReadString(root, "weapon") ?? "Blade";
        int rarity = root.TryGetProperty("rarity", out var rProp) && rProp.ValueKind == JsonValueKind.Number
            ? rProp.GetInt32()
            : 4;
        string desc = ReadString(root, "description") ?? "No description available.";
        string portrait = ReadString(root, "portraitUrl")
            ?? $"https://jmp.blue{id.ToLowerInvariant()}/icon-big";

        // Розрахунок базових характеристик на основі стихії та рідкості
        bool isCaster = vision.Equals("Electro", StringComparison.OrdinalIgnoreCase)
                     || vision.Equals("Pyro", StringComparison.OrdinalIgnoreCase)
                     || vision.Equals("Hydro", StringComparison.OrdinalIgnoreCase)
                     || vision.Equals("Cryo", StringComparison.OrdinalIgnoreCase)
                     || vision.Equals("Mage", StringComparison.OrdinalIgnoreCase);

        double rarityMult = rarity >= 5 ? 1.2 : 1.0;

        return new CharacterProfile
        {
            Id = id,
            Name = name,
            Title = title,
            ElementOrClass = vision,
            WeaponType = weapon,
            Rarity = rarity,
            Description = desc,
            PortraitUrl = portrait,
            MaxHp = Math.Round(110 * rarityMult, 1),
            PhysicalAttack = Math.Round((isCaster ? 18 : 32) * rarityMult, 1),
            MagicAttack = Math.Round((isCaster ? 35 : 16) * rarityMult, 1),
            Armor = isCaster ? 5 : 12,
            PhysicalResist = isCaster ? 0.08 : 0.18,
            MagicResist = isCaster ? 0.22 : 0.10,
            Speed = weapon.Equals("Bow", StringComparison.OrdinalIgnoreCase) || weapon.Equals("Sword", StringComparison.OrdinalIgnoreCase)
                ? 135
                : 100
        };
    }

    public static CharacterViewModel ToViewModel(CharacterProfile profile)
    {
        string stars = new string('★', Math.Clamp(profile.Rarity, 1, 5));
        string stats = $"HP: {profile.MaxHp} | PHYS: {profile.PhysicalAttack} | MAG: {profile.MagicAttack} | ARM: {profile.Armor} | SPD: {profile.Speed}";
        return new CharacterViewModel(
            Id: profile.Id,
            DisplayName: profile.Name,
            Subtitle: $"{profile.Title} ({profile.WeaponType})",
            ElementBadge: $"[{profile.ElementOrClass.ToUpperInvariant()}]",
            RarityStars: stars,
            StatsSummary: stats,
            PortraitUrl: profile.PortraitUrl,
            Bio: profile.Description
        );
    }

    private static string? ReadString(JsonElement el, string propName)
    {
        if (el.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.String)
            return prop.GetString();
        return null;
    }
}
