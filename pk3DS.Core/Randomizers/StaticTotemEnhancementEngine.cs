using System;
using System.Collections.Generic;
using System.Linq;
using pk3DS.Core.Structures;

namespace pk3DS.Core.Randomizers;

public enum TotemEvolutionRule
{
    AnyStage = 0,
    MaxEvoForLevel = 1,
    FullyEvolved = 2,
}

public enum TotemAuraMode
{
    Unchanged = 0,
    SameStrength = 1,
    RandomAny = 2,
}

public enum TotemBattleCategory
{
    TrialTotem = 0,
    PostgameRematch = 1,
    StoryBoss = 2,
}

public enum TotemVersionAvailability
{
    AllGen7 = 0,
    SunAndUltraSun = 1,
    MoonAndUltraMoon = 2,
    SmOnly = 3,
    UsumBoth = 4,
    UltraSunOnly = 5,
    UltraMoonOnly = 6,
}

public readonly record struct TotemBattleMeta(
    int Index,
    TotemBattleCategory Category,
    TotemVersionAvailability Availability,
    string Location);

public sealed class TotemSpeciesRule
{
    public bool Randomize { get; set; } = true;
    public bool SimilarStrength { get; set; }
    public TotemEvolutionRule EvolutionRule { get; set; } = TotemEvolutionRule.AnyStage;

    public TotemSpeciesRule Clone() => new()
    {
        Randomize = Randomize,
        SimilarStrength = SimilarStrength,
        EvolutionRule = EvolutionRule,
    };
}

public sealed class TotemHeldItemRule
{
    public TrainerHeldItemMode Mode { get; set; } = TrainerHeldItemMode.Unchanged;
    public bool ConsumablesOnly { get; set; }
    public bool RandomUsableZCrystals { get; set; }

    public TotemHeldItemRule Clone() => new()
    {
        Mode = Mode,
        ConsumablesOnly = ConsumablesOnly,
        RandomUsableZCrystals = RandomUsableZCrystals,
    };

    public TrainerHeldItemOptions ToTrainerHeldItemOptions() => new()
    {
        Mode = Mode,
        ConsumablesOnly = ConsumablesOnly,
        RandomUsableZCrystals = RandomUsableZCrystals,
    };
}

public sealed class TotemBattleRule
{
    public bool UseGlobal { get; set; } = true;
    public TotemSpeciesRule TotemSpecies { get; set; } = new();
    public TotemSpeciesRule AllySpecies { get; set; } = new();
    public TotemAuraMode AuraMode { get; set; } = TotemAuraMode.SameStrength;
    public TotemHeldItemRule TotemItem { get; set; } = new()
    {
        Mode = TrainerHeldItemMode.Sensible,
        ConsumablesOnly = true,
    };
    public TotemHeldItemRule AllyItem { get; set; } = new()
    {
        Mode = TrainerHeldItemMode.Unchanged,
    };
    public bool ModifyLevels { get; set; }
    public decimal LevelAmplifier { get; set; } = 1.00m;

    public TotemBattleRule Clone() => new()
    {
        UseGlobal = UseGlobal,
        TotemSpecies = (TotemSpecies ?? new TotemSpeciesRule()).Clone(),
        AllySpecies = (AllySpecies ?? new TotemSpeciesRule()).Clone(),
        AuraMode = AuraMode,
        TotemItem = (TotemItem ?? new TotemHeldItemRule()).Clone(),
        AllyItem = (AllyItem ?? new TotemHeldItemRule()).Clone(),
        ModifyLevels = ModifyLevels,
        LevelAmplifier = LevelAmplifier,
    };
}

public sealed class TotemRandomizerOptions
{
    public TotemBattleRule GlobalRule { get; set; } = new() { UseGlobal = false };
    public Dictionary<int, TotemBattleRule> PerTotemOverrides { get; set; } = [];
    public bool IncludeInactiveVersionBattles { get; set; }
    public bool AllowMegaForms { get; set; }
}

