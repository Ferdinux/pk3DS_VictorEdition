using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using pk3DS.Core.CTR;
using pk3DS.Core.Structures;
using pk3DS.Core.Structures.PersonalInfo;

namespace pk3DS.Core.Randomizers;

public enum TrainerTier
{
    Regular,
    Important,
    Boss,
}

public enum TrainerHeldItemMode
{
    Unchanged,
    RandomAll,
    Sensible,
}

public enum TrainerEvolutionMode
{
    Unchanged = 0,
    EvolveLegally = 1,
    FullyEvolveOwnLineAtLevel = 2,
}

public sealed class TrainerProtectionOptions
{
    public bool Enabled { get; set; } = true;
    public bool ProtectSpecies { get; set; } = true;
    public bool ProtectMoves { get; set; } = true;
    public bool ProtectItems { get; set; } = true;
    public bool ProtectLevels { get; set; } = true;
    public bool ProtectTeamSize { get; set; } = true;
    public bool ProtectOther { get; set; } = true;

    public bool IsFullyProtected =>
        Enabled &&
        ProtectSpecies &&
        ProtectMoves &&
        ProtectItems &&
        ProtectLevels &&
        ProtectTeamSize &&
        ProtectOther;

    public TrainerProtectionOptions Clone() => new()
    {
        Enabled = Enabled,
        ProtectSpecies = ProtectSpecies,
        ProtectMoves = ProtectMoves,
        ProtectItems = ProtectItems,
        ProtectLevels = ProtectLevels,
        ProtectTeamSize = ProtectTeamSize,
        ProtectOther = ProtectOther,
    };
}

public sealed class TrainerHeldItemOptions
{
    public TrainerHeldItemMode Mode { get; set; } = TrainerHeldItemMode.Unchanged;
    public bool ForBosses { get; set; } = true;
    public bool ForImportant { get; set; } = true;
    public bool ForRegular { get; set; } = true;
    public bool ConsumablesOnly { get; set; }
    public bool HighestLevelOnly { get; set; }
    public bool RandomUsableZCrystals { get; set; }

    public bool AppliesToTier(TrainerTier tier) => tier switch
    {
        TrainerTier.Boss => ForBosses,
        TrainerTier.Important => ForImportant,
        _ => ForRegular,
    };
}

public sealed class TrainerTeamRulesOptions
{
    public int AdditionalBossPokemon { get; set; }
    public int AdditionalImportantPokemon { get; set; }
    public int AdditionalRegularPokemon { get; set; }
    public bool NoEarlyWonderGuard { get; set; }
    public int EarlyWonderGuardMaxLevel { get; set; } = 20;
    public bool AvoidDuplicates { get; set; }
    public bool DiverseTypes { get; set; }
    public int EliteFourUniqueCount { get; set; }
    public bool NoPrematureEvolutions { get; set; }
    public TrainerEvolutionMode EvolutionMode { get; set; } = TrainerEvolutionMode.Unchanged;
    public int ForceFullyEvolvedLevel { get; set; } = 50;

    public int GetAdditionalCount(TrainerTier tier) => Math.Clamp(tier switch
    {
        TrainerTier.Boss => AdditionalBossPokemon,
        TrainerTier.Important => AdditionalImportantPokemon,
        _ => AdditionalRegularPokemon,
    }, 0, 5);
}

/// <summary>
/// Classifies trainers across XY, ORAS, SM, and USUM into Boss / Important / Regular tiers,
/// identifies Elite Four trainers, multi-battle trainers, and early no-buff story trainers.
/// </summary>
public static class TrainerTierClassifier
{
    private static readonly HashSet<int> XyBoss =
    [
        6, 21, 22, 23, 24, 25, 26, 76, 187, 254, 255, 256, 257, 258, 259, 260, 261, 262, 263, 264,
        265, 266, 267, 268, 269, 270, 271, 272, 273, 274, 275, 276, 277, 279, 303, 507, 525, 526,
        559, 560, 561, 562, 602, 613,
    ];

    private static readonly HashSet<int> XyImportant =
    [
        130, 131, 132, 137, 138, 139, 174, 175, 184, 185, 186, 304, 321, 322, 323, 324, 325, 327, 328,
        329, 330, 331, 332, 333, 334, 335, 336, 337, 338, 339, 340, 341, 342, 343, 344, 345, 346, 347,
        348, 349, 350, 351, 435, 436, 437, 438, 439, 470, 471, 472, 473, 474, 475, 476, 477, 478, 479,
        503, 504, 505, 511, 512, 513, 514, 515, 519, 520, 521, 573, 575, 576, 577, 578, 579, 580, 581,
        582, 583, 584, 585, 586, 587, 588, 589, 590, 591, 592, 593, 594, 595, 596, 597, 598, 599, 600,
        601, 604, 605, 606, 607, 608, 609,
    ];

    private static readonly HashSet<int> OrasBoss =
    [
        178, 231, 235, 236, 266, 271, 552, 553, 554, 555, 556, 557, 561, 563, 567, 569, 570, 571, 572,
        680, 713, 898, 909, 910, 911, 912, 913, 942, 943,
    ];

    private static readonly HashSet<int> OrasImportant =
    [
        1, 2, 3, 4, 5, 6, 289, 290, 291, 292, 293, 294, 295, 296, 297, 298, 299, 300, 518, 527, 528,
        529, 530, 531, 532, 583, 674, 675, 676, 677, 678, 679, 683, 684, 685, 686, 687, 688, 689, 690,
        691, 692, 693, 694, 695, 696, 697, 698, 699, 700, 701, 856, 857, 906, 907, 908, 944, 945, 946,
        947,
    ];

    private static readonly HashSet<int> SmBoss =
    [
        23, 90, 129, 131, 138, 149, 152, 153, 154, 155, 156, 158, 235, 236, 349, 350, 351, 352, 359,
        400, 403, 413, 414,
    ];

    private static readonly HashSet<int> SmImportant =
    [
        6, 7, 8, 9, 10, 11, 12, 13, 14, 52, 74, 75, 76, 77, 78, 79, 82, 83, 84, 89, 132, 144, 146,
        167, 185, 215, 216, 217, 218, 219, 220, 221, 222, 238, 239, 240, 241, 356, 357, 358, 360, 396,
        398, 401, 405, 410, 412, 415, 416, 417, 418, 419, 435, 438, 439, 440, 441, 447, 448, 449, 450,
        451, 452, 467, 477, 478, 479, 481, 482, 483, 484,
    ];

    private static readonly HashSet<int> UsumBoss =
    [
        23, 90, 131, 138, 149, 153, 154, 156, 235, 236, 350, 351, 352, 359, 489, 490, 494, 495, 496,
        497, 508, 541, 542, 543, 558, 559, 560, 562, 572, 573, 580, 644, 645, 647, 650,
    ];

    private static readonly HashSet<int> UsumImportant =
    [
        9, 10, 11, 12, 13, 14, 52, 74, 75, 76, 77, 78, 79, 82, 83, 84, 89, 132, 144, 146, 185, 215,
        216, 217, 218, 219, 220, 221, 222, 238, 239, 240, 241, 356, 357, 358, 396, 398, 401, 405, 410,
        412, 415, 416, 417, 418, 419, 438, 439, 440, 441, 447, 448, 449, 450, 451, 452, 477, 478, 479,
        491, 492, 493, 498, 499, 500, 501, 502, 503, 504, 505, 506, 507, 561, 623, 648, 649, 651, 652,
    ];

