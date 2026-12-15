using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace pk3DS.Core.Randomizers;

/// <summary>
/// Shared randomization engine and preset catalog for Poké Marts and Pickup tables (Gen 6 &amp; Gen 7),
/// reusing FieldItemHandler's bad/valid item classifications and exclusion presets.
/// </summary>
public static class ShopPickupEnhancementEngine
{
    public const ushort RareCandyId = 50;

    // X Items (Guard Spec. .. X Sp. Def)
    public static readonly int[] XItemIds = [55, 56, 57, 58, 59, 60, 61, 62];

    // Evolution stones & common stone items (Ice Stone 849 added in Gen 7)
    private static readonly int[] EvoStoneIdsGen6 = [80, 81, 82, 83, 84, 85, 107, 108, 109, 110];
    private static readonly int[] EvoStoneIdsGen7 = [80, 81, 82, 83, 84, 85, 107, 108, 109, 110, 849];

    // OP Shop items (Rare Candy, Master Ball, Max Revive, Sacred Ash, money/sellable items, Lucky Egg, rare berries)
    public static readonly int[] OpShopItemIds =
    [
        1, 29, 42, 43, 44, 50, 54,
        65, 66, 67, 68, 69, 70, 71,
        86, 87, 88, 89, 90, 91, 92, 106,
        206, 207, 208, 209, 210, 211, 212,
        231, 571, 580, 581, 582, 583, 584, 585, 586, 587, 588, 589, 590,
    ];

    // Standard Poké Mart items (Poké/Great/Ultra Balls, Potions, Status Heals, Revive, Repels, Escape Rope, Honey, Adrenaline Orb)
    public static readonly int[] RegularShopItemIds =
    [
        2, 3, 4,
        17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28,
        63, 64, 76, 77, 78, 79, 94, 577, 846,
    ];

    public static int[] GetEvolutionStoneIds(GameConfig config) =>
        config?.Generation == 7 ? EvoStoneIdsGen7 : EvoStoneIdsGen6;

    public static HashSet<int> GetOpShopItems(GameConfig config)
    {
        int maxId = config?.Info?.MaxItemID ?? 959;
        return new HashSet<int>(OpShopItemIds.Where(id => id > 0 && id <= maxId));
    }

    public static HashSet<int> GetRegularShopItems(GameConfig config)
    {
        int maxId = config?.Info?.MaxItemID ?? 959;
        return new HashSet<int>(RegularShopItemIds.Where(id => id > 0 && id <= maxId));
    }

    public static IReadOnlyList<(string Label, int[] ItemIds)> GetShopQuickToggleGroups(GameConfig config)
    {
        var list = new List<(string Label, int[] ItemIds)>(FieldItemHandler.GetQuickToggleGroups())
        {
            ("OP Shop Items (Rare Candy, Master Ball, Max Revive, Lucky Egg, Money Items)", [.. GetOpShopItems(config)]),
            ("Regular Poké Mart Items (Balls, Potions, Status Heals, Repels, Escape Rope)", [.. GetRegularShopItems(config)]),
            ("Evolution Stones", [.. GetEvolutionStoneIds(config)]),
        };
        return list;
    }

    public static List<int> BuildItemPool(
        GameConfig config,
        bool banBadItems,
        bool banOpShopItems,
        bool banRegularShopItems,
        ISet<int> customExcluded = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        var handler = new FieldItemHandler(config, exeFSPath: null);
        var validItems = handler.GetValidNonTMItems();
        var defaultBad = banBadItems ? handler.GetDefaultBadItems() : [];
        var opItems = banOpShopItems ? GetOpShopItems(config) : [];
        var regItems = banRegularShopItems ? GetRegularShopItems(config) : [];

        var pool = new List<int>(validItems.Count);
        foreach (var (id, _) in validItems)
        {
            int itemId = id;
            if (defaultBad.Contains(itemId))
                continue;
            if (opItems.Contains(itemId))
                continue;
            if (regItems.Contains(itemId))
                continue;
            if (customExcluded != null && customExcluded.Contains(itemId))
                continue;
            pool.Add(itemId);
        }

        // Graceful fallback if user over-excluded everything.
        if (pool.Count == 0)
        {
            foreach (var (id, _) in validItems)
            {
                if (customExcluded == null || !customExcluded.Contains(id))
                    pool.Add(id);
            }
        }
        if (pool.Count == 0)
            pool.AddRange(validItems.Select(v => (int)v.Id));

        return pool;
    }

