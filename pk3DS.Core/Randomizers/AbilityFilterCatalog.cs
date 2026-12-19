using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace pk3DS.Core.Randomizers;

/// <summary>
/// Categorized Ability exclusion presets (aligned with UPR FVX Gen 6 / Gen 7)
/// and per-game text persistence for PersonalRandomizer.
/// </summary>
public static class AbilityFilterCatalog
{
    public const int WonderGuardId = 25;

    public static IReadOnlyList<int> GetUselessOrFormAbilities(GameConfig config)
    {
        // Forecast (59), Multitype (121), Flower Gift (122), Zen Mode (161), Stance Change (176)
        List<int> ids = [59, 121, 122, 161, 176];
        if (config?.Generation == 7)
        {
            // Shields Down (197), Schooling (208), Disguise (209), Battle Bond (210), Power Construct (211), RKS System (225)
            ids.AddRange([197, 208, 209, 210, 211, 225]);
        }
        return FilterValid(ids, config);
    }

    // Truant (54), Stall (100), Klutz (103), Slow Start (112), Defeatist (129)
    public static IReadOnlyList<int> GetNegativeAbilities(GameConfig config) =>
        FilterValid([54, 100, 103, 112, 129], config);

    // Shadow Tag (23), Magnet Pull (42), Arena Trap (71)
    public static IReadOnlyList<int> GetTrappingAbilities(GameConfig config) =>
        FilterValid([23, 42, 71], config);

    // Plus (57), Minus (58), Anticipation (107), Forewarn (108), Honey Gather (118), Frisk (119),
    // Healer (131), Friend Guard (132), Telepathy (140), Symbiosis (180), Aura Break (188),
    // Battery (217), Receiver (222), Power of Alchemy (223)
    public static IReadOnlyList<int> GetBadOrDoublesAbilities(GameConfig config) =>
        FilterValid([57, 58, 107, 108, 118, 119, 131, 132, 140, 180, 188, 217, 222, 223], config);

    public static HashSet<int> GetDefaultBannedAbilities(GameConfig config)
    {
        var set = new HashSet<int>(GetUselessOrFormAbilities(config));
        set.UnionWith(GetNegativeAbilities(config));
        set.UnionWith(GetTrappingAbilities(config));
        set.UnionWith(FilterValid([WonderGuardId], config));
        return set;
    }

    private static IReadOnlyList<int> FilterValid(IEnumerable<int> ids, GameConfig config)
    {
        int max = config?.Info?.MaxAbilityID ?? int.MaxValue;
        return ids.Where(id => id > 0 && id <= max).ToArray();
    }
}

public static class AbilityBanStore
{
    public static string GetDefaultPath(string directory, GameConfig config)
    {
        string key = TrainerTierClassifier.GetGameKey(config);
        return Path.Combine(directory, $"last_banned_{key}.txt");
    }

    public static HashSet<int> ReadBannedFile(string path, int maxAbilityId)
    {
        var result = new HashSet<int>();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return result;

        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith("//", StringComparison.Ordinal))
                continue;

            int slash = line.IndexOf("//", StringComparison.Ordinal);
            if (slash >= 0)
                line = line[..slash].Trim();
            int hash = line.IndexOf('#');
            if (hash >= 0)
                line = line[..hash].Trim();

            if (int.TryParse(line, out int id) && id > 0 && id <= maxAbilityId)
                result.Add(id);
        }

        return result;
    }

    public static void WriteBannedFile(string path, IEnumerable<int> bannedIds, IReadOnlyList<string> abilityNames = null)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var sorted = bannedIds.Distinct().Where(id => id > 0).OrderBy(id => id).ToList();
        var lines = new List<string>(sorted.Count + 1)
        {
            "# pk3DS Banned Abilities (one ID per line)",
        };
        foreach (int id in sorted)
        {
            string name = abilityNames != null && id < abilityNames.Count && !string.IsNullOrWhiteSpace(abilityNames[id])
                ? abilityNames[id]
                : $"Ability {id}";
            lines.Add($"{id} # {name}");
        }

        File.WriteAllLines(path, lines);
    }
}