    private static readonly HashSet<int> XyEliteFour = [187, 269, 270, 271, 276];
    private static readonly HashSet<int> OrasEliteFour = [553, 554, 555, 556, 557];
    private static readonly HashSet<int> SmEliteFour = [129, 149, 152, 153, 156, 413, 414];
    private static readonly HashSet<int> UsumEliteFour = [149, 153, 156, 489, 494, 495, 496];

    private static readonly HashSet<int> XyMulti = [108, 111, 348, 350, 438, 439, 470, 472, 476, 610, 611, 612];
    private static readonly HashSet<int> OrasMulti = [683, 687, 688, 691, 694, 698, 900, 901, 902, 903, 904, 905];
    private static readonly HashSet<int> SmMulti =
    [
        92, 93, 97, 98, 134, 136, 141, 227, 241, 262, 265, 270, 278, 280, 299, 303, 307, 315, 316,
        331, 332, 371, 372, 373, 374, 375, 376, 421, 422, 425, 426, 429, 430, 442, 443, 444, 453,
        454, 455, 456,
    ];
    private static readonly HashSet<int> UsumMulti =
    [
        92, 93, 97, 98, 134, 136, 141, 178, 227, 241, 262, 265, 270, 278, 280, 299, 303, 307, 315,
        316, 331, 332, 371, 372, 373, 374, 375, 376, 421, 422, 425, 426, 429, 430, 442, 443, 444,
        453, 454, 455, 456, 511, 514, 515, 521, 529, 530, 534, 544, 557, 561, 578, 586, 595, 613,
        617, 618, 619, 620, 626,
    ];

    private static readonly HashSet<int> XyNoBuff = [137, 138, 139, 188];
    private static readonly HashSet<int> OrasNoBuff = [1, 2, 3, 4, 5, 6];
    private static readonly HashSet<int> SmNoBuff = [6, 7, 8, 81, 82, 83, 84, 185];
    private static readonly HashSet<int> UsumNoBuff = [491, 492, 493, 81, 82, 83, 84, 185];

    public static string GetGameKey(GameConfig config) => config?.GameKey ?? "Unknown";

    public static TrainerTier GetTier(GameConfig config, int trainerId)
    {
        if (config == null || trainerId <= 0)
            return TrainerTier.Regular;

        if (config.XY)
            return XyBoss.Contains(trainerId) ? TrainerTier.Boss : XyImportant.Contains(trainerId) ? TrainerTier.Important : TrainerTier.Regular;
        if (config.ORAS)
            return OrasBoss.Contains(trainerId) ? TrainerTier.Boss : OrasImportant.Contains(trainerId) ? TrainerTier.Important : TrainerTier.Regular;
        if (config.USUM)
            return UsumBoss.Contains(trainerId) ? TrainerTier.Boss : UsumImportant.Contains(trainerId) ? TrainerTier.Important : TrainerTier.Regular;
        if (config.SM)
            return SmBoss.Contains(trainerId) ? TrainerTier.Boss : SmImportant.Contains(trainerId) ? TrainerTier.Important : TrainerTier.Regular;

        return TrainerTier.Regular;
    }

    public static HashSet<int> GetEliteFourIndices(GameConfig config)
    {
        if (config == null) return [];
        if (config.XY) return [.. XyEliteFour];
        if (config.ORAS) return [.. OrasEliteFour];
        if (config.USUM) return [.. UsumEliteFour];
        if (config.SM) return [.. SmEliteFour];
        return [];
    }

    public static bool IsMultiBattleTrainer(GameConfig config, int trainerId)
    {
        if (config == null) return false;
        if (config.XY) return XyMulti.Contains(trainerId);
        if (config.ORAS) return OrasMulti.Contains(trainerId);
        if (config.USUM) return UsumMulti.Contains(trainerId);
        if (config.SM) return SmMulti.Contains(trainerId);
        return false;
    }

    public static bool IsNoBuffTrainer(GameConfig config, int trainerId)
    {
        if (config == null) return false;
        if (config.XY) return XyNoBuff.Contains(trainerId);
        if (config.ORAS) return OrasNoBuff.Contains(trainerId);
        if (config.USUM) return UsumNoBuff.Contains(trainerId);
        if (config.SM) return SmNoBuff.Contains(trainerId);
        return false;
    }

    public static bool IsGen7RoyalTrainer(GameConfig config, int trainerId) =>
        config is { Generation: 7 } && trainerId is 81 or 82 or 83 or 84 or 185;
}

/// <summary>
/// Precomputes minimum evolution levels and outgoing evolution flags for Gen 6 / Gen 7,
/// plus live Wonder Guard detection against Personal data.
/// </summary>
public sealed class TrainerEvolutionValidator
{
    public const int WonderGuardAbilityId = 25;

    private static readonly HashSet<int> LevelBasedMethodsGen6 =
    [
        4, 9, 10, 11, 12, 13, 14, 23, 24, 28, 30, 31, 32, 33, 34,
    ];

    private sealed record EvolutionEdge(int TargetSpecies, int TargetForm, int Method, int LevelThreshold, int EstimatedLevel);

    private readonly GameConfig config;
    private readonly int maxSpecies;
    private readonly bool[] hasEvolutionsFrom;
    private readonly bool[] hasIncomingSpecies;
    private readonly int[] minLegalLevel;
    private readonly List<EvolutionEdge>[] forwardEdges;

    public TrainerEvolutionValidator(GameConfig config)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        maxSpecies = config.MaxSpeciesID;
        int evosLen = config.Evolutions?.Length ?? (maxSpecies + 1);
        int tableSize = Math.Max(maxSpecies + 1, evosLen);
        hasEvolutionsFrom = new bool[maxSpecies + 1];
        hasIncomingSpecies = new bool[maxSpecies + 1];
        minLegalLevel = new int[maxSpecies + 1];
        forwardEdges = new List<EvolutionEdge>[tableSize];
        Array.Fill(minLegalLevel, 1);

