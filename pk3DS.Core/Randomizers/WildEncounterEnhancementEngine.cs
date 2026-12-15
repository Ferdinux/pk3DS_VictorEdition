using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using pk3DS.Core.CTR;
using pk3DS.Core.Structures;
using pk3DS.Core.Structures.PersonalInfo;

namespace pk3DS.Core.Randomizers;

public enum WildReplacementMode
{
    Random = 0,
    AreaOneToOne = 1,
    RouteOneToOne = 2,
    GlobalOneToOne = 3,
    CatchEmAll = 4,
    TypeThemedArea = 5,
}

public enum WildStageFilter
{
    Any = 0,
    MatchOriginalStage = 1,
    BasicOnly = 2,
    FullyEvolvedOnly = 3,
    NoPrematureEvolutions = 4,
}

public sealed class WildRandomizerOptions
{
    public WildReplacementMode Mode { get; set; } = WildReplacementMode.Random;
    public WildStageFilter StageFilter { get; set; } = WildStageFilter.Any;
    public bool MatchBST { get; set; }
    public bool SeparateDayNight { get; set; } = true;
    public bool SyncFirstFixedEncounter { get; set; } = true;
}

/// <summary>
/// Shared wild encounter randomization engine for Gen 6 (XY/ORAS) and Gen 7 (SM/USUM),
/// supporting 1-to-1 mappings, Catch 'Em All rotation, Type-Themed areas, evolution-stage filters,
/// and first fixed encounter synchronization (ORAS Route 101 Wurmple / Gen 7 Route 1 Pikipek).
/// </summary>
public sealed class WildEncounterEnhancementEngine
{
    public const int WurmpleSpeciesId = 265;
    public const int PikipekSpeciesId = 731;
    public const int OrasStaticEntrySize = 0xC;
    public const int OrasFieldStaticOffset = 0xF1B20;
    public const int OrasRoute101WurmpleStaticIndex = 55;
    public const int Gen7Route1PikipekStaticIndex = 0;

    private readonly GameConfig config;
    private readonly int[] allowedSpecies;
    private readonly TrainerEvolutionValidator evoValidator;
    private readonly WildRandomizerOptions options;
    private readonly Random rng;

    private readonly Dictionary<int, int> globalOneToOne = [];
    private readonly Dictionary<(string Route, int Species), int> routeOneToOne = [];
    private readonly Dictionary<(string Area, int Species), int> areaOneToOne = [];
    private readonly Dictionary<string, int> areaThemeTypes = [];
    private readonly Queue<int> catchEmAllBag = new();

    public WildEncounterEnhancementEngine(
        GameConfig config,
        SpeciesRandomizer specRand,
        WildRandomizerOptions options = null,
        Random rng = null)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        ArgumentNullException.ThrowIfNull(specRand);

        this.options = options ?? new WildRandomizerOptions();
        this.rng = rng ?? Util.Rand;

        int maxSpecies = config.Info.MaxSpeciesID;
        var basePool = specRand.GetAllowedSpecies()
            .Where(s => s > 0 && s <= maxSpecies)
            .Distinct()
            .ToArray();
        if (basePool.Length == 0)
            basePool = Enumerable.Range(1, maxSpecies).ToArray();

