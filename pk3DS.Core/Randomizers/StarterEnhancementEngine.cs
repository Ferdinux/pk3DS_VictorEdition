using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using pk3DS.Core.Structures;

namespace pk3DS.Core.Randomizers;

public enum StarterTypeMode
{
    Any = 0,
    FireWaterGrass = 1,
    AnyTypeTriangle = 2,
    UniqueTypes = 3,
}

public enum StarterHeldItemMode
{
    Unchanged = 0,
    RandomItem = 1,
    SensibleItem = 2,
}

public sealed class StarterRandomizerOptions
{
    public StarterTypeMode TypeMode { get; set; } = StarterTypeMode.Any;
    public bool GuaranteeTwoEvolutions { get; set; } = true;
    public bool UseBSTRange { get; set; }
    public int MinBST { get; set; } = 250;
    public int MaxBST { get; set; } = 400;
    public StarterHeldItemMode HeldItemMode { get; set; } = StarterHeldItemMode.Unchanged;
}

/// <summary>
/// Shared starter randomization engine for Gen 6 (StarterEditor6 / GiftEditor6) and Gen 7 (StaticEncounterEditor7),
/// supporting type triangles, 3-stage line enforcement, BST bounds, starter held items, and XY/ORAS CRO/Gift sync.
/// </summary>
public sealed class StarterEnhancementEngine
{
    private const int TypeFire = 9;
    private const int TypeWater = 10;
    private const int TypeGrass = 11;

    private static readonly int[] OrasStarterGiftIndices = [0, 1, 2, 28, 29, 30, 31, 32, 33, 34, 35, 36];
    private static readonly int[] XyStarterGiftIndices = [0, 1, 2, 3, 4, 5];

    private readonly GameConfig config;
    private readonly TrainerEvolutionValidator evoValidator;
    private readonly FieldItemHandler itemHandler;
    private readonly Random rng;