        BuildEvolutionFloorTable();
    }

    private void BuildEvolutionFloorTable()
    {
        var evos = config.Evolutions;
        if (evos == null || evos.Length == 0)
            return;

        // First mark which base species can evolve.
        var incoming = new List<(int From, int RawLevel)>[maxSpecies + 1];
        for (int s = 1; s <= maxSpecies; s++)
            incoming[s] = [];

        int limit = Math.Min(maxSpecies, evos.Length - 1);
        for (int s = 1; s <= limit; s++)
        {
            var list = evos[s]?.PossibleEvolutions;
            if (list == null)
                continue;

            foreach (var evo in list)
            {
                if (evo.Method == 0 || evo.Species <= 0 || evo.Species > maxSpecies || evo.Species == s)
                    continue;
                if (evo.Method == 15) // Shedinja extra spawn from Nincada
                {
                    hasEvolutionsFrom[s] = true;
                    continue;
                }

                hasEvolutionsFrom[s] = true;
                int estLevel = EstimateEvolutionLevel(evo);
                incoming[evo.Species].Add((s, estLevel));
            }
        }

        // Propagate floors conservatively for chained evolutions without cycling.
        bool changed = true;
        int guard = 0;
        for (int s = 1; s <= maxSpecies; s++)
            hasIncomingSpecies[s] = incoming[s].Count > 0;
        var hasIncoming = hasIncomingSpecies;

        while (changed && guard++ < 6)
        {
            changed = false;
            for (int target = 1; target <= maxSpecies; target++)
            {
                if (incoming[target].Count == 0)
                    continue;

                int minFromAllPaths = int.MaxValue;
                foreach (var (from, rawLvl) in incoming[target])
                {
                    int effectiveLvl = rawLvl > 0
                        ? rawLvl
                        : (hasEvolutionsFrom[target] ? 20 : (hasIncoming[from] ? 36 : 30));
                    int pathLevel = Math.Max(minLegalLevel[from], effectiveLvl);
                    if (pathLevel < minFromAllPaths)
                        minFromAllPaths = pathLevel;
                }

                if (minFromAllPaths < int.MaxValue && minFromAllPaths > minLegalLevel[target])
                {
                    minLegalLevel[target] = minFromAllPaths;
                    changed = true;
                }
            }
        }

        // Build forward evolution edges for all base and alt-form entries.
        for (int idx = 1; idx < evos.Length && idx < forwardEdges.Length; idx++)
        {
            var list = evos[idx]?.PossibleEvolutions;
            if (list == null)
                continue;

            var edges = new List<EvolutionEdge>();
            foreach (var evo in list)
            {
                if (evo.Method == 0 || evo.Species <= 0 || evo.Species > maxSpecies)
                    continue;
                if (evo.Method == 15) // Skip Shedinja bonus slot
                    continue;

                int rawLvl = EstimateEvolutionLevel(evo);
                int estimatedLvl;
                if (rawLvl > 0)
                {
                    estimatedLvl = rawLvl;
                }
                else if (evo.Method == 21) // Level Up with Move
                {
                    estimatedLvl = FindMoveLearnLevel(idx, evo.Argument);
                }
                else
                {
                    int targetIdx = config.Personal != null && evo.Form > 0
                        ? config.Personal.GetFormIndex(evo.Species, evo.Form)
                        : evo.Species;
                    bool targetCanEvolve = targetIdx > 0 && targetIdx < evos.Length &&
                        (evos[targetIdx]?.PossibleEvolutions?.Any(e => e.Method != 0 && e.Method != 15 && e.Species > 0) == true);
                    estimatedLvl = (targetCanEvolve || HasEvolutions(evo.Species)) ? 20 : 35;
                }

                edges.Add(new EvolutionEdge(evo.Species, evo.Form, evo.Method, rawLvl, estimatedLvl));
            }

            if (edges.Count > 0)
                forwardEdges[idx] = edges;
        }
    }

    private int FindMoveLearnLevel(int entryIndex, int moveId)
    {
        var learnsets = config.Learnsets;
        if (learnsets == null || moveId <= 0 || entryIndex <= 0 || entryIndex >= learnsets.Length)
            return 35;

        var ls = learnsets[entryIndex];
        if (ls?.Moves == null || ls.Levels == null)
            return 35;

        for (int i = 0; i < ls.Moves.Length && i < ls.Levels.Length; i++)
        {
            if (ls.Moves[i] == moveId && ls.Levels[i] > 1)
                return ls.Levels[i];
        }
        return 35;
    }

    /// <summary>
    /// Evolves a team Pokémon along its own legal evolution chain based on level and mode,
    /// without swapping it to an unrelated species.
    /// </summary>
    public (int Species, int Form) EvolveTeamPokemon(
        int species,
        int form,
        int level,
        TrainerEvolutionMode mode,
        int forceLevel,
        Random rng)
    {
        if (mode == TrainerEvolutionMode.Unchanged || species <= 0 || species > maxSpecies)
            return (species, form);

        if (mode == TrainerEvolutionMode.FullyEvolveOwnLineAtLevel && level < forceLevel)
            return (species, form);

        int curSpecies = species;
        int curForm = form;
        var visited = new HashSet<(int, int)> { (curSpecies, curForm) };

        for (int hop = 0; hop < 4; hop++)
        {
            int entryIdx = config.Personal != null
                ? config.Personal.GetFormIndex(curSpecies, curForm)
                : curSpecies;
            if (entryIdx <= 0 || entryIdx >= forwardEdges.Length)
                entryIdx = curSpecies;

            var edges = (entryIdx > 0 && entryIdx < forwardEdges.Length ? forwardEdges[entryIdx] : null)
                ?? (curSpecies > 0 && curSpecies < forwardEdges.Length ? forwardEdges[curSpecies] : null);
            if (edges == null || edges.Count == 0)
                break;

            List<EvolutionEdge> candidates = mode == TrainerEvolutionMode.EvolveLegally
                ? edges.Where(e => e.EstimatedLevel <= level && e.TargetSpecies != curSpecies).ToList()
                : edges.Where(e => e.TargetSpecies != curSpecies).ToList();

            if (candidates.Count == 0)
                break;

            var chosen = candidates[rng.Next(candidates.Count)];
            int nextSpecies = chosen.TargetSpecies;
            int nextForm = chosen.TargetForm >= 0 ? chosen.TargetForm : curForm;
            if (config.Personal != null && nextSpecies > 0 && nextSpecies < config.Personal.Table.Length)
            {
                if (nextForm < 0 || nextForm >= config.Personal[nextSpecies].FormeCount)
                    nextForm = 0;
            }
            else if (nextForm < 0)
            {
                nextForm = 0;
            }

            if (!visited.Add((nextSpecies, nextForm)))
                break;

            curSpecies = nextSpecies;
            curForm = nextForm;
        }

        return (curSpecies, curForm);
    }

    private int EstimateEvolutionLevel(EvolutionMethod evo)
    {
        if (config.Generation == 6)
            return LevelBasedMethodsGen6.Contains(evo.Method) && evo.Argument is > 0 and <= 100 ? evo.Argument : 0;

        return evo.Level is > 0 and <= 100 ? evo.Level : 0;
    }

    public bool HasEvolutions(int species) =>
        species > 0 && species < hasEvolutionsFrom.Length && hasEvolutionsFrom[species];

    public bool HasIncomingEvolution(int species) =>
        species > 0 && species < hasIncomingSpecies.Length && hasIncomingSpecies[species];

    /// <summary>
    /// 0 = Single-stage (no pre-evo and no evo), 1 = Base of evolving line, 2 = Middle stage, 3 = Evolved final stage.
    /// </summary>
    public int GetEvolutionStage(int species)
    {
        bool inc = HasIncomingEvolution(species);
        bool outg = HasEvolutions(species);
        if (!inc && !outg) return 0;
        if (!inc && outg) return 1;
        if (inc && outg) return 2;
        return 3;
    }

    public bool HasTwoFutureEvolutions(int species)
    {
        if (species <= 0 || species >= forwardEdges.Length)
            return false;
        var first = forwardEdges[species];
        if (first == null || first.Count == 0)
            return false;

        foreach (var e1 in first)
        {
            if (e1.TargetSpecies <= 0 || e1.TargetSpecies == species || e1.TargetSpecies >= forwardEdges.Length)
                continue;
            var second = forwardEdges[e1.TargetSpecies];
            if (second != null && second.Any(e2 => e2.TargetSpecies > 0 && e2.TargetSpecies != e1.TargetSpecies && e2.TargetSpecies != species))
                return true;
        }
        return false;
    }

    public bool IsPrematureEvolution(int species, int level) =>
        species > 0 && species < minLegalLevel.Length && level < minLegalLevel[species];

    /// <summary>
    /// Returns true if <paramref name="species"/> is legally obtainable at <paramref name="level"/>
    /// and has no outgoing evolution whose estimated threshold is at or below <paramref name="level"/>.
    /// </summary>
    public bool IsMaxLegalEvolutionForLevel(int species, int level)
    {
        if (species <= 0 || species > maxSpecies)
            return false;
        if (IsPrematureEvolution(species, level))
            return false;

        var edges = species < forwardEdges.Length ? forwardEdges[species] : null;
        if (edges != null)
        {
            for (int i = 0; i < edges.Count; i++)
            {
                var edge = edges[i];
                if (edge.TargetSpecies > 0 && edge.TargetSpecies != species && edge.EstimatedLevel <= level)
                    return false;
            }
        }
        return true;
    }

    public static bool HasWonderGuard(GameConfig config, int species, int form = 0)
    {
        if (config?.Personal == null || species <= 0)
            return false;

        int idx = config.Personal.GetFormIndex(species, form);
        if (idx <= 0 || idx >= config.Personal.Table.Length)
            idx = species;
        if (idx <= 0 || idx >= config.Personal.Table.Length)
            return false;

        var abils = config.Personal[idx].Abilities;
        for (int i = 0; i < abils.Length; i++)
        {
            if (abils[i] == WonderGuardAbilityId)
                return true;
        }
        return false;
    }
}