/// <summary>
/// Provides linked-static synchronization (Gen 6 &amp; Gen 7) and modular Gen 7 Totem/Ally/Aura/HeldItem randomization.
/// </summary>
public static class StaticTotemEnhancementEngine
{
    private static readonly int[] SmTotemIndices = [1, 4, 9, 14, 19, 24, 33, 39, 45];
    private static readonly int[] UsumTotemIndices = [1, 4, 9, 14, 19, 24, 33, 39, 45, 137, 146, 158, 159, 160, 162, 229, 231, 249];

    private static readonly Dictionary<int, TotemBattleMeta> BattleCatalog = new()
    {
        [1]   = new(1,   TotemBattleCategory.StoryBoss,       TotemVersionAvailability.AllGen7,          "Aether Paradise (1st Encounter)"),
        [4]   = new(4,   TotemBattleCategory.TrialTotem,      TotemVersionAvailability.SunAndUltraSun,   "Verdant Cavern (Ilima's Trial)"),
        [9]   = new(9,   TotemBattleCategory.TrialTotem,      TotemVersionAvailability.MoonAndUltraMoon, "Verdant Cavern (Ilima's Trial)"),
        [14]  = new(14,  TotemBattleCategory.TrialTotem,      TotemVersionAvailability.SmOnly,           "Brooklet Hill (Lana's Trial)"),
        [19]  = new(19,  TotemBattleCategory.TrialTotem,      TotemVersionAvailability.SmOnly,           "Wela Volcano Park (Kiawe's Trial)"),
        [24]  = new(24,  TotemBattleCategory.TrialTotem,      TotemVersionAvailability.AllGen7,          "Lush Jungle (Mallow's Trial)"),
        [33]  = new(33,  TotemBattleCategory.TrialTotem,      TotemVersionAvailability.SmOnly,           "Hokulani Observatory (Sophocles's Trial)"),
        [39]  = new(39,  TotemBattleCategory.TrialTotem,      TotemVersionAvailability.AllGen7,          "Thrifty Megamart (Acerola's Trial)"),
        [45]  = new(45,  TotemBattleCategory.TrialTotem,      TotemVersionAvailability.AllGen7,          "Vast Poni Canyon (Dragon Trial)"),
        [137] = new(137, TotemBattleCategory.TrialTotem,      TotemVersionAvailability.UsumBoth,         "Brooklet Hill (Lana's Trial)"),
        [146] = new(146, TotemBattleCategory.TrialTotem,      TotemVersionAvailability.UsumBoth,         "Hokulani Observatory (Sophocles's Trial)"),
        [158] = new(158, TotemBattleCategory.StoryBoss,       TotemVersionAvailability.UltraSunOnly,     "Altar of the Sunne (Story Boss)"),
        [159] = new(159, TotemBattleCategory.StoryBoss,       TotemVersionAvailability.UltraMoonOnly,    "Altar of the Moone (Story Boss)"),
        [160] = new(160, TotemBattleCategory.StoryBoss,       TotemVersionAvailability.UsumBoth,         "Megalopolis Tower (Ultra Megalopolis)"),
        [162] = new(162, TotemBattleCategory.TrialTotem,      TotemVersionAvailability.UsumBoth,         "Seafolk Village (Mina's Trial)"),
        [229] = new(229, TotemBattleCategory.PostgameRematch, TotemVersionAvailability.UltraSunOnly,     "Verdant Cavern (Ilima Postgame Rematch)"),
        [231] = new(231, TotemBattleCategory.PostgameRematch, TotemVersionAvailability.UltraMoonOnly,    "Verdant Cavern (Ilima Postgame Rematch)"),
        [249] = new(249, TotemBattleCategory.TrialTotem,      TotemVersionAvailability.UsumBoth,         "Wela Volcano Park (Kiawe's Trial)"),
    };

    public static IReadOnlyList<int[]> GetLinkedStaticGroupsGen6(bool isORAS) => isORAS
        ? [[26, 49], [27, 50], [29, 58]]
        : [[1, 3], [2, 12]];

    public static HashSet<int> GetTotemIndices(bool isUSUM) =>
        [.. (isUSUM ? UsumTotemIndices : SmTotemIndices)];

    public static IReadOnlyList<int> GetOrderedTotemIndices(bool isUSUM) =>
        isUSUM ? UsumTotemIndices : SmTotemIndices;

