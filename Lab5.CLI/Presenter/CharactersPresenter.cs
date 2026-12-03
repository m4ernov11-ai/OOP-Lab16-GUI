using Lab5.CLI.Commands;
using Lab5.Core.Characters;
using Lab5.Infra.Data;
using Lab5.Infra.Display;
using Lab5.Infra.WebApi;

namespace Lab5.CLI.Presenter;

public static class CharactersPresenter
{
    public static void Configure(CommandEngine engine, IDisplayer displayer, JsonRepositoryStorage storage, IExternalGameApi? api = null)
    {
        api ??= new GenshinApiClient();

        var characters = new List<Character>
        {
            new Warrior("Aragorn"),
            new Mage("Gandalf"),
            new Archer("Legolas")
        };

        var items = new List<Item>
        {
            new Item("Iron Sword", 8, 2, "Warrior"),
            new Item("Elder Staff", 12, 0, "Mage"),
            new Item("Elven Bow", 10, 1, "Archer")
        };

        var abilities = new List<Ability>
        {
            new Ability("Heavy Strike", 15, "Warrior"),
            new Ability("Fireball", 20, "Mage"),
            new Ability("Double Shot", 18, "Archer")
        };

        var apiProfiles = new Dictionary<string, GenshinCharacterResponse>(StringComparer.OrdinalIgnoreCase);

        engine.AddCommand("api", "api <chars|weapons|import|equip> - Interact with remote Genshin API", req =>
        {
            if (req.Args.Count == 0)
            {
                displayer.Display("Usage: api <chars|weapons|import <name>|equip <char> <weapon>>");
                return;
            }

            string sub = req.Args.First().ToLowerInvariant();
            switch (sub)
            {
                case "chars":
                    var charIds = api.GetCharacterIdsAsync().GetAwaiter().GetResult();
                    displayer.Display($"Remote API Characters ({charIds.Count} total): {string.Join(", ", charIds)}");
                    break;

                case "weapons":
                    var weaponIds = api.GetWeaponIdsAsync().GetAwaiter().GetResult();
                    displayer.Display($"Remote API Weapons ({weaponIds.Count} total): {string.Join(", ", weaponIds)}");
                    break;

                case "import":
                    if (req.Args.Count < 2) { displayer.Display("Usage: api import <character_slug>"); return; }
                    string charSlug = req.Args.ElementAt(1);
                    var apiChar = api.GetCharacterAsync(charSlug).GetAwaiter().GetResult();
                    if (apiChar is null || string.IsNullOrWhiteSpace(apiChar.Name))
                    {
                        displayer.Display($"Character '{charSlug}' not found in remote API.");
                        return;
                    }
                    var imported = GenshinModelAdapter.TranslateCharacter(apiChar);
                    characters.Add(imported);
                    apiProfiles[imported.Name] = apiChar;
                    var structuredCard = GenshinModelAdapter.BuildStructuredCharacterCard(imported, apiChar);
                    displayer.Display(structuredCard.Render(showId: false));
                    break;

                case "equip":
                    if (req.Args.Count < 3) { displayer.Display("Usage: api equip <char_name> <weapon_slug>"); return; }
                    var targetChar = FindCharacter(characters, req.Args.ElementAt(1));
                    if (targetChar is null) { displayer.Display($"Local character '{req.Args.ElementAt(1)}' not found."); return; }

                    string weaponSlug = req.Args.ElementAt(2);
                    var apiWeapon = api.GetWeaponAsync(weaponSlug).GetAwaiter().GetResult();
                    if (apiWeapon is null || string.IsNullOrWhiteSpace(apiWeapon.Name))
                    {
                        displayer.Display($"Weapon '{weaponSlug}' not found in remote API.");
                        return;
                    }
                    var item = GenshinModelAdapter.TranslateWeapon(apiWeapon);
                    items.Add(item);
                    displayer.Display(targetChar.EquipItem(item));

                    if (apiProfiles.TryGetValue(targetChar.Name, out var profile))
                    {
                        displayer.Display(GenshinModelAdapter.BuildStructuredCharacterCard(targetChar, profile).Render(false));
                    }
                    break;

                default:
                    displayer.Display("Unknown api subcommand. Use: chars, weapons, import, or equip.");
                    break;
            }
        });

        engine.AddCommand("create", "create <char|item|ability> - Interactive creation dialog", req =>
        {
            if (req.Args.Count == 0) { displayer.Display("Usage: create <char|item|ability>"); return; }

            switch (req.Args.First().ToLowerInvariant())
            {
                case "char":
                    string name = displayer.ReadInput("Enter character name: ")?.Trim() ?? "Hero";
                    string cls = displayer.ReadInput("Choose class (warrior/mage/archer): ")?.Trim().ToLowerInvariant() ?? "warrior";
                    Character created = cls switch { "mage" => new Mage(name), "archer" => new Archer(name), _ => new Warrior(name) };
                    characters.Add(created);
                    displayer.Display($"Created character: {created.ShortInfo()}");
                    break;
                case "item":
                    string itemName = displayer.ReadInput("Enter item name: ")?.Trim() ?? "Sword";
                    int.TryParse(displayer.ReadInput("Enter attack bonus: "), out int atk);
                    int.TryParse(displayer.ReadInput("Enter defense bonus: "), out int def);
                    var item = new Item(itemName, atk, def);
                    items.Add(item);
                    displayer.Display($"Created item: {item}");
                    break;
                case "ability":
                    string abName = displayer.ReadInput("Enter ability name: ")?.Trim() ?? "Strike";
                    int.TryParse(displayer.ReadInput("Enter ability power: "), out int power);
                    var ability = new Ability(abName, power);
                    abilities.Add(ability);
                    displayer.Display($"Created ability: {ability}");
                    break;
            }
        });

        engine.AddCommand("add", "add [--char_id <id/name> --id <id/name>] - Equip item or teach ability", req =>
        {
            string? charKey = req.Options.GetValueOrDefault("--char_id") ?? displayer.ReadInput("Enter character ID or Name: ")?.Trim();
            var character = FindCharacter(characters, charKey);
            if (character is null) { displayer.Display("Character not found."); return; }

            string kind = displayer.ReadInput("What to add? (item/ability): ")?.Trim().ToLowerInvariant() ?? "item";
            string? targetKey = req.Options.GetValueOrDefault("--id") ?? displayer.ReadInput($"Enter {kind} ID or Name: ")?.Trim();

            if (kind == "ability")
            {
                var ab = FindAbility(abilities, targetKey);
                if (ab is null) { displayer.Display("Ability not found."); return; }
                displayer.Display(character.LearnAbility(ab));
            }
            else
            {
                var it = FindItem(items, targetKey);
                if (it is null) { displayer.Display("Item not found."); return; }
                displayer.Display(character.EquipItem(it));
            }
        });

        engine.AddCommand("act", "act <attack|heal|ability> <actor> <target> [--id <id/name>]", req =>
        {
            if (req.Args.Count < 3) { displayer.Display("Usage: act <attack|heal|ability> <actor> <target> [--id <id/name>]"); return; }
            string actionType = req.Args.ElementAt(0).ToLowerInvariant();
            var actor = FindCharacter(characters, req.Args.ElementAt(1));
            var target = FindCharacter(characters, req.Args.ElementAt(2));
            if (actor is null || target is null) { displayer.Display("Actor or target not found."); return; }

            if (actionType == "attack") displayer.Display(actor.Attack(target));
            else if (actionType == "heal") displayer.Display(target.Heal(25));
            else if (actionType == "ability")
            {
                string? abKey = req.Options.GetValueOrDefault("--id");
                var ab = FindAbility(actor.Abilities, abKey) ?? FindAbility(abilities, abKey);
                if (ab is null) { displayer.Display("Ability not found."); return; }
                displayer.Display(actor.UseAbility(ab, target));
            }
        });

        engine.AddCommand("ls", "ls <char|item|ability> [--id <id/name>]", req =>
        {
            if (req.Args.Count == 0) { displayer.Display("Usage: ls <char|item|ability> [--id <id/name>]"); return; }
            string category = req.Args.First().ToLowerInvariant();
            string? idKey = req.Options.GetValueOrDefault("--id");

            if (category == "char")
            {
                if (!string.IsNullOrWhiteSpace(idKey))
                {
                    var c = FindCharacter(characters, idKey);
                    if (c is null) displayer.Display("Character not found.");
                    else displayer.Display(new CharacterDto(c));
                }
                else foreach (var c in characters) displayer.Display(c.ShortInfo());
            }
            else if (category == "item")
            {
                foreach (var it in items) displayer.Display(it.ToString());
            }
            else if (category == "ability")
            {
                foreach (var ab in abilities) displayer.Display(ab.ToString());
            }
        });

        engine.AddCommand("save", "save <slot_name>", req =>
        {
            string slot = req.Args.Count > 0 ? req.Args.First() : "quicksave";
            storage.SaveToSlot("characters", StateMapper.ToCharacterSave(slot, characters, items, abilities));
            displayer.Display($"Saved characters state to slot '{slot}'.");
        });

        engine.AddCommand("load", "load <slot_name>", req =>
        {
            string slot = req.Args.Count > 0 ? req.Args.First() : "quicksave";
            var loaded = storage.LoadFromSlot<CharacterSave>("characters", slot);
            if (loaded is null) { displayer.Display($"Save slot '{slot}' not found."); return; }
            var restored = StateMapper.FromCharacterSave(loaded);
            characters.Clear(); characters.AddRange(restored.Chars);
            items.Clear(); items.AddRange(restored.Items);
            abilities.Clear(); abilities.AddRange(restored.Abilities);
            displayer.Display($"Loaded characters state from slot '{slot}'.");
        });

        engine.AddCommand("saves", "saves", _ =>
        {
            var names = storage.GetSaveNames("characters");
            if (names.Count == 0) displayer.Display("No character saves found.");
            else foreach (var n in names) displayer.Display($"  - {n}");
        });
    }

    private static Character? FindCharacter(IEnumerable<Character> list, string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        if (int.TryParse(key, out int id)) return list.FirstOrDefault(c => c.Id == id);
        return list.FirstOrDefault(c => c.Name.Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    private static Item? FindItem(IEnumerable<Item> list, string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        if (int.TryParse(key, out int id)) return list.FirstOrDefault(i => i.Id == id);
        return list.FirstOrDefault(i => i.Name.Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    private static Ability? FindAbility(IEnumerable<Ability> list, string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        if (int.TryParse(key, out int id)) return list.FirstOrDefault(a => a.Id == id);
        return list.FirstOrDefault(a => a.Name.Equals(key, StringComparison.OrdinalIgnoreCase));
    }
}