/// <summary>
/// Picks competitive / sensible held items matching species, abilities, moves, and 4x/2x weaknesses,
/// plus usable Z-Crystals in Gen 7, following UPR FVX item tables verified against XY/ORAS/USUM item IDs.
/// </summary>
public static class SensibleHeldItemPicker
{
    // Gen 6/7 Type indices:
    // 0:Normal, 1:Fighting, 2:Flying, 3:Poison, 4:Ground, 5:Rock, 6:Bug, 7:Ghost, 8:Steel,
    // 9:Fire, 10:Water, 11:Grass, 12:Electric, 13:Psychic, 14:Ice, 15:Dragon, 16:Dark, 17:Fairy
    // Values in 2x units: 0 = 0x, 1 = 0.5x, 2 = 1x, 4 = 2x.
    public static readonly int[,] TypeEffectiveness =
    {
        //Def: Nrm Fgt Fly Psn Gnd Rck Bug Gst Stl Fir Wat Grs Elc Psy Ice Drg Drk Fry
        {       2,  2,  2,  2,  2,  1,  2,  0,  1,  2,  2,  2,  2,  2,  2,  2,  2,  2 }, // Normal
        {       4,  2,  1,  1,  2,  4,  1,  0,  4,  2,  2,  2,  2,  1,  4,  2,  4,  1 }, // Fighting
        {       2,  4,  2,  2,  2,  1,  4,  2,  1,  2,  2,  4,  1,  2,  2,  2,  2,  2 }, // Flying
        {       2,  2,  2,  1,  1,  1,  2,  1,  0,  2,  2,  4,  2,  2,  2,  2,  2,  4 }, // Poison
        {       2,  2,  0,  4,  2,  4,  1,  2,  4,  4,  2,  1,  4,  2,  2,  2,  2,  2 }, // Ground
        {       2,  1,  4,  2,  1,  2,  4,  2,  1,  4,  2,  2,  2,  2,  4,  2,  2,  2 }, // Rock
        {       2,  1,  1,  1,  2,  2,  2,  1,  1,  1,  2,  4,  2,  4,  2,  2,  4,  1 }, // Bug
        {       0,  2,  2,  2,  2,  2,  2,  4,  2,  2,  2,  2,  2,  4,  2,  2,  1,  2 }, // Ghost
        {       2,  2,  2,  2,  2,  4,  2,  2,  1,  1,  1,  2,  1,  2,  4,  2,  2,  4 }, // Steel
        {       2,  2,  2,  2,  2,  1,  4,  2,  4,  1,  1,  4,  2,  2,  4,  1,  2,  2 }, // Fire
        {       2,  2,  2,  2,  4,  4,  2,  2,  2,  4,  1,  1,  2,  2,  2,  1,  2,  2 }, // Water
        {       2,  2,  1,  1,  4,  4,  1,  2,  1,  1,  4,  1,  2,  2,  2,  1,  2,  2 }, // Grass
        {       2,  2,  4,  2,  0,  2,  2,  2,  2,  2,  4,  1,  1,  2,  2,  1,  2,  2 }, // Electric
        {       2,  4,  2,  4,  2,  2,  2,  2,  1,  2,  2,  2,  2,  1,  2,  2,  0,  2 }, // Psychic
        {       2,  2,  4,  2,  4,  2,  2,  2,  1,  1,  1,  4,  2,  2,  1,  4,  2,  2 }, // Ice
        {       2,  2,  2,  2,  2,  2,  2,  2,  1,  2,  2,  2,  2,  2,  2,  4,  2,  0 }, // Dragon
        {       2,  1,  2,  2,  2,  2,  2,  4,  2,  2,  2,  2,  2,  4,  2,  2,  1,  1 }, // Dark
        {       2,  4,  2,  1,  2,  2,  2,  2,  1,  1,  2,  2,  2,  2,  2,  4,  4,  2 }, // Fairy
    };

    internal static readonly int[] ConsumableHeldItemsGen6 =
    [
        149, 150, 151, 152, 153, 154, 155, 156, 157, 158, 159, 160, 161, 162, 163,
        184, 185, 186, 187, 188, 189, 190, 191, 192, 193, 194, 195, 196, 197, 198,
        199, 200, 201, 202, 203, 204, 205, 206, 207, 208, 209, 210, 211, 212,
        43, 214, 219, 271, 275,
        541, 542, 545, 546, 547,
        548, 549, 550, 551, 552, 553, 554, 555, 556, 557, 558, 559, 560, 561, 562, 563, 564, 715,
        639, 648, 649, 686, 687, 688,
    ];

    internal static readonly int[] ConsumableHeldItemsGen7 =
    [
        .. ConsumableHeldItemsGen6, 846, 881, 882, 883, 884,
    ];

    internal static readonly int[] NonConsumableHeldItemsGen6 =
    [
        213, 217, 220, 221, 222, 230, 232, 233, 234, 237, 238, 239, 240, 241, 242, 243, 244, 245,
        246, 247, 248, 249, 250, 251, 253, 254, 255, 265, 266, 267, 268, 269, 270, 272, 273, 276,
        277, 278, 279, 280, 281, 282, 283, 284, 285, 286, 287, 288, 295, 296, 297,
        298, 299, 300, 301, 302, 303, 304, 305, 306, 307, 308, 309, 310, 311, 312, 313,
        314, 315, 316, 317, 318, 326, 327,
        538, 539, 540, 543, 544, 640, 644, 650,
    ];