    public static string GetExactVersionDisplayName(GameVersion exactVersion) => exactVersion switch
    {
        GameVersion.SN => "Pokémon Sun",
        GameVersion.MN => "Pokémon Moon",
        GameVersion.US => "Pokémon Ultra Sun",
        GameVersion.UM => "Pokémon Ultra Moon",
        GameVersion.USUM => "Pokémon US/UM",
        GameVersion.SM => "Pokémon S/M",
        _ => exactVersion.ToString(),
    };

    public static bool IsUsumFamily(GameVersion version) =>
        version is GameVersion.USUM or GameVersion.US or GameVersion.UM;

    public static TotemBattleMeta GetTotemBattleMeta(int totemIndex) =>
        BattleCatalog.TryGetValue(totemIndex, out var meta)
            ? meta
            : new(totemIndex, TotemBattleCategory.TrialTotem, TotemVersionAvailability.AllGen7, "Totem Battle");

    public static bool IsBattleActiveForVersion(int totemIndex, GameVersion exactVersion)
    {
        bool isUsum = IsUsumFamily(exactVersion);
        if (!BattleCatalog.TryGetValue(totemIndex, out var meta))
            return false;

        return meta.Availability switch
        {
            TotemVersionAvailability.AllGen7 => true,
            TotemVersionAvailability.SunAndUltraSun => exactVersion is GameVersion.SN or GameVersion.US or GameVersion.SM or GameVersion.USUM,
            TotemVersionAvailability.MoonAndUltraMoon => exactVersion is GameVersion.MN or GameVersion.UM or GameVersion.SM or GameVersion.USUM,
            TotemVersionAvailability.SmOnly => !isUsum,
            TotemVersionAvailability.UsumBoth => isUsum,
            TotemVersionAvailability.UltraSunOnly => exactVersion is GameVersion.US or GameVersion.USUM,
            TotemVersionAvailability.UltraMoonOnly => exactVersion is GameVersion.UM or GameVersion.USUM,
            _ => false,
        };
    }

    public static string GetInactiveReason(int totemIndex, GameVersion exactVersion)
    {
        if (IsBattleActiveForVersion(totemIndex, exactVersion))
            return string.Empty;

        var meta = GetTotemBattleMeta(totemIndex);
        return meta.Availability switch
        {
            TotemVersionAvailability.SmOnly => "Unused SM slot",
            TotemVersionAvailability.SunAndUltraSun => IsUsumFamily(exactVersion) ? "Ultra Sun only" : "Sun only",
            TotemVersionAvailability.MoonAndUltraMoon => IsUsumFamily(exactVersion) ? "Ultra Moon only" : "Moon only",
            TotemVersionAvailability.UltraSunOnly => "Ultra Sun only",
            TotemVersionAvailability.UltraMoonOnly => "Ultra Moon only",
            TotemVersionAvailability.UsumBoth => "USUM only",
            _ => "Inactive",
        };
    }

    public static HashSet<int> GetActiveTotemIndices(GameVersion exactVersion)
    {
        bool isUsum = IsUsumFamily(exactVersion);
        var set = new HashSet<int>();
        foreach (int idx in GetOrderedTotemIndices(isUsum))
        {
            if (IsBattleActiveForVersion(idx, exactVersion))
                set.Add(idx);
        }
        return set;
    }

    public static IReadOnlyList<int> GetOrderedTotemIndices(GameVersion exactVersion, bool includeInactive)
    {
        bool isUsum = IsUsumFamily(exactVersion);
        var all = GetOrderedTotemIndices(isUsum);
        if (includeInactive)
            return all;
        return all.Where(idx => IsBattleActiveForVersion(idx, exactVersion)).ToArray();
    }

    public static string GetCategoryLabel(TotemBattleCategory category) => category switch
    {
        TotemBattleCategory.TrialTotem => "Trial Totem",
        TotemBattleCategory.PostgameRematch => "Postgame",
        TotemBattleCategory.StoryBoss => "Story Boss",
        _ => "Totem",
    };