        allowedSpecies = basePool;
        evoValidator = new TrainerEvolutionValidator(config);
    }

    public static string NormalizeRouteKey(string locationLabel)
    {
        if (string.IsNullOrWhiteSpace(locationLabel))
            return string.Empty;

        string primary = locationLabel.Split('/')[0].Trim();
        int dash = primary.IndexOf(" - ", StringComparison.Ordinal);
        if (dash >= 0 && int.TryParse(primary[..dash].Trim(), out _))
            primary = primary[(dash + 3)..].Trim();
        else if (primary.EndsWith(" -", StringComparison.Ordinal) && int.TryParse(primary[..^2].Trim(), out _))
            primary = string.Empty;

        int paren = primary.LastIndexOf('(');
        if (paren > 0 && primary.EndsWith(')'))
        {
            string inner = primary[(paren + 1)..^1].Trim();
            if (inner.Length <= 3 && int.TryParse(inner, out _))
                primary = primary[..paren].Trim();
        }

        return primary;
    }

    public int PickSpecies(int originalSpecies, int slotLevel, string areaKey, string routeKey)
    {
        areaKey ??= string.Empty;
        string normalizedRoute = NormalizeRouteKey(!string.IsNullOrWhiteSpace(routeKey) ? routeKey : areaKey);

        switch (options.Mode)
        {
            case WildReplacementMode.GlobalOneToOne:
            {
                if (globalOneToOne.TryGetValue(originalSpecies, out int mapped))
                    return mapped;
                int chosen = PickCandidate(originalSpecies, slotLevel, requiredType: -1, avoidSet: null);
                globalOneToOne[originalSpecies] = chosen;
                return chosen;
            }
            case WildReplacementMode.RouteOneToOne:
            {
                var key = (normalizedRoute, originalSpecies);
                if (routeOneToOne.TryGetValue(key, out int mapped))
                    return mapped;
                int chosen = PickCandidate(originalSpecies, slotLevel, requiredType: -1, avoidSet: null);
                routeOneToOne[key] = chosen;
                return chosen;
            }
            case WildReplacementMode.AreaOneToOne:
            {
                var key = (areaKey, originalSpecies);
                if (areaOneToOne.TryGetValue(key, out int mapped))
                    return mapped;
                int chosen = PickCandidate(originalSpecies, slotLevel, requiredType: -1, avoidSet: null);
                areaOneToOne[key] = chosen;
                return chosen;
            }
            case WildReplacementMode.CatchEmAll:
                return PickFromCatchEmAll(originalSpecies, slotLevel);

            case WildReplacementMode.TypeThemedArea:
            {
                int themeType = GetOrAssignAreaTheme(areaKey);
                return PickCandidate(originalSpecies, slotLevel, themeType, avoidSet: null);
            }
            default:
                return PickCandidate(originalSpecies, slotLevel, requiredType: -1, avoidSet: null);
        }
    }

    private int GetOrAssignAreaTheme(string areaKey)
    {
        if (areaThemeTypes.TryGetValue(areaKey, out int existing))
            return existing;

        var candidateTypes = new List<int>(18);
        for (int t = 0; t < 18; t++)
        {
            int count = allowedSpecies.Count(s => HasType(s, t));
            if (count >= 4)
                candidateTypes.Add(t);
        }

        int chosen = candidateTypes.Count > 0 ? candidateTypes[rng.Next(candidateTypes.Count)] : rng.Next(18);
        areaThemeTypes[areaKey] = chosen;
        return chosen;
    }

    private int PickFromCatchEmAll(int originalSpecies, int slotLevel)
    {
        if (catchEmAllBag.Count == 0)
            RefillCatchEmAllBag();

        // Scan once for a species that satisfies current stage/level/BST rules; fallback to next bag item.
        int count = catchEmAllBag.Count;
        var skipped = new List<int>(count);
        int chosen = -1;
        for (int i = 0; i < count; i++)
        {
            int candidate = catchEmAllBag.Dequeue();
            if (chosen < 0 && PassesFilters(candidate, originalSpecies, slotLevel, requiredType: -1, strictBST: options.MatchBST))
            {
                chosen = candidate;
                break;
            }
            skipped.Add(candidate);
        }

        foreach (int s in skipped)
            catchEmAllBag.Enqueue(s);

        if (chosen > 0)
            return chosen;

        // Relax BST first, then pull any bag head if strict stage couldn't match right now.
        if (catchEmAllBag.Count == 0)
            RefillCatchEmAllBag();

        count = catchEmAllBag.Count;
        skipped.Clear();
        for (int i = 0; i < count; i++)
        {
            int candidate = catchEmAllBag.Dequeue();
            if (chosen < 0 && PassesFilters(candidate, originalSpecies, slotLevel, requiredType: -1, strictBST: false))
            {
                chosen = candidate;
                break;
            }
            skipped.Add(candidate);
        }

        foreach (int s in skipped)
            catchEmAllBag.Enqueue(s);

        if (chosen > 0)
            return chosen;

        if (catchEmAllBag.Count == 0)
            RefillCatchEmAllBag();

        return catchEmAllBag.Count > 0
            ? catchEmAllBag.Dequeue()
            : allowedSpecies[rng.Next(allowedSpecies.Length)];
    }

    private void RefillCatchEmAllBag()
    {
        int[] shuffled = (int[])allowedSpecies.Clone();
        rng.Shuffle(shuffled);
        foreach (int s in shuffled)
            catchEmAllBag.Enqueue(s);
    }

    private int PickCandidate(int originalSpecies, int slotLevel, int requiredType, ISet<int> avoidSet)
    {
        List<int> candidates = FilterPool(originalSpecies, slotLevel, requiredType, applyStage: true, avoidSet);
        if (candidates.Count == 0 && requiredType >= 0)
            candidates = FilterPool(originalSpecies, slotLevel, requiredType, applyStage: false, avoidSet);
        if (candidates.Count == 0)
            candidates = FilterPool(originalSpecies, slotLevel, requiredType: -1, applyStage: true, avoidSet);
        if (candidates.Count == 0)
            candidates = FilterPool(originalSpecies, slotLevel, requiredType: -1, applyStage: false, avoidSet: null);
        if (candidates.Count == 0)
            candidates = [.. allowedSpecies];

        if (candidates.Count > 1 && originalSpecies > 0)
        {
            var nonSame = candidates.Where(s => s != originalSpecies).ToList();
            if (nonSame.Count > 0)
                candidates = nonSame;
        }

        if (options.MatchBST && originalSpecies > 0 && originalSpecies < config.Personal.Table.Length)
        {
            int targetBst = config.Personal[originalSpecies].BST;
            for (int pct = 15; pct <= 65; pct += 15)
            {
                int lo = (targetBst * (100 - pct)) / 100;
                int hi = (targetBst * (100 + pct)) / 100;
                var bstPool = candidates.Where(s => config.Personal[s].BST >= lo && config.Personal[s].BST <= hi).ToList();
                if (bstPool.Count > 0)
                    return bstPool[rng.Next(bstPool.Count)];
            }
        }

        return candidates[rng.Next(candidates.Count)];
    }

    private List<int> FilterPool(int originalSpecies, int slotLevel, int requiredType, bool applyStage, ISet<int> avoidSet)
    {
        var result = new List<int>(allowedSpecies.Length);
        foreach (int s in allowedSpecies)
        {
            if (avoidSet != null && avoidSet.Contains(s))
                continue;
            if (requiredType >= 0 && !HasType(s, requiredType))
                continue;
            if (applyStage && !MatchesStageFilter(s, originalSpecies, slotLevel))
                continue;
            result.Add(s);
        }
        return result;
    }

    private bool PassesFilters(int candidate, int originalSpecies, int slotLevel, int requiredType, bool strictBST)
    {
        if (requiredType >= 0 && !HasType(candidate, requiredType))
            return false;
        if (!MatchesStageFilter(candidate, originalSpecies, slotLevel))
            return false;
        if (strictBST && originalSpecies > 0 && originalSpecies < config.Personal.Table.Length)
        {
            int targetBst = config.Personal[originalSpecies].BST;
            int candBst = config.Personal[candidate].BST;
            if (candBst < (targetBst * 75) / 100 || candBst > (targetBst * 125) / 100)
                return false;
        }
        return true;
    }

    private bool MatchesStageFilter(int candidate, int originalSpecies, int slotLevel)
    {
        switch (options.StageFilter)
        {
            case WildStageFilter.MatchOriginalStage:
            {
                if (originalSpecies <= 0 || originalSpecies >= config.Personal.Table.Length)
                    return true;
                int origStage = evoValidator.GetEvolutionStage(originalSpecies);
                int candStage = evoValidator.GetEvolutionStage(candidate);
                return origStage == candStage;
            }
            case WildStageFilter.BasicOnly:
                return !evoValidator.HasIncomingEvolution(candidate);
            case WildStageFilter.FullyEvolvedOnly:
                return !evoValidator.HasEvolutions(candidate);
            case WildStageFilter.NoPrematureEvolutions:
                return slotLevel <= 0 || !evoValidator.IsPrematureEvolution(candidate, slotLevel);
            default:
                return true;
        }
    }

    private bool HasType(int species, int typeId)
    {
        if (species <= 0 || species >= config.Personal.Table.Length)
            return false;
        PersonalInfo pi = config.Personal[species];
        return pi.Types[0] == typeId || pi.Types[1] == typeId;
    }

    public static bool SyncORASRoute101Wurmple(string romFSPath, int replacementSpecies, int replacementForm)
    {
        if (string.IsNullOrWhiteSpace(romFSPath) || replacementSpecies <= 0)
            return false;

        string fieldPath = Path.Combine(romFSPath, "DllField.cro");
        if (!File.Exists(fieldPath))
            return false;

        byte[] data = File.ReadAllBytes(fieldPath);
        int entryOffset = OrasFieldStaticOffset + (OrasRoute101WurmpleStaticIndex * OrasStaticEntrySize);
        if (entryOffset + OrasStaticEntrySize > data.Length)
            return false;

        byte[] slice = new byte[OrasStaticEntrySize];
        Array.Copy(data, entryOffset, slice, 0, slice.Length);
        var enc = new EncounterStatic6(slice)
        {
            Species = (ushort)replacementSpecies,
            Form = (byte)Math.Clamp(replacementForm, 0, byte.MaxValue),
        };
        Array.Copy(enc.Write(), 0, data, entryOffset, OrasStaticEntrySize);
        File.WriteAllBytes(fieldPath, data);
        return true;
    }

    public static bool SyncGen7Route1Pikipek(GameConfig config, int replacementSpecies, int replacementForm)
    {
        if (config == null || replacementSpecies <= 0 || string.IsNullOrWhiteSpace(config.RomFS))
            return false;

        string relPath = config.GetGARCFileName("encounterstatic");
        string garcPath = Path.Combine(config.RomFS, relPath);
        if (!File.Exists(garcPath))
            return false;

        var g = config.GetGARCData("encounterstatic");
        byte[][] files = g.Files;
        if (files.Length <= 1 || files[1].Length < EncounterStatic7.SIZE)
            return false;

        byte[] slice = new byte[EncounterStatic7.SIZE];
        Array.Copy(files[1], Gen7Route1PikipekStaticIndex * EncounterStatic7.SIZE, slice, 0, EncounterStatic7.SIZE);
        var enc = new EncounterStatic7(slice)
        {
            Species = replacementSpecies,
            Form = Math.Max(0, replacementForm),
        };

        var learn = new LearnsetRandomizer(config, config.Learnsets);
        enc.RelearnMoves = learn.GetCurrentMoves(enc.Species, enc.Form, enc.Level, 4);
        Array.Copy(enc.Data, 0, files[1], Gen7Route1PikipekStaticIndex * EncounterStatic7.SIZE, EncounterStatic7.SIZE);

        g.Files = files;
        g.Save();
        return true;
    }
}