    internal static readonly int[] NonConsumableHeldItemsGen7 =
    [
        .. NonConsumableHeldItemsGen6, 879, 880,
    ];

    private static readonly int[] GeneralPurposeConsumablesGen6 =
    [
        149, 150, 151, 152, 153, 154, 155, 156, 157, 158, // Cheri..Sitrus
        202, 203, 205, 206, 207, 208, 209, 210, 211, 212, // Stat/Pinch berries
        43, 214, 219, 275,                                // Berry Juice, White Herb, Mental Herb, Focus Sash
        542, 545, 546, 547,                               // Red Card, Absorb Bulb, Cell Battery, Eject Button
        639, 648, 649, 687, 688,                          // Weakness Policy, Luminous Moss, Snowball, Kee Berry, Maranga Berry
    ];

    private static readonly int[] GeneralPurposeConsumablesGen7 =
    [
        .. GeneralPurposeConsumablesGen6, 159, 160, 161, 162, 163, 846, // Figy..Iapapa (50% HP in Gen 7) + Adrenaline Orb
    ];

    private static readonly int[] GeneralPurposeNonConsumablesGen6 =
    [
        213, 217, 221, 230, 232, 234, 253, 255, 265, 268, 270, 276, 280, 295, 326, 327, // Leftovers, Life Orb, Scope Lens, Expert Belt, etc.
        539, 540, 650,                                                                  // Float Stone, Rocky Helmet, Safety Goggles
    ];

    private static readonly int[] GeneralPurposeNonConsumablesGen7 =
    [
        .. GeneralPurposeNonConsumablesGen6, 880, // Protective Pads
    ];

    private static readonly Dictionary<int, int> WeaknessReducingBerries = new()
    {
        [0] = 200,  // Normal -> Chilan Berry
        [1] = 189,  // Fighting -> Chople Berry
        [2] = 192,  // Flying -> Coba Berry
        [3] = 190,  // Poison -> Kebia Berry
        [4] = 191,  // Ground -> Shuca Berry
        [5] = 195,  // Rock -> Charti Berry
        [6] = 194,  // Bug -> Tanga Berry
        [7] = 196,  // Ghost -> Kasib Berry
        [8] = 199,  // Steel -> Babiri Berry
        [9] = 184,  // Fire -> Occa Berry
        [10] = 185, // Water -> Passho Berry
        [11] = 187, // Grass -> Rindo Berry
        [12] = 186, // Electric -> Wacan Berry
        [13] = 193, // Psychic -> Payapa Berry
        [14] = 188, // Ice -> Yache Berry
        [15] = 197, // Dragon -> Haban Berry
        [16] = 198, // Dark -> Colbur Berry
        [17] = 686, // Fairy -> Roseli Berry
    };

    private static readonly Dictionary<int, int> ConsumableTypeBoostingGems = new()
    {
        [0] = 564,  // Normal Gem
        [1] = 553,  // Fighting Gem
        [2] = 556,  // Flying Gem
        [3] = 554,  // Poison Gem
        [4] = 555,  // Ground Gem
        [5] = 559,  // Rock Gem
        [6] = 558,  // Bug Gem
        [7] = 560,  // Ghost Gem
        [8] = 563,  // Steel Gem
        [9] = 548,  // Fire Gem
        [10] = 549, // Water Gem
        [11] = 551, // Grass Gem
        [12] = 550, // Electric Gem
        [13] = 557, // Psychic Gem
        [14] = 552, // Ice Gem
        [15] = 561, // Dragon Gem
        [16] = 562, // Dark Gem
        [17] = 715, // Fairy Gem
    };

    private static readonly Dictionary<int, int[]> TypeBoostingItems = new()
    {
        [0] = [251],                  // Silk Scarf
        [1] = [241, 303],             // Black Belt, Fist Plate
        [2] = [244, 306],             // Sharp Beak, Sky Plate
        [3] = [245, 304],             // Poison Barb, Toxic Plate
        [4] = [237, 305],             // Soft Sand, Earth Plate
        [5] = [238, 309, 315],        // Hard Stone, Stone Plate, Rock Incense
        [6] = [222, 308],             // Silver Powder, Insect Plate
        [7] = [247, 310],             // Spell Tag, Spooky Plate
        [8] = [233, 313],             // Metal Coat, Iron Plate
        [9] = [249, 298],             // Charcoal, Flame Plate
        [10] = [243, 254, 299, 317],  // Mystic Water, Sea Incense, Splash Plate, Wave Incense
        [11] = [239, 301, 318],       // Miracle Seed, Meadow Plate, Rose Incense
        [12] = [242, 300],            // Magnet, Zap Plate
        [13] = [248, 307, 314],       // Twisted Spoon, Mind Plate, Odd Incense
        [14] = [246, 302],            // Never-Melt Ice, Icicle Plate
        [15] = [250, 311],            // Dragon Fang, Draco Plate
        [16] = [240, 312],            // Black Glasses, Dread Plate
        [17] = [644],                 // Pixie Plate
    };

    private static readonly Dictionary<int, int[]> MoveBoostingItems = new()
    {
        // Two-turn Power Herb moves
        [13] = [271], [19] = [271], [76] = [271], [91] = [271],
        [130] = [271], [143] = [271], [291] = [271], [340] = [271],
        // Fling / Trick / Switcheroo / Trick Room / Facade / Psycho Shift
        [374] = [272, 273, 278],
        [271] = [272, 273, 543],
        [415] = [272, 273, 543],
        [433] = [278],
        [263] = [272, 273],
        [375] = [272, 273],
        // Screens
        [113] = [269], [115] = [269],
        // Weather
        [258] = [282], [201] = [283], [241] = [284], [240] = [285],
        // Trapping / multi-turn
        [20] = [286, 544], [35] = [286, 544], [83] = [286, 544], [128] = [286, 544],
        [250] = [286, 544], [328] = [286, 544], [463] = [286, 544], [611] = [286, 544],
        [200] = [286], [253] = [286],
        // Drain / Healing over time (Big Root)
        [71] = [296], [72] = [296], [73] = [296], [138] = [296], [141] = [296],
        [202] = [296], [275] = [296], [392] = [296], [409] = [296], [532] = [296],
        [570] = [296], [577] = [296], [613] = [296], [668] = [296],
        // Terrains (Gen 7 Terrain Extender)
        [580] = [879], [581] = [879], [604] = [879], [678] = [879],
    };

    private static readonly Dictionary<int, int[]> AbilityBoostingItems = new()
    {
        [62] = [272, 273], // Guts -> Toxic Orb, Flame Orb
        [98] = [288, 270], // Magic Guard -> Sticky Barb, Life Orb
        [2] = [285],       // Drizzle -> Damp Rock
        [70] = [284],      // Drought -> Heat Rock
        [45] = [283],      // Sand Stream -> Smooth Rock
        [117] = [282],     // Snow Warning -> Icy Rock
        [226] = [879],     // Electric Surge -> Terrain Extender
        [227] = [879],     // Psychic Surge -> Terrain Extender
        [228] = [879],     // Misty Surge -> Terrain Extender
        [229] = [879],     // Grassy Surge -> Terrain Extender
    };