    public static string GetFormLabel(int species, int form)
    {
        if (form <= 0)
            return string.Empty;

        return (species, form) switch
        {
            (800, 1) => "Dusk Mane",
            (800, 2) => "Dawn Wings",
            (800, 3) => "Ultra",
            (20, 1) => "Alola",
            (20, 2) => "Alola / Totem",
            (105, 1) => "Alola",
            (105, 2) => "Alola / Totem",
            (746, 1) => "School",
            (778, 1) => "Busted",
            (778, 2) => "Totem",
            (778, 3) => "Busted Totem",
            (735, 1) or (738, 1) or (752, 1) or (754, 1) or (758, 1) or (777, 1) or (784, 1) or (743, 1) => "Totem",
            _ => $"Form {form}",
        };
    }

    public static string FormatSpeciesWithForm(int species, int form, string[] speciesList)
    {
        string baseName = species >= 0 && speciesList != null && species < speciesList.Length
            ? speciesList[species]
            : $"#{species}";
        string formLabel = GetFormLabel(species, form);
        return string.IsNullOrEmpty(formLabel) ? baseName : $"{baseName} ({formLabel})";
    }

    public static string FormatAuraShort(int aura)
    {
        if (aura <= 0 || aura > 18)
            return "None";
        if (aura >= 16)
            return $"All +{aura - 15}";

        string stat = ((aura - 1) / 3) switch
        {
            0 => "Atk",
            1 => "Def",
            2 => "SpA",
            3 => "SpD",
            4 => "Spe",
            _ => "Stat",
        };
        int stage = ((aura - 1) % 3) + 1;
        return $"{stat} +{stage}";
    }

    public static HashSet<int> GetTotemAllyIndices(EncounterStatic7[] encounters, ISet<int> totemIndices)
    {
        var allies = new HashSet<int>();
        if (encounters == null || totemIndices == null)
            return allies;

        var queue = new Queue<int>(totemIndices);
        while (queue.Count > 0)
        {
            int idx = queue.Dequeue();
            if (idx < 0 || idx >= encounters.Length)
                continue;
            var enc = encounters[idx];
            TryAddAlly(enc.Ally1 - 1);
            TryAddAlly(enc.Ally2 - 1);
        }
        return allies;

        void TryAddAlly(int allyIdx)
        {
            if (allyIdx >= 0 && allyIdx < encounters.Length && !totemIndices.Contains(allyIdx) && allies.Add(allyIdx))
                queue.Enqueue(allyIdx);
        }
    }

    public static List<int> GetDirectBattleAllyIndices(EncounterStatic7[] encounters, int totemIdx, ISet<int> allTotemIndices)
    {
        var result = new List<int>();
        if (encounters == null || totemIdx < 0 || totemIdx >= encounters.Length)
            return result;

        var visited = new HashSet<int>();
        var queue = new Queue<int>();
        EnqueueAllies(encounters[totemIdx]);

        while (queue.Count > 0)
        {
            int allyIdx = queue.Dequeue();
            result.Add(allyIdx);
            EnqueueAllies(encounters[allyIdx]);
        }

        return result;

        void EnqueueAllies(EncounterStatic7 enc)
        {
            TryQueue(enc.Ally1 - 1);
            TryQueue(enc.Ally2 - 1);
        }

        void TryQueue(int allyIdx)
        {
            if (allyIdx >= 0 && allyIdx < encounters.Length
                && (allTotemIndices == null || !allTotemIndices.Contains(allyIdx))
                && visited.Add(allyIdx))
            {
                queue.Enqueue(allyIdx);
            }
        }
    }

    public static string GetTotemContextHint(int totemIndex, bool isUSUM) =>
        GetTotemBattleMeta(totemIndex).Location;

    public static string GetTotemBattleLabel(EncounterStatic7[] encounters, int totemIndex, string[] speciesList, bool isUSUM)
    {
        if (encounters == null || totemIndex < 0 || totemIndex >= encounters.Length)
            return $"#{totemIndex:D3}";

        var enc = encounters[totemIndex];
        string name = FormatSpeciesWithForm(enc.Species, enc.Form, speciesList);
        string hint = GetTotemBattleMeta(totemIndex).Location;
        return $"#{totemIndex:D3} {name} (Lv.{enc.Level}) - {hint}";
    }