    public static int[] GenerateShopItems(
        int slotCount,
        IReadOnlyList<int> pool,
        bool guaranteeEvoStones,
        bool guaranteeXItems,
        GameConfig config,
        Random rng = null)
    {
        if (slotCount <= 0)
            return [];
        rng ??= Util.Rand;

        int maxId = config?.Info?.MaxItemID ?? 959;
        var guaranteed = new List<int>();
        if (guaranteeEvoStones)
            guaranteed.AddRange(GetEvolutionStoneIds(config).Where(id => id > 0 && id <= maxId));
        if (guaranteeXItems)
            guaranteed.AddRange(XItemIds.Where(id => id > 0 && id <= maxId));

        var gArr = guaranteed.Distinct().ToArray();
        rng.Shuffle(gArr);

        var items = new List<int>(slotCount);
        for (int i = 0; i < gArr.Length && items.Count < slotCount; i++)
            items.Add(gArr[i]);

        if (pool == null || pool.Count == 0)
        {
            int[] earlyArr = [.. items];
            rng.Shuffle(earlyArr);
            return earlyArr;
        }

        var gSet = new HashSet<int>(items);
        var remainingPool = pool.Where(id => !gSet.Contains(id)).ToList();
        if (remainingPool.Count == 0)
            remainingPool = [.. pool];

        var bag = new Queue<int>();
        while (items.Count < slotCount)
        {
            if (bag.Count == 0)
            {
                int[] shuffled = [.. remainingPool];
                rng.Shuffle(shuffled);
                foreach (int id in shuffled)
                    bag.Enqueue(id);
            }
            items.Add(bag.Dequeue());
        }

        int[] finalArr = [.. items];
        rng.Shuffle(finalArr);
        return finalArr;
    }

    /// <summary>
    /// Lowers Rare Candy buy price to 10 in item GARC and places Rare Candy in one fixed slot of main marts
    /// directly inside the live byte buffer without changing shop sizes.
    /// </summary>
    public static int ApplyCheapRareCandiesInMemory(
        GameConfig config,
        byte[] tableData,
        int tableOffset,
        IReadOnlyList<byte> shopCounts,
        IReadOnlyList<int> targetShopIndices)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(tableData);
        ArgumentNullException.ThrowIfNull(shopCounts);
        ArgumentNullException.ThrowIfNull(targetShopIndices);

        // Set Rare Candy price = 10 in iteminfo GARC
        ShopEconomyPatcher.ApplyCheapRareCandies(config, string.Empty, string.Empty, addToMainShops: false);

        var shopOffsets = new int[shopCounts.Count];
        int cursor = tableOffset;
        for (int s = 0; s < shopCounts.Count; s++)
        {
            shopOffsets[s] = cursor;
            cursor += shopCounts[s] * 2;
        }

        int updated = 0;
        var targets = new HashSet<int>(targetShopIndices);
        foreach (int s in targets)
        {
            if (s < 0 || s >= shopCounts.Count)
                continue;

            int ofs = shopOffsets[s];
            int count = shopCounts[s];
            if (count <= 0 || ofs + (count * 2) > tableData.Length)
                continue;

            if (ReplaceSlotInShop(tableData, ofs, count, [78, 79, 18, 17], RareCandyId))
                updated++;
        }
        return updated;
    }

    private static bool ReplaceSlotInShop(byte[] data, int shopOffset, int count, ushort[] preferredTargets, ushort newItem)
    {
        for (int i = 0; i < count; i++)
        {
            if (BitConverter.ToUInt16(data, shopOffset + (i * 2)) == newItem)
                return false;
        }

        foreach (ushort target in preferredTargets)
        {
            for (int i = 0; i < count; i++)
            {
                if (BitConverter.ToUInt16(data, shopOffset + (i * 2)) == target)
                {
                    BitConverter.GetBytes(newItem).CopyTo(data, shopOffset + (i * 2));
                    return true;
                }
            }
        }

        BitConverter.GetBytes(newItem).CopyTo(data, shopOffset + ((count - 1) * 2));
        return true;
    }
}

public static class ItemExclusionStore
{
    public static bool Exists(string scopeKey, GameConfig config) =>
        File.Exists(GetPath(scopeKey, config));

    public static HashSet<int> Load(string scopeKey, GameConfig config, IEnumerable<int> validIds)
    {
        string path = GetPath(scopeKey, config);
        if (!File.Exists(path))
            return [];

        var valid = new HashSet<int>(validIds);
        var excluded = new HashSet<int>();
        foreach (string line in File.ReadAllLines(path))
        {
            string trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#') || trimmed.StartsWith("//", StringComparison.Ordinal))
                continue;
            int slashComment = trimmed.IndexOf("//", StringComparison.Ordinal);
            if (slashComment >= 0)
                trimmed = trimmed[..slashComment].Trim();
            int hashComment = trimmed.IndexOf('#');
            if (hashComment >= 0)
                trimmed = trimmed[..hashComment].Trim();
            if (int.TryParse(trimmed, out int id) && valid.Contains(id))
                excluded.Add(id);
        }
        return excluded;
    }

    public static void Save(string scopeKey, GameConfig config, IEnumerable<int> excludedIds, IReadOnlyList<string> itemNames)
    {
        string path = GetPath(scopeKey, config);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var lines = excludedIds
            .Distinct()
            .OrderBy(id => id)
            .Select(id =>
            {
                string name = itemNames != null && id >= 0 && id < itemNames.Count ? itemNames[id] : $"Item {id}";
                return $"{id} // {name}";
            });
        File.WriteAllLines(path, lines);
    }

    private static string GetPath(string scopeKey, GameConfig config)
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "presets");
        return Path.Combine(dir, $"{scopeKey}_excluded_{TrainerTierClassifier.GetGameKey(config)}.txt");
    }
}