    private static readonly Dictionary<int, int> ConsumableAbilityBoostingItems = new()
    {
        [226] = 881, // Electric Surge -> Electric Seed
        [227] = 882, // Psychic Surge -> Psychic Seed
        [228] = 883, // Misty Surge -> Misty Seed
        [229] = 884, // Grassy Surge -> Grassy Seed
    };

    private static readonly Dictionary<int, int[]> SpeciesBoostingItems = new()
    {
        [483] = [135],      // Dialga -> Adamant Orb
        [484] = [136],      // Palkia -> Lustrous Orb
        [380] = [225],      // Latias -> Soul Dew
        [381] = [225],      // Latios -> Soul Dew
        [366] = [226, 227], // Clamperl -> Deep Sea Tooth / Scale
        [25] = [236],       // Pikachu -> Light Ball
        [113] = [256],      // Chansey -> Lucky Punch
        [132] = [257, 274], // Ditto -> Metal Powder / Quick Powder
        [104] = [258],      // Cubone -> Thick Club
        [105] = [258],      // Marowak -> Thick Club
        [83] = [259],       // Farfetch'd -> Leek / Stick
    };

    private static readonly Dictionary<int, int> HeldZCrystalsByType = new()
    {
        [0] = 776,  // Normalium Z
        [1] = 782,  // Fightinium Z
        [2] = 785,  // Flyinium Z
        [3] = 783,  // Poisonium Z
        [4] = 784,  // Groundium Z
        [5] = 788,  // Rockium Z
        [6] = 787,  // Buginium Z
        [7] = 789,  // Ghostium Z
        [8] = 792,  // Steelium Z
        [9] = 777,  // Firium Z
        [10] = 778, // Waterium Z
        [11] = 780, // Grassium Z
        [12] = 779, // Electrium Z
        [13] = 786, // Psychium Z
        [14] = 781, // Icium Z
        [15] = 790, // Dragonium Z
        [16] = 791, // Darkinium Z
        [17] = 793, // Fairium Z
    };

    private static readonly HashSet<int> SpeciesSpecificHeldZCrystals =
    [
        794, 798, 799, 800, 801, 802, 803, 804, 805, 806, 835,
        924, 925, 926, 927, 928, 929,
    ];

    public static bool IsGenericZCrystal(int itemId) => itemId is >= 776 and <= 793;

    public static bool IsSpeciesSpecificZCrystal(int itemId) => SpeciesSpecificHeldZCrystals.Contains(itemId);

    public static bool IsAnyZCrystal(int itemId) => IsGenericZCrystal(itemId) || IsSpeciesSpecificZCrystal(itemId);

    public static bool DoesSpeciesMatchSpecificZCrystal(int species, int form, int itemId) => itemId switch
    {
        794 => species == 25 && form == 0,                                  // Pikanium Z -> Pikachu
        798 => species == 724,                                              // Decidium Z -> Decidueye
        799 => species == 727,                                              // Incinium Z -> Incineroar
        800 => species == 730,                                              // Primarium Z -> Primarina
        801 => species is 785 or 786 or 787 or 788,                         // Tapunium Z -> Tapus
        802 => species == 802,                                              // Marshadium Z -> Marshadow
        803 => species == 26 && form == 1,                                  // Aloraichium Z -> Alolan Raichu
        804 => species == 143,                                              // Snorlium Z -> Snorlax
        805 => species == 133,                                              // Eevium Z -> Eevee
        806 => species == 151,                                              // Mewnium Z -> Mew
        835 => species == 25 && form is >= 1 and <= 7,                      // Pikashunium Z -> Cap Pikachu
        924 => species == 778,                                              // Mimikium Z -> Mimikyu
        925 => species == 745,                                              // Lycanium Z -> Lycanroc
        926 => species == 784,                                              // Kommonium Z -> Kommo-o
        927 => species == 791 || (species == 800 && form == 1),             // Solganium Z -> Solgaleo / Dusk Mane Necrozma
        928 => species == 792 || (species == 800 && form == 2),             // Lunalium Z -> Lunala / Dawn Wings Necrozma
        929 => species == 800 && form is 1 or 2,                            // Ultranecrozium Z -> Dusk Mane / Dawn Wings Necrozma
        _ => false,
    };

    public static ushort PickUsableZCrystal(GameConfig config, IReadOnlyList<int> moves, Random rng)
    {
        if (config?.Moves == null || moves == null)
            return 0;
        rng ??= Util.Rand;

        var validTypes = new List<int>(moves.Count);
        foreach (int mv in moves)
        {
            if (mv > 0 && mv < config.Moves.Length && HeldZCrystalsByType.ContainsKey(config.Moves[mv].Type))
                validTypes.Add(config.Moves[mv].Type);
        }

        if (validTypes.Count == 0)
            return 0;

        int chosenType = validTypes[rng.Next(validTypes.Count)];
        return (ushort)HeldZCrystalsByType[chosenType];
    }