    public static Dictionary<int, TotemBattleRule> BuildProgressiveCurveOverrides(
        EncounterStatic7[] encounters,
        bool isUSUM,
        TotemBattleRule baseGlobalRule = null) =>
        BuildProgressiveCurveOverrides(encounters, isUSUM ? GameVersion.USUM : GameVersion.SM, includeInactive: true, baseGlobalRule);

    public static Dictionary<int, TotemBattleRule> BuildProgressiveCurveOverrides(
        EncounterStatic7[] encounters,
        GameVersion exactVersion,
        bool includeInactive = false,
        TotemBattleRule baseGlobalRule = null)
    {
        var result = new Dictionary<int, TotemBattleRule>();
        if (encounters == null)
            return result;

        var template = baseGlobalRule ?? new TotemBattleRule { UseGlobal = false };
        bool isUsum = IsUsumFamily(exactVersion);
        var allTotemIndices = GetTotemIndices(isUsum);

        foreach (int tIdx in GetOrderedTotemIndices(exactVersion, includeInactive))
        {
            if (tIdx < 0 || tIdx >= encounters.Length)
                continue;

            int level = encounters[tIdx].Level;
            bool hasAllies = GetDirectBattleAllyIndices(encounters, tIdx, allTotemIndices).Count > 0;

            var rule = new TotemBattleRule
            {
                UseGlobal = false,
                AuraMode = template.AuraMode,
                ModifyLevels = template.ModifyLevels,
                LevelAmplifier = template.LevelAmplifier,
            };

            if (level <= 18) // Early game: no evo forcing, keep item unchanged
            {
                rule.TotemSpecies = new TotemSpeciesRule
                {
                    Randomize = true,
                    SimilarStrength = true,
                    EvolutionRule = TotemEvolutionRule.AnyStage,
                };
                rule.AllySpecies = new TotemSpeciesRule
                {
                    Randomize = hasAllies,
                    SimilarStrength = true,
                    EvolutionRule = TotemEvolutionRule.AnyStage,
                };
                rule.TotemItem = new TotemHeldItemRule { Mode = TrainerHeldItemMode.Unchanged };
                rule.AllyItem = new TotemHeldItemRule { Mode = TrainerHeldItemMode.Unchanged };
            }
            else if (level <= 38) // Mid game: max evo for level + simple consumables
            {
                rule.TotemSpecies = new TotemSpeciesRule
                {
                    Randomize = true,
                    SimilarStrength = true,
                    EvolutionRule = TotemEvolutionRule.MaxEvoForLevel,
                };
                rule.AllySpecies = new TotemSpeciesRule
                {
                    Randomize = hasAllies,
                    SimilarStrength = true,
                    EvolutionRule = TotemEvolutionRule.MaxEvoForLevel,
                };
                rule.TotemItem = new TotemHeldItemRule
                {
                    Mode = TrainerHeldItemMode.RandomAll,
                    ConsumablesOnly = true,
                };
                rule.AllyItem = new TotemHeldItemRule
                {
                    Mode = hasAllies ? TrainerHeldItemMode.RandomAll : TrainerHeldItemMode.Unchanged,
                    ConsumablesOnly = true,
                };
            }
            else // Late game: fully evolved on both + sensible/competitive items
            {
                rule.TotemSpecies = new TotemSpeciesRule
                {
                    Randomize = true,
                    SimilarStrength = true,
                    EvolutionRule = TotemEvolutionRule.FullyEvolved,
                };
                rule.AllySpecies = new TotemSpeciesRule
                {
                    Randomize = hasAllies,
                    SimilarStrength = true,
                    EvolutionRule = TotemEvolutionRule.FullyEvolved,
                };
                rule.TotemItem = new TotemHeldItemRule
                {
                    Mode = TrainerHeldItemMode.Sensible,
                    ConsumablesOnly = false,
                    RandomUsableZCrystals = true,
                };
                rule.AllyItem = new TotemHeldItemRule
                {
                    Mode = hasAllies ? TrainerHeldItemMode.Sensible : TrainerHeldItemMode.Unchanged,
                    ConsumablesOnly = false,
                    RandomUsableZCrystals = false,
                };
            }

            result[tIdx] = rule;
        }

        return result;
    }