    public StarterEnhancementEngine(GameConfig config, Random rng = null)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        this.rng = rng ?? Util.Rand;
        evoValidator = new TrainerEvolutionValidator(config);
        itemHandler = new FieldItemHandler(config, exeFSPath: null);
    }

    public static int[] GetGen6StarterGiftIndices(bool isORAS) =>
        isORAS ? [.. OrasStarterGiftIndices] : [.. XyStarterGiftIndices];

    public static List<(int Type0, int Type1, int Type2)> FindTypeTriangles()
    {
        var chart = SensibleHeldItemPicker.TypeEffectiveness;
        var triangles = new List<(int, int, int)>();
        for (int t0 = 0; t0 < 18; t0++)
        {
            for (int t1 = 0; t1 < 18; t1++)
            {
                if (t1 == t0 || chart[t1, t0] != 4 || chart[t0, t1] == 0)
                    continue;
                for (int t2 = 0; t2 < 18; t2++)
                {
                    if (t2 == t0 || t2 == t1)
                        continue;
                    if (chart[t2, t1] == 4 && chart[t0, t2] == 4 && chart[t1, t2] != 0 && chart[t2, t0] != 0)
                        triangles.Add((t0, t1, t2));
                }
            }
        }
        return triangles;
    }

    public int[] GenerateStarterTrio(
        SpeciesRandomizer specRand,
        StarterRandomizerOptions options,
        ISet<int> alreadyPickedAcrossSets = null)
    {
        ArgumentNullException.ThrowIfNull(specRand);
        options ??= new StarterRandomizerOptions();

        List<int> pool = BuildEligiblePool(specRand, options, alreadyPickedAcrossSets);
        if (pool.Count < 3 && alreadyPickedAcrossSets is { Count: > 0 })
            pool = BuildEligiblePool(specRand, options, alreadyPickedAcrossSets: null);

        if (options.TypeMode == StarterTypeMode.FireWaterGrass)
        {
            if (TryPickTypedTrio(pool, [TypeGrass, TypeFire, TypeWater], out int[] fwg))
                return fwg;
        }
        else if (options.TypeMode == StarterTypeMode.AnyTypeTriangle)
        {
            var triangles = FindTypeTriangles().ToArray();
            Util.Shuffle(triangles);
            foreach (var (t0, t1, t2) in triangles)
            {
                if (TryPickTypedTrio(pool, [t0, t1, t2], out int[] tri))
                    return tri;
            }
        }
        else if (options.TypeMode == StarterTypeMode.UniqueTypes)
        {
            if (TryPickUniqueTypesTrio(pool, out int[] unique))
                return unique;
        }

        // General / fallback trio selection without duplicate species in the trio.
        int[] shuffled = [.. pool];
        Util.Shuffle(shuffled);
        if (shuffled.Length >= 3)
            return [shuffled[0], shuffled[1], shuffled[2]];

        int max = config.Info.MaxSpeciesID;
        var result = new int[3];
        for (int i = 0; i < 3; i++)
            result[i] = i < shuffled.Length ? shuffled[i] : rng.Next(1, max + 1);
        return result;
    }

    public int PickStarterHeldItem(int species, int form, StarterHeldItemMode mode)
    {
        if (mode == StarterHeldItemMode.Unchanged || species <= 0)
            return -1;

        if (mode == StarterHeldItemMode.SensibleItem)
        {
            var itemOpts = new TrainerHeldItemOptions { Mode = TrainerHeldItemMode.Sensible };
            return SensibleHeldItemPicker.PickHeldItem(config, evoValidator, species, form, level: 15, abilitySlot: 1, moves: null, itemOpts, rng);
        }

        var defaultBad = itemHandler.GetDefaultBadItems();
        var valid = itemHandler.GetValidNonTMItems()
            .Where(x => !defaultBad.Contains(x.Id))
            .Select(x => (int)x.Id)
            .ToList();
        return valid.Count > 0 ? valid[rng.Next(valid.Count)] : 0;
    }

    public static int SyncGen6GiftEntriesToStarterCro(string romFSPath, bool isORAS, EncounterGift6[] gifts)
    {
        if (string.IsNullOrWhiteSpace(romFSPath) || gifts == null)
            return 0;

        string croPath = Path.Combine(romFSPath, "DllPoke3Select.cro");
        if (!File.Exists(croPath))
            return 0;

        byte[] data = File.ReadAllBytes(croPath);
        if (data.Length < 0xBC)
            return 0;

        int offset = BitConverter.ToInt32(data, 0xB8);
        if (!isORAS)
            offset += 0x10;

        int[] indices = GetGen6StarterGiftIndices(isORAS);
        int updated = 0;
        for (int s = 0; s < indices.Length; s++)
        {
            int giftIdx = indices[s];
            int croOfs = offset + (s * 0x54);
            if (giftIdx >= gifts.Length || croOfs + 2 > data.Length)
                continue;

            ushort desired = gifts[giftIdx].Species;
            ushort current = BitConverter.ToUInt16(data, croOfs);
            if (desired > 0 && desired != current)
            {
                Array.Copy(BitConverter.GetBytes(desired), 0, data, croOfs, 2);
                updated++;
            }
        }

        if (updated > 0)
            File.WriteAllBytes(croPath, data);
        return updated;
    }

    public static void SyncGen6StartersToFieldCro(
        byte[] fieldData,
        bool isORAS,
        IReadOnlyList<int> starterSpecies,
        IReadOnlyList<int> starterHeldItems = null)
    {
        if (fieldData == null || starterSpecies == null)
            return;

        int fieldOffset = isORAS ? 0xF906C : 0xF805C;
        int fieldSize = isORAS ? 0x24 : 0x18;
        int[] indices = GetGen6StarterGiftIndices(isORAS);
        int count = Math.Min(indices.Length, starterSpecies.Count);

        for (int s = 0; s < count; s++)
        {
            int entryOfs = fieldOffset + (indices[s] * fieldSize);
            if (entryOfs + fieldSize > fieldData.Length)
                break;

            ushort species = (ushort)starterSpecies[s];
            if (species == 0)
                continue;

            byte[] entryBytes = new byte[fieldSize];
            Array.Copy(fieldData, entryOfs, entryBytes, 0, fieldSize);
            var gift = new EncounterGift6(entryBytes, isORAS)
            {
                Species = species,
                Form = 0,
            };

            if (starterHeldItems != null && s < starterHeldItems.Count && starterHeldItems[s] >= 0)
                gift.HeldItem = starterHeldItems[s];

            Array.Copy(gift.Write(), 0, fieldData, entryOfs, fieldSize);
        }
    }

    private List<int> BuildEligiblePool(
        SpeciesRandomizer specRand,
        StarterRandomizerOptions options,
        ISet<int> alreadyPickedAcrossSets)
    {
        int max = config.Info.MaxSpeciesID;
        int lo = Math.Min(options.MinBST, options.MaxBST);
        int hi = Math.Max(options.MinBST, options.MaxBST);

        int[] allowed = specRand.GetAllowedSpecies()
            .Where(s => s > 0 && s <= max)
            .Distinct()
            .ToArray();

        bool Filter(int s, bool checkEvo, bool checkBst, bool checkUnused)
        {
            if (checkUnused && alreadyPickedAcrossSets != null && alreadyPickedAcrossSets.Contains(s))
                return false;
            if (checkEvo && (!evoValidator.HasTwoFutureEvolutions(s) || evoValidator.HasIncomingEvolution(s)))
                return false;
            if (checkBst && options.UseBSTRange)
            {
                int bst = config.Personal[s].BST;
                if (bst < lo || bst > hi)
                    return false;
            }
            return true;
        }

        // Strict pass first, then relax unused/BST/2-evo gracefully only if pool is too small.
        var list = allowed.Where(s => Filter(s, options.GuaranteeTwoEvolutions, true, true)).ToList();
        if (list.Count < 3 && alreadyPickedAcrossSets != null)
            list = allowed.Where(s => Filter(s, options.GuaranteeTwoEvolutions, true, false)).ToList();
        if (list.Count < 3 && options.UseBSTRange)
            list = allowed.Where(s => Filter(s, options.GuaranteeTwoEvolutions, false, false)).ToList();
        if (list.Count < 3 && options.GuaranteeTwoEvolutions)
            list = allowed.Where(s => Filter(s, false, options.UseBSTRange, false)).ToList();
        if (list.Count < 3)
            list = allowed.ToList();

        return list;
    }

    private bool TryPickTypedTrio(List<int> pool, int[] targetTypes, out int[] picks)
    {
        picks = new int[3];
        var chosen = new HashSet<int>();
        var forbiddenTypes = new HashSet<int>(targetTypes);

        for (int i = 0; i < 3; i++)
        {
            int reqType = targetTypes[i];
            var strict = pool.Where(s => !chosen.Contains(s) && HasExclusiveTriangleType(s, reqType, forbiddenTypes)).ToList();
            var fallback = strict.Count > 0
                ? strict
                : pool.Where(s => !chosen.Contains(s) && HasType(s, reqType)).ToList();

            if (fallback.Count == 0)
                return false;

            int sp = fallback[rng.Next(fallback.Count)];
            picks[i] = sp;
            chosen.Add(sp);
        }

        return true;
    }

    private bool TryPickUniqueTypesTrio(List<int> pool, out int[] picks)
    {
        picks = new int[3];
        int[] order = [.. pool];
        Util.Shuffle(order);

        for (int attempt = 0; attempt < 25; attempt++)
        {
            var usedTypes = new HashSet<int>();
            var chosen = new HashSet<int>();
            bool ok = true;

            for (int slot = 0; slot < 3; slot++)
            {
                var candidates = order.Where(s =>
                {
                    if (chosen.Contains(s))
                        return false;
                    var pi = config.Personal[s];
                    return !usedTypes.Contains(pi.Types[0]) && !usedTypes.Contains(pi.Types[1]);
                }).ToList();

                if (candidates.Count == 0)
                {
                    ok = false;
                    break;
                }

                int sp = candidates[rng.Next(candidates.Count)];
                picks[slot] = sp;
                chosen.Add(sp);
                var chosenPi = config.Personal[sp];
                usedTypes.Add(chosenPi.Types[0]);
                usedTypes.Add(chosenPi.Types[1]);
            }

            if (ok)
                return true;
        }

        return false;
    }

    private bool HasExclusiveTriangleType(int species, int requiredType, HashSet<int> triangleTypes)
    {
        var pi = config.Personal[species];
        int t0 = pi.Types[0];
        int t1 = pi.Types[1];
        if (t0 != requiredType && t1 != requiredType)
            return false;

        int other = t0 == requiredType ? t1 : t0;
        return other == requiredType || !triangleTypes.Contains(other);
    }

    private bool HasType(int species, int typeId)
    {
        var pi = config.Personal[species];
        return pi.Types[0] == typeId || pi.Types[1] == typeId;
    }
}