    public static ushort PickHeldItem(
        GameConfig config,
        TrainerEvolutionValidator evoValidator,
        int species,
        int form,
        int level,
        int abilitySlot,
        IReadOnlyList<int> moves,
        TrainerHeldItemOptions opts,
        Random rng)
    {
        if (config == null || opts == null || opts.Mode == TrainerHeldItemMode.Unchanged)
            return 0;
        rng ??= Util.Rand;

        bool isGen7 = config.Generation == 7;
        int maxItemId = config.Info?.MaxItemID ?? (isGen7 ? 959 : 775);

        if (opts.Mode == TrainerHeldItemMode.RandomAll)
        {
            var rawPool = opts.ConsumablesOnly
                ? (isGen7 ? ConsumableHeldItemsGen7 : ConsumableHeldItemsGen6)
                : [.. (isGen7 ? ConsumableHeldItemsGen7 : ConsumableHeldItemsGen6), .. (isGen7 ? NonConsumableHeldItemsGen7 : NonConsumableHeldItemsGen6)];
            var validRaw = rawPool.Where(id => id > 0 && id <= maxItemId).ToList();
            return validRaw.Count > 0 ? (ushort)validRaw[rng.Next(validRaw.Count)] : (ushort)0;
        }

        // Sensible (Competitive) mode
        var candidates = new List<int>(64);
        int freqBoost = opts.ConsumablesOnly ? 6 : 8;
        candidates.AddRange(isGen7 ? GeneralPurposeConsumablesGen7 : GeneralPurposeConsumablesGen6);
        if (!opts.ConsumablesOnly)
            candidates.AddRange(isGen7 ? GeneralPurposeNonConsumablesGen7 : GeneralPurposeNonConsumablesGen6);

        int damagingMoves = 0;
        if (moves != null)
        {
            foreach (int mvId in moves)
            {
                if (mvId <= 0 || mvId >= config.Moves.Length)
                    continue;
                var mv = config.Moves[mvId];
                int mvType = mv.Type;

                if (mv.Category == 1) // Physical
                {
                    damagingMoves++;
                    candidates.Add(201); // Liechi Berry
                    if (ConsumableTypeBoostingGems.TryGetValue(mvType, out int gem))
                        candidates.Add(gem);
                    if (!opts.ConsumablesOnly)
                    {
                        if (TypeBoostingItems.TryGetValue(mvType, out var boostItems))
                            candidates.AddRange(boostItems);
                        candidates.Add(220); // Choice Band
                        candidates.Add(266); // Muscle Band
                    }
                }
                else if (mv.Category == 2) // Special
                {
                    damagingMoves++;
                    candidates.Add(204); // Petaya Berry
                    if (ConsumableTypeBoostingGems.TryGetValue(mvType, out int gem))
                        candidates.Add(gem);
                    if (!opts.ConsumablesOnly)
                    {
                        if (TypeBoostingItems.TryGetValue(mvType, out var boostItems))
                            candidates.AddRange(boostItems);
                        candidates.Add(267); // Wise Glasses
                        candidates.Add(297); // Choice Specs
                    }
                }

                if (!opts.ConsumablesOnly && MoveBoostingItems.TryGetValue(mvId, out var mvItems))
                    candidates.AddRange(mvItems);
            }
        }

        if (!opts.ConsumablesOnly && damagingMoves >= 2)
            candidates.Add(640); // Assault Vest

        // Species personal data (types + effective ability)
        int formIdx = config.Personal.GetFormIndex(species, form);
        if (formIdx <= 0 || formIdx >= config.Personal.Table.Length)
            formIdx = Math.Clamp(species, 0, config.Personal.Table.Length - 1);
        var pi = config.Personal[formIdx];

        int type1 = pi.Types[0];
        int type2 = pi.Types[1];
        int groundEff = 2;

        for (int atk = 0; atk < 18; atk++)
        {
            int eff = TypeEffectiveness[atk, type1];
            if (type2 != type1)
                eff = (eff * TypeEffectiveness[atk, type2]) / 2;

            if (atk == 4)
                groundEff = eff;

            if (WeaknessReducingBerries.TryGetValue(atk, out int berry))
            {
                if (eff == 4)
                {
                    candidates.Add(berry);
                }
                else if (eff == 8) // 4x weakness
                {
                    for (int k = 0; k < freqBoost; k++)
                        candidates.Add(berry);
                }
            }
        }

        int normalEff = TypeEffectiveness[0, type1];
        if (type2 != type1)
            normalEff = (normalEff * TypeEffectiveness[0, type2]) / 2;
        if (normalEff == 2 && WeaknessReducingBerries.TryGetValue(0, out int chilan))
            candidates.Add(chilan);

        int effectiveAbility = ResolveAbilityId(pi, abilitySlot);
        if (effectiveAbility == 26) // Levitate
            candidates.RemoveAll(id => id == 191); // Shuca Berry
        else if (groundEff >= 4)
            candidates.Add(541); // Air Balloon

        if (isGen7 && ConsumableAbilityBoostingItems.TryGetValue(effectiveAbility, out int seed))
            candidates.Add(seed);

        if (!opts.ConsumablesOnly)
        {
            if (AbilityBoostingItems.TryGetValue(effectiveAbility, out var abItems))
                candidates.AddRange(abItems);

            if (type1 == 3 || type2 == 3) // Poison
                candidates.Add(281); // Black Sludge

            if (SpeciesBoostingItems.TryGetValue(species, out var spItems))
            {
                for (int k = 0; k < freqBoost; k++)
                    candidates.AddRange(spItems);
            }

            if (evoValidator != null && evoValidator.HasEvolutions(species) && level >= 20)
                candidates.Add(538); // Eviolite
        }

        var filtered = candidates.Where(id => id > 0 && id <= maxItemId).ToList();
        return filtered.Count > 0 ? (ushort)filtered[rng.Next(filtered.Count)] : (ushort)0;
    }

    private static int ResolveAbilityId(PersonalInfo pi, int abilitySlot)
    {
        var abils = pi.Abilities;
        int idx = abilitySlot switch
        {
            1 => 0,
            2 => 1,
            3 => 2,
            _ => 0,
        };
        return idx < abils.Length ? abils[idx] : 0;
    }
}

/// <summary>
/// Selects replacement trainer Pokémon satisfying all configured constraints
/// (Type Theme, Diverse Types, Avoid Duplicates, Elite Four Unique, No Premature Evolutions,
/// No Early Wonder Guard, Force Fully Evolved, and Similar BST) without risking infinite loops.
/// </summary>
public sealed class TrainerSpeciesSelector
{
    private readonly GameConfig config;
    private readonly int[] baseAllowedSpecies;
    private readonly TrainerEvolutionValidator evoValidator;

    public TrainerSpeciesSelector(GameConfig config, int[] allowedSpecies, TrainerEvolutionValidator evoValidator)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        this.evoValidator = evoValidator ?? throw new ArgumentNullException(nameof(evoValidator));
        baseAllowedSpecies = (allowedSpecies != null && allowedSpecies.Length > 0)
            ? allowedSpecies.Where(s => s > 0 && s <= config.MaxSpeciesID).Distinct().ToArray()
            : Enumerable.Range(1, config.MaxSpeciesID).ToArray();
    }

    public int PickSpecies(
        int oldSpecies,
        int level,
        bool useBST,
        int requiredType,
        bool forceFullyEvolved,
        HashSet<int> finalEvolutions,
        bool noPrematureEvos,
        bool blockWonderGuard,
        HashSet<int> bannedSpecies,
        HashSet<int> avoidDuplicatesSet,
        HashSet<int> bannedTypes,
        Random rng)
    {
        rng ??= Util.Rand;

        // Try strict -> progressive relaxation if strict pool is empty.
        List<int> pool = FilterPool(
            level, requiredType, forceFullyEvolved, finalEvolutions, noPrematureEvos, blockWonderGuard, bannedSpecies, avoidDuplicatesSet, bannedTypes);

        if (pool.Count == 0 && bannedTypes is { Count: > 0 })
            pool = FilterPool(level, requiredType, forceFullyEvolved, finalEvolutions, noPrematureEvos, blockWonderGuard, bannedSpecies, avoidDuplicatesSet, null);

        if (pool.Count == 0 && avoidDuplicatesSet is { Count: > 0 })
            pool = FilterPool(level, requiredType, forceFullyEvolved, finalEvolutions, noPrematureEvos, blockWonderGuard, bannedSpecies, null, null);

        if (pool.Count == 0 && noPrematureEvos)
            pool = FilterPool(level, requiredType, forceFullyEvolved, finalEvolutions, false, blockWonderGuard, bannedSpecies, null, null);

        if (pool.Count == 0 && bannedSpecies is { Count: > 0 })
            pool = FilterPool(level, requiredType, forceFullyEvolved, finalEvolutions, false, blockWonderGuard, null, null, null);

        if (pool.Count == 0 && blockWonderGuard)
            pool = FilterPool(level, requiredType, forceFullyEvolved, finalEvolutions, false, false, null, null, null);

        if (pool.Count == 0 && forceFullyEvolved)
            pool = FilterPool(level, requiredType, false, finalEvolutions, false, false, null, null, null);

        if (pool.Count == 0 && requiredType >= 0)
            pool = FilterPool(level, -1, false, finalEvolutions, false, false, null, null, null);

        if (pool.Count == 0)
            pool = [.. baseAllowedSpecies];

        // Prefer replacing with a different species if alternatives exist.
        if (pool.Count > 1 && oldSpecies > 0)
        {
            var nonSame = pool.Where(s => s != oldSpecies).ToList();
            if (nonSame.Count > 0)
                pool = nonSame;
        }

        if (useBST && oldSpecies > 0 && oldSpecies < config.Personal.Table.Length)
        {
            int targetBst = config.Personal[oldSpecies].BST;
            for (int pct = 15; pct <= 60; pct += 15)
            {
                int lo = (targetBst * (100 - pct)) / 100;
                int hi = (targetBst * (100 + pct)) / 100;
                var bstPool = pool.Where(s => config.Personal[s].BST >= lo && config.Personal[s].BST <= hi).ToList();
                if (bstPool.Count > 0)
                    return bstPool[rng.Next(bstPool.Count)];
            }
        }

        return pool[rng.Next(pool.Count)];
    }

    private List<int> FilterPool(
        int level,
        int requiredType,
        bool forceFullyEvolved,
        HashSet<int> finalEvolutions,
        bool noPrematureEvos,
        bool blockWonderGuard,
        HashSet<int> bannedSpecies,
        HashSet<int> avoidDuplicatesSet,
        HashSet<int> bannedTypes)
    {
        IEnumerable<int> source = forceFullyEvolved && finalEvolutions is { Count: > 0 }
            ? baseAllowedSpecies.Where(finalEvolutions.Contains)
            : baseAllowedSpecies;

        var result = new List<int>(baseAllowedSpecies.Length);
        foreach (int s in source)
        {
            if (s <= 0 || s >= config.Personal.Table.Length)
                continue;

            var pi = config.Personal[s];
            int t0 = pi.Types[0];
            int t1 = pi.Types[1];

            if (requiredType >= 0 && t0 != requiredType && t1 != requiredType)
                continue;

            if (bannedTypes is { Count: > 0 } && (bannedTypes.Contains(t0) || bannedTypes.Contains(t1)))
                continue;

            if (noPrematureEvos && evoValidator.IsPrematureEvolution(s, level))
                continue;

            if (blockWonderGuard && TrainerEvolutionValidator.HasWonderGuard(config, s))
                continue;

            if (bannedSpecies is { Count: > 0 } && bannedSpecies.Contains(s))
                continue;

            if (avoidDuplicatesSet is { Count: > 0 } && avoidDuplicatesSet.Contains(s))
                continue;

            result.Add(s);
        }

        return result;
    }
}