    public static List<int[]> GetLinkedStaticGroupsGen7(
        EncounterStatic7[] encounters,
        bool isUSUM,
        ISet<int> excludedIndices = null)
    {
        if (encounters == null)
            return [];

        var linkable = new HashSet<int>(isUSUM ? Legal.Legendary_USUM : Legal.Legendary_SM);
        linkable.UnionWith(isUSUM ? Legal.Mythical_USUM : Legal.Mythical_SM);
        for (int sp = 785; sp <= 806; sp++) // Tapus, Cosmog line, Ultra Beasts, Necrozma, Zeraora
            linkable.Add(sp);

        var bySpecies = new Dictionary<int, List<int>>();
        for (int i = 1; i < encounters.Length; i++) // skip index 0 (Route 1 Pikipek)
        {
            if (excludedIndices != null && excludedIndices.Contains(i))
                continue;

            int sp = encounters[i].Species;
            if (!linkable.Contains(sp))
                continue;

            if (!bySpecies.TryGetValue(sp, out var list))
            {
                list = [];
                bySpecies[sp] = list;
            }
            list.Add(i);
        }

        return bySpecies.Values.Where(g => g.Count > 1).Select(g => g.ToArray()).ToList();
    }

    public static Dictionary<int, int> BuildLinkedPrimaryMap(IEnumerable<int[]> groups)
    {
        var map = new Dictionary<int, int>();
        if (groups == null)
            return map;

        foreach (var group in groups)
        {
            if (group == null || group.Length < 2)
                continue;
            int primary = group[0];
            for (int i = 1; i < group.Length; i++)
                map[group[i]] = primary;
        }
        return map;
    }

    /// <summary>
    /// Randomizes Gen 7 Aura values (`0`=None, `1..15`=single stat +1/+2/+3, `16..18`=All Stats +1/+2/+3).
    /// SameStrength preserves boost tier (+1/+2/+3) and keeps All Stats on All Stats at the same tier.
    /// </summary>
    public static int GetRandomizedAura(int currentAura, TotemAuraMode mode, Random rng = null)
    {
        if (mode == TotemAuraMode.Unchanged || currentAura <= 0)
            return currentAura;

        rng ??= Util.Rand;
        if (mode == TotemAuraMode.RandomAny)
            return rng.Next(1, 19);

        // SameStrength
        if (currentAura >= 16)
            return currentAura; // All Stats (+1/+2/+3) remains All Stats at same tier

        int stage = ((currentAura - 1) % 3) + 1; // 1..3
        int statIndex = rng.Next(5); // 0=Atk, 1=Def, 2=SpA, 3=SpD, 4=Spe
        return (statIndex * 3) + stage;
    }

    public static int RandomizeTotems(
        EncounterStatic7[] encounters,
        GameConfig config,
        SpeciesRandomizer specRand,
        FormRandomizer formRand,
        LearnsetRandomizer learnRand,
        TotemRandomizerOptions options,
        int[] finalEvolutions = null,
        Random rng = null)
    {
        ArgumentNullException.ThrowIfNull(encounters);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(specRand);
        ArgumentNullException.ThrowIfNull(formRand);
        ArgumentNullException.ThrowIfNull(learnRand);
        options ??= new TotemRandomizerOptions();
        rng ??= Util.Rand;

        var allTotemIndices = GetTotemIndices(config.USUM);
        formRand.AllowMega = options.AllowMegaForms;
        var targetIndices = options.IncludeInactiveVersionBattles
            ? GetOrderedTotemIndices(config.USUM)
            : GetOrderedTotemIndices(config.ExactVersion, includeInactive: false);

        finalEvolutions ??= Legal.FinalEvolutions_7;
        var evoValidator = new TrainerEvolutionValidator(config);

        int[] allowedAll = specRand.GetAllowedSpecies()
            .Where(s => s > 0 && s <= config.Info.MaxSpeciesID)
            .Distinct()
            .ToArray();
        if (allowedAll.Length == 0)
            allowedAll = Enumerable.Range(1, config.Info.MaxSpeciesID).ToArray();

        var finalAllowedSet = new HashSet<int>(finalEvolutions);
        int[] finalAllowed = allowedAll.Where(finalAllowedSet.Contains).ToArray();
        if (finalAllowed.Length == 0)
            finalAllowed = finalEvolutions.Length > 0 ? finalEvolutions : allowedAll;

        var globalRule = options.GlobalRule ?? new TotemBattleRule { UseGlobal = false };
        var overrides = options.PerTotemOverrides;
        var processedAllies = new HashSet<int>();
        int modifiedTotems = 0;

        foreach (int tIdx in targetIndices.OrderBy(i => i))
        {
            if (tIdx < 0 || tIdx >= encounters.Length)
                continue;

            var totem = encounters[tIdx];
            if (totem.Species <= 0)
                continue;

            TotemBattleRule effectiveRule = globalRule;
            if (overrides != null && overrides.TryGetValue(tIdx, out var custom) && custom != null && !custom.UseGlobal)
                effectiveRule = custom;

            if (effectiveRule.ModifyLevels)
                totem.Level = ScaleLevel(totem.Level, effectiveRule.LevelAmplifier);

            var totemSpecRule = effectiveRule.TotemSpecies ?? new TotemSpeciesRule();
            if (totemSpecRule.Randomize)
            {
                totem.Species = PickSpeciesForRule(totemSpecRule, totem.Species, totem.Level, allowedAll, finalAllowed, evoValidator, config, rng);
                totem.Form = formRand.GetRandomForme(totem.Species);
                totem.Gender = 0;
                totem.Nature = 0;
                totem.RelearnMoves = learnRand.GetCurrentMoves(totem.Species, totem.Form, totem.Level, 4);
            }
            else if (effectiveRule.ModifyLevels)
            {
                totem.RelearnMoves = learnRand.GetCurrentMoves(totem.Species, totem.Form, totem.Level, 4);
            }

            if (effectiveRule.AuraMode != TotemAuraMode.Unchanged && totem.Aura > 0)
                totem.Aura = GetRandomizedAura(totem.Aura, effectiveRule.AuraMode, rng);

            ApplyHeldItemRule(totem, effectiveRule.TotemItem, config, evoValidator, learnRand, rng);

            modifiedTotems++;

            var allySpecRule = effectiveRule.AllySpecies ?? new TotemSpeciesRule();
            var allyItemRule = effectiveRule.AllyItem;
            foreach (int aIdx in GetDirectBattleAllyIndices(encounters, tIdx, allTotemIndices))
            {
                if (!processedAllies.Add(aIdx))
                    continue;

                var ally = encounters[aIdx];
                if (ally.Species <= 0)
                    continue;

                if (effectiveRule.ModifyLevels)
                    ally.Level = ScaleLevel(ally.Level, effectiveRule.LevelAmplifier);

                if (allySpecRule.Randomize)
                {
                    ally.Species = PickSpeciesForRule(allySpecRule, ally.Species, ally.Level, allowedAll, finalAllowed, evoValidator, config, rng);
                    ally.Form = formRand.GetRandomForme(ally.Species);
                    ally.Gender = 0;
                    ally.Nature = 0;
                    ally.RelearnMoves = learnRand.GetCurrentMoves(ally.Species, ally.Form, ally.Level, 4);
                }
                else if (effectiveRule.ModifyLevels)
                {
                    ally.RelearnMoves = learnRand.GetCurrentMoves(ally.Species, ally.Form, ally.Level, 4);
                }

                ApplyHeldItemRule(ally, allyItemRule, config, evoValidator, learnRand, rng);
            }
        }

        return modifiedTotems;
    }

    private static void ApplyHeldItemRule(
        EncounterStatic7 entry,
        TotemHeldItemRule itemRule,
        GameConfig config,
        TrainerEvolutionValidator evoValidator,
        LearnsetRandomizer learnRand,
        Random rng)
    {
        if (itemRule == null || itemRule.Mode == TrainerHeldItemMode.Unchanged)
            return;

        int[] effectiveMoves = entry.RelearnMoves;
        if (effectiveMoves == null || effectiveMoves.All(m => m == 0))
            effectiveMoves = learnRand.GetCurrentMoves(entry.Species, entry.Form, entry.Level, 4);

        if (config.Generation == 7
            && itemRule.Mode == TrainerHeldItemMode.Sensible
            && itemRule.RandomUsableZCrystals
            && rng.Next(100) < 35)
        {
            ushort zCrystal = PickTotemUsableZCrystal(config, entry.Species, entry.Form, effectiveMoves, rng);
            if (zCrystal > 0)
            {
                entry.HeldItem = zCrystal;
                return;
            }
        }

        ushort picked = SensibleHeldItemPicker.PickHeldItem(
            config,
            evoValidator,
            entry.Species,
            entry.Form,
            entry.Level,
            abilitySlot: 1,
            effectiveMoves,
            itemRule.ToTrainerHeldItemOptions(),
            rng);
        if (picked > 0)
            entry.HeldItem = picked;
    }