/// <summary>
/// Persists per-game protected trainer IDs and detects edited trainers by comparing against a clean base ROM.
/// </summary>
public static class TrainerProtectionStore
{
    public static string GetDefaultPath(string directory, GameConfig config) =>
        Path.Combine(directory, $"last_protected_{TrainerTierClassifier.GetGameKey(config)}.txt");

    public static HashSet<int> ReadProtectedFile(string path, int maxTrainerId)
    {
        var result = new HashSet<int>();
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return result;

        foreach (string rawLine in File.ReadAllLines(path))
        {
            string line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#') || line.StartsWith("//", StringComparison.Ordinal))
                continue;

            int commentIdx = line.IndexOf("//", StringComparison.Ordinal);
            if (commentIdx >= 0)
                line = line[..commentIdx].Trim();
            int hashIdx = line.IndexOf('#');
            if (hashIdx >= 0)
                line = line[..hashIdx].Trim();

            if (int.TryParse(line, out int id) && id > 0 && id <= maxTrainerId)
                result.Add(id);
        }
        return result;
    }

    public static void WriteProtectedFile(string path, IEnumerable<int> protectedIds, IReadOnlyList<string> labels = null)
    {
        if (string.IsNullOrEmpty(path))
            return;

        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var lines = protectedIds
            .Where(id => id > 0)
            .Distinct()
            .OrderBy(id => id)
            .Select(id =>
            {
                string label = labels != null && id < labels.Count && !string.IsNullOrWhiteSpace(labels[id])
                    ? labels[id]
                    : $"Trainer #{id:D3}";
                return $"{id} // {label}";
            });

        File.WriteAllLines(path, lines);
    }

    public static HashSet<int> DetectModifiedTrainersFromBaseRom(
        GameConfig currentConfig,
        byte[][] currentTrData,
        byte[][] currentTrPoke,
        string baseFolder)
    {
        ArgumentNullException.ThrowIfNull(currentConfig);
        ArgumentNullException.ThrowIfNull(currentTrData);
        ArgumentNullException.ThrowIfNull(currentTrPoke);
        if (string.IsNullOrWhiteSpace(baseFolder))
            throw new ArgumentException("Base ROM folder cannot be empty.", nameof(baseFolder));

        string trDataRel = currentConfig.GetGARCFileName("trdata");
        string trPokeRel = currentConfig.GetGARCFileName("trpoke");

        string romFsRoot = ResolveRomFsRoot(baseFolder, trDataRel);
        if (romFsRoot == null)
            throw new DirectoryNotFoundException("Could not find trdata/trpoke GARC files in the selected base ROM folder.");

        string baseTrDataPath = Path.Combine(romFsRoot, trDataRel);
        string baseTrPokePath = Path.Combine(romFsRoot, trPokeRel);

        byte[][] baseTrData = new GARC.MemGARC(File.ReadAllBytes(baseTrDataPath)).Files;
        byte[][] baseTrPoke = new GARC.MemGARC(File.ReadAllBytes(baseTrPokePath)).Files;

        var modified = new HashSet<int>();
        int count = Math.Min(Math.Min(currentTrData.Length, baseTrData.Length), Math.Min(currentTrPoke.Length, baseTrPoke.Length));

        if (currentConfig.Generation == 6)
        {
            bool oras = currentConfig.ORAS;
            for (int i = 1; i < count; i++)
            {
                var cur = new TrainerData6(currentTrData[i], currentTrPoke[i], oras);
                var orig = new TrainerData6(baseTrData[i], baseTrPoke[i], oras);
                if (!BytesEqual(cur.Write(), orig.Write()) || !BytesEqual(cur.WriteTeam(), orig.WriteTeam()))
                    modified.Add(i);
            }
        }
        else
        {
            for (int i = 1; i < count; i++)
            {
                var cur = new TrainerData7(currentTrData[i], currentTrPoke[i]);
                var orig = new TrainerData7(baseTrData[i], baseTrPoke[i]);
                cur.Write(out byte[] curD, out byte[] curP);
                orig.Write(out byte[] origD, out byte[] origP);
                if (!BytesEqual(curD, origD) || !BytesEqual(curP, origP))
                    modified.Add(i);
            }
        }

        return modified;
    }

    private static string ResolveRomFsRoot(string folder, string relPath)
    {
        if (File.Exists(Path.Combine(folder, relPath)))
            return folder;

        string extracted = Path.Combine(folder, "ExtractedRomFS");
        if (File.Exists(Path.Combine(extracted, relPath)))
            return extracted;

        string romfs = Path.Combine(folder, "romfs");
        if (File.Exists(Path.Combine(romfs, relPath)))
            return romfs;

        return null;
    }

    private static bool BytesEqual(byte[] a, byte[] b)
    {
        if (ReferenceEquals(a, b))
            return true;
        if (a == null || b == null || a.Length != b.Length)
            return false;
        return a.AsSpan().SequenceEqual(b.AsSpan());
    }
}