    private static ushort PickTotemUsableZCrystal(
        GameConfig config,
        int species,
        int form,
        IReadOnlyList<int> moves,
        Random rng)
    {
        if (config?.Moves == null || moves == null || moves.Count == 0)
            return 0;

        int formIdx = config.Personal != null ? config.Personal.GetFormIndex(species, form) : species;
        if (formIdx <= 0 || config.Personal == null || formIdx >= config.Personal.Table.Length)
            formIdx = Math.Clamp(species, 0, (config.Personal?.Table.Length ?? 1) - 1);
        var pi = config.Personal?[formIdx];

        var stabDamaging = new List<int>(moves.Count);
        var anyDamaging = new List<int>(moves.Count);
        foreach (int mvId in moves)
        {
            if (mvId <= 0 || mvId >= config.Moves.Length)
                continue;
            var mv = config.Moves[mvId];
            if (mv.Category is 1 or 2)
            {
                anyDamaging.Add(mvId);
                if (pi != null && (pi.Types[0] == mv.Type || pi.Types[1] == mv.Type))
                    stabDamaging.Add(mvId);
            }
        }

        IReadOnlyList<int> preferred = stabDamaging.Count > 0
            ? stabDamaging
            : anyDamaging.Count > 0 ? anyDamaging : moves;
        return SensibleHeldItemPicker.PickUsableZCrystal(config, preferred, rng);
    }

    private static int PickSpeciesForRule(
        TotemSpeciesRule rule,
        int originalSpecies,
        int level,
        int[] allowedAll,
        int[] finalAllowed,
        TrainerEvolutionValidator evoValidator,
        GameConfig config,
        Random rng)
    {
        int[] pool = GetEvolutionFilteredPool(rule.EvolutionRule, level, allowedAll, finalAllowed, evoValidator);
        if (pool.Length == 0)
            pool = allowedAll;

        return rule.SimilarStrength
            ? PickSimilarStrength(pool, originalSpecies, config, rng)
            : pool[rng.Next(pool.Length)];
    }

    private static int[] GetEvolutionFilteredPool(
        TotemEvolutionRule evoRule,
        int level,
        int[] allowedAll,
        int[] finalAllowed,
        TrainerEvolutionValidator evoValidator)
    {
        switch (evoRule)
        {
            case TotemEvolutionRule.FullyEvolved:
                return finalAllowed;
            case TotemEvolutionRule.MaxEvoForLevel:
            {
                var maxForLvl = allowedAll.Where(s => evoValidator.IsMaxLegalEvolutionForLevel(s, level)).ToArray();
                return maxForLvl.Length > 0 ? maxForLvl : allowedAll;
            }
            default:
                return allowedAll;
        }
    }

    private static int ScaleLevel(int level, decimal factor) => Math.Clamp((int)(level * factor), 1, 100);

    private static int PickSimilarStrength(int[] pool, int originalSpecies, GameConfig config, Random rng)
    {
        if (originalSpecies <= 0 || originalSpecies >= config.Personal.Table.Length)
            return pool[rng.Next(pool.Length)];

        int targetBst = config.Personal[originalSpecies].BST;
        for (int pct = 15; pct <= 65; pct += 15)
        {
            int lo = (targetBst * (100 - pct)) / 100;
            int hi = (targetBst * (100 + pct)) / 100;
            var matches = pool.Where(s => config.Personal[s].BST >= lo && config.Personal[s].BST <= hi).ToList();
            if (matches.Count > 0)
                return matches[rng.Next(matches.Count)];
        }
        return pool[rng.Next(pool.Length)];
    }
}
