using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using pk3DS.Core.CTR;
using pk3DS.Core.Structures;
using pk3DS.Core.Structures.PersonalInfo;

namespace pk3DS.Core.Randomizers;

public enum TradeRandomizeMode
{
    GivenOnly,
    GivenAndRequested,
}

public enum TradeIVMode
{
    Unchanged,
    Random0To31,
    CompetitiveHigh,
}

public sealed class InGameTradeEntry
{
    public int Index { get; }
    public string LocationHint { get; }
    public int RecordOffset { get; }
    public bool SupportsForm { get; }

    public ushort OriginalGivenSpecies { get; internal set; }
    public ushort CurrentGivenSpecies { get; set; }

    public byte OriginalForm { get; internal set; }
    public byte CurrentForm { get; set; }

    public ushort OriginalRequestedSpecies { get; internal set; }
    public ushort CurrentRequestedSpecies { get; set; }

    public byte OriginalLevel { get; internal set; }
    public byte CurrentLevel { get; set; }

    public int[] OriginalIVs { get; internal set; }
    public int[] CurrentIVs { get; set; }

    public byte OriginalAbility { get; internal set; }
    public byte CurrentAbility { get; set; }

    public byte OriginalNature { get; internal set; }
    public byte CurrentNature { get; set; }

    public byte OriginalGender { get; internal set; }
    public byte CurrentGender { get; set; }

    public ushort OriginalOTID { get; internal set; }
    public ushort CurrentOTID { get; set; }

    public ushort OriginalHeldItem { get; internal set; }
    public ushort CurrentHeldItem { get; set; }

    public ushort NicknameStringIndex { get; internal set; }
    public ushort OTStringIndex { get; internal set; }

    public string OriginalNickname { get; internal set; }
    public string CurrentNickname { get; set; }

    public string OriginalOTName { get; internal set; }
    public string CurrentOTName { get; set; }

    public bool IsLocked { get; set; }
    public bool NicknameWasRandomizedOrEdited { get; set; }
    public bool OTWasRandomizedOrEdited { get; set; }

    public InGameTradeEntry(int index, string locationHint, int recordOffset, bool supportsForm)
    {
        Index = index;
        LocationHint = locationHint;
        RecordOffset = recordOffset;
        SupportsForm = supportsForm;
        OriginalIVs = new int[6];
        CurrentIVs = new int[6];
    }

    public bool IsModified
    {
        get
        {
            if (CurrentGivenSpecies != OriginalGivenSpecies ||
                CurrentForm != OriginalForm ||
                CurrentRequestedSpecies != OriginalRequestedSpecies ||
                CurrentLevel != OriginalLevel ||
                CurrentAbility != OriginalAbility ||
                CurrentNature != OriginalNature ||
                CurrentGender != OriginalGender ||
                CurrentOTID != OriginalOTID ||
                CurrentHeldItem != OriginalHeldItem ||
                !string.Equals(CurrentNickname, OriginalNickname, StringComparison.Ordinal) ||
                !string.Equals(CurrentOTName, OriginalOTName, StringComparison.Ordinal))
            {
                return true;
            }

            for (int i = 0; i < 6; i++)
            {
                if (CurrentIVs[i] != OriginalIVs[i])
                    return true;
            }

            return false;
        }
    }
}

public sealed class InGameTradeRandomizerOptions
{
    public TradeRandomizeMode Mode { get; set; } = TradeRandomizeMode.GivenOnly;
    public bool AllowLegendaries { get; set; }
    public bool SimilarBST { get; set; } = true;
    public bool AllowAltForms { get; set; } = true;
    public bool UpdateDialogues { get; set; } = true;
    public bool RandomizeNicknames { get; set; }
    public bool RandomizeOTNames { get; set; }
    public bool RandomizeHeldItems { get; set; }
    public TradeIVMode IVMode { get; set; } = TradeIVMode.Unchanged;
    public bool RandomizeNature { get; set; }
    public bool RandomizeAbility { get; set; }
    public bool ExcludeSelectedItems { get; set; } = true;
    public HashSet<int> CustomExcludedItems { get; set; }
}

/// <summary>
/// Loads, edits, randomizes, and saves In-Game NPC Trades across XY, ORAS, SM, and USUM,
/// keeping trade binary records and multi-language nicknames/OTs/dialogues synchronized.
/// </summary>
public sealed class InGameTradeHandler
{
    private static readonly byte[] XyTradesPrefix =
    [
        0xBA, 0x0A, 0x02, 0x01, 0x5E, 0x00, 0x01, 0x00,
        0xBC, 0x0A, 0x15, 0x00, 0x69, 0x00, 0x01, 0x00,
    ];

    private static readonly byte[] OrasTradesPrefix =
    [
        0x81, 0x0B, 0x7A, 0x00, 0x97, 0x00, 0x0A, 0x00,
        0x00, 0x00, 0x47, 0x00, 0x6B, 0x00, 0x0A, 0x00,
    ];

    private const int Gen6TradeRecordSize = 0x24;
    private const int XyTradeCount = 9;
    private const int XyGameTextFile = 113;
    private const int XyTextExtraOffset = 0;

    private const int OrasTradeCount = 3;
    private const int OrasGameTextFile = 132;
    private const int OrasTextExtraOffset = 18;

    private static readonly (int TradeIndex, int StoryTextFile)[] XyHardcodedDialogues =
    [
        (1, 129),
        (8, 349),
    ];

    private static readonly Dictionary<int, int[]> Gen7HardcodedDialogueLines = new()
    {
        [0] = [20, 21, 22],       // USUM only (Route 2)
        [1] = [26, 28, 30],       // Route 5
        [2] = [32, 33, 34, 36],   // Konikoni City
        [3] = [38, 39, 40, 42],   // Route 8
        [4] = [44, 45, 46, 48],   // Tapu Village
        [5] = [50, 51, 52, 54],   // Seafolk Village
        [6] = [56, 57, 58, 60],   // Poni Gauntlet
    };

    private static readonly string[] XyLocationHints =
    [
        "Hotel (Magikarp)",
        "Hotel (Eevee)",
        "Santalune City",
        "Cyllage City",
        "Snowbelle City",
        "Vaniville Town (Froakie)",
        "Vaniville Town (Chespin)",
        "Vaniville Town (Fennekin)",
        "Lumiose City (Diantha)",
    ];

    private static readonly string[] OrasLocationHints =
    [
        "Rustboro City",
        "Fortree City",
        "Pacifidlog Town",
    ];

    private static readonly string[] Gen7LocationHints =
    [
        "Route 2",
        "Route 5",
        "Konikoni City",
        "Route 8",
        "Tapu Village",
        "Seafolk Village",
        "Poni Gauntlet",
    ];

    private static readonly string[] BuiltInNicknames =
    [
        "Sparky", "Rocky", "Blaze", "Luna", "Mochi", "Pebble", "Zappy", "Biscuit",
        "Shadow", "Nova", "Pippin", "Koda", "Ziggy", "Nori", "Tofu", "Milo",
        "Echo", "Sunny", "Rocco", "Vivi", "Pixel", "Poko", "Boba", "Chibi",
        "Comet", "Flint", "Juno", "Kiki", "Loki", "Mango", "Neko", "Oreo",
        "Paws", "Quill", "Riku", "Sora", "Tango", "Umi", "Vega", "Waffles",
        "Yuki", "Zelda", "Atlas", "Bolt", "Cinder", "Dash", "Ember", "Frost",
        "Gale", "Halo", "Iris", "Jett", "Kira", "Leo", "Maple", "Nibbles",
        "Onyx", "Pepper", "Quartz", "Ruby", "Sage", "Titan", "Umbra", "Vex",
        "Willow", "Xeno", "Yoshi", "Zephyr", "Bramble", "Clover", "Dune", "Fizz",
    ];

    private static readonly string[] BuiltInOTNames =
    [
        "Alex", "Maya", "Lucas", "Elena", "Marco", "Sofia", "Leo", "Nadia",
        "Victor", "Clara", "Hugo", "Ines", "Mateo", "Lara", "Bruno", "Chloe",
        "Diego", "Eva", "Felix", "Gala", "Ivan", "Jade", "Kai", "Lina",
        "Max", "Nora", "Oscar", "Paula", "Quinn", "Rafa", "Sara", "Theo",
        "Uma", "Vera", "Wren", "Zoe", "Adrian", "Bianca", "Cesar", "Diana",
    ];

    private readonly GameConfig config;
    private readonly string exeFSPath;
    private readonly string[] speciesNames;

    private string codeBinPath;
    private byte[] codeData;

    private GARCFile gen7StaticGarc;
    private byte[][] gen7StaticFiles;
    private EncounterTrade7[] gen7Trades;

    public string GameKey => config.XY ? "XY" : config.ORAS ? "ORAS" : config.USUM ? "USUM" : "SM";
    public bool SupportsAltForms => config.Generation == 7;
    public int Gen7StoryTextFile => config.USUM ? 14 : 12;

    public InGameTradeHandler(GameConfig config, string exeFSPath)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        this.exeFSPath = exeFSPath;
        speciesNames = config.GetText(TextName.SpeciesNames);
    }

    public List<InGameTradeEntry> Load()
    {
        if (config.Version is GameVersion.ORASDEMO or GameVersion.SMDEMO ||
            config.Generation is not (6 or 7))
        {
            throw new NotSupportedException("In-Game Trades editing is only supported for full XY, ORAS, SM, and USUM games.");
        }

        return config.Generation == 6 ? LoadGen6() : LoadGen7();
    }

    private List<InGameTradeEntry> LoadGen6()
    {
        if (string.IsNullOrEmpty(exeFSPath))
            throw new InvalidOperationException("No ExeFS path loaded.");

        codeBinPath = ExeFS.FindCodeBin(exeFSPath)
            ?? throw new FileNotFoundException("No code.bin / .code.bin found in ExeFS.");
        codeData = File.ReadAllBytes(codeBinPath);
        if (codeData.Length % 0x200 != 0)
            throw new InvalidDataException("code.bin is compressed and cannot be edited. Decompress ExeFS code.bin first.");

        bool isXY = config.XY;
        byte[] prefix = isXY ? XyTradesPrefix : OrasTradesPrefix;
        int count = isXY ? XyTradeCount : OrasTradeCount;
        int gtFile = isXY ? XyGameTextFile : OrasGameTextFile;
        int textOffset = isXY ? XyTextExtraOffset : OrasTextExtraOffset;
        string[] hints = isXY ? XyLocationHints : OrasLocationHints;

        int pos = Util.IndexOfBytes(codeData, prefix, 0x400000, 0);
        if (pos < 0)
            pos = Util.IndexOfBytes(codeData, prefix, 0, 0);
        if (pos < 0)
            throw new InvalidDataException($"Could not locate {GameKey} In-Game Trades table in code.bin.");

        int start = pos + prefix.Length;
        string[] tradeStrings = TextFile.GetStrings(config, config.GARCGameText.GetFile(gtFile), config.RemapCharacters);

        var entries = new List<InGameTradeEntry>(count);
        for (int i = 0; i < count; i++)
        {
            int o = start + (i * Gen6TradeRecordSize);
            ushort nickIdx = BitConverter.ToUInt16(codeData, o + 0x02);
            if (nickIdx >= tradeStrings.Length)
                nickIdx = (ushort)(textOffset + i);

            ushort otIdx = codeData[o + 0x12];
            if (otIdx >= tradeStrings.Length)
                otIdx = (ushort)(textOffset + count + i);

            var entry = new InGameTradeEntry(i, hints[i], o, supportsForm: false)
            {
                OriginalGivenSpecies = BitConverter.ToUInt16(codeData, o + 0x00),
                OriginalLevel = codeData[o + 0x04],
                OriginalAbility = codeData[o + 0x0B],
                OriginalNature = codeData[o + 0x0C],
                OriginalGender = codeData[o + 0x0D],
                OriginalOTID = BitConverter.ToUInt16(codeData, o + 0x0E),
                OriginalHeldItem = BitConverter.ToUInt16(codeData, o + 0x10),
                OriginalRequestedSpecies = BitConverter.ToUInt16(codeData, o + 0x20),
                NicknameStringIndex = nickIdx,
                OTStringIndex = otIdx,
                OriginalNickname = nickIdx < tradeStrings.Length ? tradeStrings[nickIdx] : string.Empty,
                OriginalOTName = otIdx < tradeStrings.Length ? tradeStrings[otIdx] : string.Empty,
            };

            for (int iv = 0; iv < 6; iv++)
            {
                byte raw = codeData[o + 0x05 + iv];
                int val = raw >= 32 ? -1 : raw;
                entry.OriginalIVs[iv] = val;
                entry.CurrentIVs[iv] = val;
            }

            SyncCurrentFromOriginal(entry);
            entries.Add(entry);
        }

        return entries;
    }

    private List<InGameTradeEntry> LoadGen7()
    {
        gen7StaticGarc = config.GetGARCData("encounterstatic");
        gen7StaticFiles = gen7StaticGarc.Files;
        byte[] tradesData = gen7StaticFiles[4];
        int count = tradesData.Length / EncounterTrade7.SIZE;
        gen7Trades = new EncounterTrade7[count];

        var storyGarc = config.GetGARCData("storytext");
        string[] tradeStrings = TextFile.GetStrings(config, storyGarc.GetFile(Gen7StoryTextFile), config.RemapCharacters);

        var entries = new List<InGameTradeEntry>(count);
        for (int i = 0; i < count; i++)
        {
            byte[] slice = new byte[EncounterTrade7.SIZE];
            Array.Copy(tradesData, i * EncounterTrade7.SIZE, slice, 0, EncounterTrade7.SIZE);
            var tr = new EncounterTrade7(slice);
            gen7Trades[i] = tr;

            string hint = i < Gen7LocationHints.Length ? Gen7LocationHints[i] : $"Trade #{i + 1}";
            ushort nickIdx = (ushort)tr.String1;
            ushort otIdx = (ushort)tr.String2;

            var entry = new InGameTradeEntry(i, hint, i * EncounterTrade7.SIZE, supportsForm: true)
            {
                OriginalGivenSpecies = (ushort)tr.Species,
                OriginalForm = (byte)tr.Form,
                OriginalLevel = (byte)tr.Level,
                OriginalAbility = (byte)Math.Max(0, tr.Ability),
                OriginalNature = (byte)Math.Clamp(tr.Nature, 0, 24),
                OriginalGender = (byte)(tr.Gender < 0 ? 0 : tr.Gender),
                OriginalOTID = (ushort)tr.TID,
                OriginalHeldItem = (ushort)Math.Max(0, tr.HeldItem),
                OriginalRequestedSpecies = (ushort)tr.TradeRequestSpecies,
                NicknameStringIndex = nickIdx,
                OTStringIndex = otIdx,
                OriginalNickname = nickIdx < tradeStrings.Length ? tradeStrings[nickIdx] : string.Empty,
                OriginalOTName = otIdx < tradeStrings.Length ? tradeStrings[otIdx] : string.Empty,
            };

            int[] ivs = tr.IVs;
            for (int iv = 0; iv < 6; iv++)
            {
                int val = ivs[iv] < 0 ? -1 : Math.Clamp(ivs[iv], 0, 31);
                entry.OriginalIVs[iv] = val;
                entry.CurrentIVs[iv] = val;
            }

            SyncCurrentFromOriginal(entry);
            entries.Add(entry);
        }

        return entries;
    }

    private static void SyncCurrentFromOriginal(InGameTradeEntry entry)
    {
        entry.CurrentGivenSpecies = entry.OriginalGivenSpecies;
        entry.CurrentForm = entry.OriginalForm;
        entry.CurrentRequestedSpecies = entry.OriginalRequestedSpecies;
        entry.CurrentLevel = entry.OriginalLevel;
        entry.CurrentAbility = entry.OriginalAbility;
        entry.CurrentNature = entry.OriginalNature;
        entry.CurrentGender = entry.OriginalGender;
        entry.CurrentOTID = entry.OriginalOTID;
        entry.CurrentHeldItem = entry.OriginalHeldItem;
        entry.CurrentNickname = entry.OriginalNickname;
        entry.CurrentOTName = entry.OriginalOTName;
        Array.Copy(entry.OriginalIVs, entry.CurrentIVs, 6);
        entry.NicknameWasRandomizedOrEdited = false;
        entry.OTWasRandomizedOrEdited = false;
    }

    public static void ResetEntries(IEnumerable<InGameTradeEntry> entries)
    {
        foreach (var entry in entries)
            SyncCurrentFromOriginal(entry);
    }

    public List<ushort> GetAllowedHeldItemPool(bool excludeSelectedItems = true, ISet<int> customExcludedItems = null)
    {
        if (config.Generation is 6 or 7)
        {
            var itemHandler = new FieldItemHandler(config, exeFSPath);
            if (itemHandler.IsSupported)
            {
                ISet<int> excluded = excludeSelectedItems
                    ? (customExcludedItems ?? itemHandler.GetDefaultBadItems())
                    : null;
                var pool = itemHandler.GetValidNonTMItems()
                    .Where(x => x.Id > 0 && (excluded == null || !excluded.Contains(x.Id)))
                    .Select(x => x.Id)
                    .ToList();
                if (pool.Count > 0)
                    return pool;
            }
        }

        var fallback = config.Info.HeldItems.Where(id => id > 0).Distinct().ToList();
        if (excludeSelectedItems && customExcludedItems != null)
        {
            var filtered = fallback.Where(id => !customExcludedItems.Contains(id)).ToList();
            if (filtered.Count > 0)
                return filtered;
        }
        return fallback;
    }

    public void Randomize(List<InGameTradeEntry> entries, InGameTradeRandomizerOptions opts, Random rng = null)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(opts);
        rng ??= Util.Rand;

        var specRand = new SpeciesRandomizer(config)
        {
            G1 = true,
            G2 = true,
            G3 = true,
            G4 = true,
            G5 = true,
            G6 = true,
            G7 = config.Generation == 7,
            L = opts.AllowLegendaries,
            E = opts.AllowLegendaries,
            Shedinja = false,
            rBST = opts.SimilarBST,
            rEXP = false,
            rType = false,
        };
        specRand.Initialize();

        var formRand = new FormRandomizer(config)
        {
            AllowMega = false,
            AllowAlolanForm = opts.AllowAltForms,
        };

        var usedGivens = new HashSet<ushort>(entries.Where(e => e.IsLocked).Select(e => e.CurrentGivenSpecies));
        var usedRequests = new HashSet<ushort>(entries.Where(e => e.IsLocked && e.CurrentRequestedSpecies > 0).Select(e => e.CurrentRequestedSpecies));
        var usedNicknames = new HashSet<string>(entries.Where(e => e.IsLocked).Select(e => e.CurrentNickname), StringComparer.OrdinalIgnoreCase);
        var usedOTs = new HashSet<string>(entries.Where(e => e.IsLocked).Select(e => e.CurrentOTName), StringComparer.OrdinalIgnoreCase);

        List<ushort> itemPool = opts.RandomizeHeldItems
            ? GetAllowedHeldItemPool(opts.ExcludeSelectedItems, opts.CustomExcludedItems)
            : [];
        var availableNicknames = BuiltInNicknames.Where(n => !usedNicknames.Contains(n)).ToList();
        var availableOTs = BuiltInOTNames.Where(n => !usedOTs.Contains(n)).ToList();
        Shuffle(availableNicknames, rng);
        Shuffle(availableOTs, rng);
        int nickIdx = 0;
        int otIdx = 0;

        foreach (var entry in entries)
        {
            if (entry.IsLocked)
                continue;

            int newGiven = PickUniqueSpecies(specRand, entry.OriginalGivenSpecies, usedGivens, excludedSpecies: 0);
            usedGivens.Add((ushort)newGiven);
            entry.CurrentGivenSpecies = (ushort)newGiven;

            if (entry.SupportsForm)
            {
                if (opts.AllowAltForms)
                {
                    int f = formRand.GetRandomForme(newGiven);
                    if (newGiven is 664 or 665 or 666)
                        f = rng.Next(0, 18);
                    int maxForm = Math.Max(0, config.Personal.Table[newGiven].FormeCount - 1);
                    entry.CurrentForm = (byte)Math.Clamp(f, 0, maxForm);
                }
                else
                {
                    entry.CurrentForm = 0;
                }
            }

            if (opts.Mode == TradeRandomizeMode.GivenAndRequested && entry.OriginalRequestedSpecies > 0)
            {
                if (entry.OriginalGivenSpecies == entry.OriginalRequestedSpecies)
                {
                    entry.CurrentRequestedSpecies = entry.CurrentGivenSpecies;
                    usedRequests.Add(entry.CurrentRequestedSpecies);
                }
                else
                {
                    int newReq = PickUniqueSpecies(specRand, entry.OriginalRequestedSpecies, usedRequests, excludedSpecies: newGiven);
                    usedRequests.Add((ushort)newReq);
                    entry.CurrentRequestedSpecies = (ushort)newReq;
                }
            }
            else
            {
                entry.CurrentRequestedSpecies = entry.OriginalRequestedSpecies;
            }

            if (opts.RandomizeNicknames && nickIdx < availableNicknames.Count)
            {
                entry.CurrentNickname = availableNicknames[nickIdx++];
                entry.NicknameWasRandomizedOrEdited = true;
            }
            else
            {
                string origSpName = entry.OriginalGivenSpecies < speciesNames.Length ? speciesNames[entry.OriginalGivenSpecies] : string.Empty;
                if (!string.IsNullOrEmpty(origSpName) &&
                    entry.OriginalNickname.Equals(origSpName, StringComparison.OrdinalIgnoreCase) &&
                    entry.CurrentGivenSpecies < speciesNames.Length)
                {
                    entry.CurrentNickname = speciesNames[entry.CurrentGivenSpecies];
                }
                else
                {
                    entry.CurrentNickname = entry.OriginalNickname;
                }
                entry.NicknameWasRandomizedOrEdited = false;
            }

            if (opts.RandomizeOTNames && otIdx < availableOTs.Count)
            {
                entry.CurrentOTName = availableOTs[otIdx++];
                entry.CurrentOTID = (ushort)rng.Next(1, 65536);
                entry.OTWasRandomizedOrEdited = true;
            }
            else
            {
                entry.CurrentOTName = entry.OriginalOTName;
                entry.CurrentOTID = entry.OriginalOTID;
                entry.OTWasRandomizedOrEdited = false;
            }

            if (opts.RandomizeHeldItems && itemPool.Count > 0)
                entry.CurrentHeldItem = itemPool[rng.Next(itemPool.Count)];

            if (opts.IVMode == TradeIVMode.Random0To31)
            {
                for (int iv = 0; iv < 6; iv++)
                    entry.CurrentIVs[iv] = rng.Next(0, 32);
            }
            else if (opts.IVMode == TradeIVMode.CompetitiveHigh)
            {
                int[] statIndices = [0, 1, 2, 3, 4, 5];
                Shuffle(statIndices, rng);
                for (int k = 0; k < 3; k++)
                    entry.CurrentIVs[statIndices[k]] = 31;
                for (int k = 3; k < 6; k++)
                    entry.CurrentIVs[statIndices[k]] = rng.Next(20, 32);
            }

            if (opts.RandomizeNature)
                entry.CurrentNature = (byte)rng.Next(0, 25);

            if (opts.RandomizeAbility)
                entry.CurrentAbility = (byte)rng.Next(0, 3);
        }
    }

    private static int PickUniqueSpecies(
        SpeciesRandomizer specRand,
        int baseSpecies,
        HashSet<ushort> usedSpecies,
        int excludedSpecies)
    {
        int fallback = baseSpecies > 0 ? baseSpecies : 1;
        for (int attempt = 0; attempt < 64; attempt++)
        {
            int candidate = specRand.GetRandomSpecies(fallback);
            if (candidate != excludedSpecies && !usedSpecies.Contains((ushort)candidate))
                return candidate;
        }
        return specRand.GetRandomSpecies(fallback);
    }

    public void Save(List<InGameTradeEntry> entries, bool updateDialogues = true)
    {
        ArgumentNullException.ThrowIfNull(entries);

        if (config.Generation == 6)
        {
            SaveGen6Binary(entries);
            SaveGen6TextsAllLanguages(entries, updateDialogues);
        }
        else
        {
            SaveGen7Binary(entries);
            SaveGen7TextsAllLanguages(entries, updateDialogues);
        }

        foreach (var entry in entries)
        {
            entry.OriginalGivenSpecies = entry.CurrentGivenSpecies;
            entry.OriginalForm = entry.CurrentForm;
            entry.OriginalRequestedSpecies = entry.CurrentRequestedSpecies;
            entry.OriginalLevel = entry.CurrentLevel;
            entry.OriginalAbility = entry.CurrentAbility;
            entry.OriginalNature = entry.CurrentNature;
            entry.OriginalGender = entry.CurrentGender;
            entry.OriginalOTID = entry.CurrentOTID;
            entry.OriginalHeldItem = entry.CurrentHeldItem;
            entry.OriginalNickname = entry.CurrentNickname;
            entry.OriginalOTName = entry.CurrentOTName;
            Array.Copy(entry.CurrentIVs, entry.OriginalIVs, 6);
            entry.NicknameWasRandomizedOrEdited = false;
            entry.OTWasRandomizedOrEdited = false;
        }
    }

    private void SaveGen6Binary(List<InGameTradeEntry> entries)
    {
        if (codeData == null || string.IsNullOrEmpty(codeBinPath))
            throw new InvalidOperationException("Gen 6 code.bin is not loaded.");

        foreach (var entry in entries)
        {
            int o = entry.RecordOffset;
            BitConverter.GetBytes(entry.CurrentGivenSpecies).CopyTo(codeData, o + 0x00);
            codeData[o + 0x04] = entry.CurrentLevel;
            for (int iv = 0; iv < 6; iv++)
            {
                int val = entry.CurrentIVs[iv];
                codeData[o + 0x05 + iv] = val < 0 ? (byte)32 : (byte)Math.Clamp(val, 0, 31);
            }
            codeData[o + 0x0B] = entry.CurrentAbility;
            codeData[o + 0x0C] = entry.CurrentNature;
            codeData[o + 0x0D] = entry.CurrentGender;
            BitConverter.GetBytes(entry.CurrentOTID).CopyTo(codeData, o + 0x0E);
            BitConverter.GetBytes(entry.CurrentHeldItem).CopyTo(codeData, o + 0x10);
            BitConverter.GetBytes(entry.CurrentRequestedSpecies).CopyTo(codeData, o + 0x20);
        }

        File.WriteAllBytes(codeBinPath, codeData);
    }

    private void SaveGen7Binary(List<InGameTradeEntry> entries)
    {
        if (gen7StaticGarc == null || gen7Trades == null)
            throw new InvalidOperationException("Gen 7 Static GARC is not loaded.");

        byte[] buffer = new byte[gen7Trades.Length * EncounterTrade7.SIZE];
        for (int i = 0; i < entries.Count && i < gen7Trades.Length; i++)
        {
            var entry = entries[i];
            var tr = gen7Trades[i];

            tr.Species = entry.CurrentGivenSpecies;
            tr.Form = entry.CurrentForm;
            tr.Level = entry.CurrentLevel;
            tr.Ability = entry.CurrentAbility;
            tr.Nature = entry.CurrentNature;
            tr.Gender = entry.CurrentGender;
            tr.TID = entry.CurrentOTID;
            tr.HeldItem = entry.CurrentHeldItem;
            tr.TradeRequestSpecies = entry.CurrentRequestedSpecies;

            int[] ivs = new int[6];
            for (int iv = 0; iv < 6; iv++)
                ivs[iv] = entry.CurrentIVs[iv] < 0 ? -1 : Math.Clamp(entry.CurrentIVs[iv], 0, 31);
            tr.IVs = ivs;

            Array.Copy(tr.Data, 0, buffer, i * EncounterTrade7.SIZE, EncounterTrade7.SIZE);
        }

        gen7StaticFiles[4] = buffer;
        gen7StaticGarc.Files = gen7StaticFiles;
        gen7StaticGarc.Save();
    }

    private void SaveGen6TextsAllLanguages(List<InGameTradeEntry> entries, bool updateDialogues)
    {
        var gameRef = config.GetGARCReference("gametext");
        var storyRef = config.GetGARCReference("storytext");
        if (gameRef == null)
            return;

        int gtFile = config.XY ? XyGameTextFile : OrasGameTextFile;
        int speciesIdx = config.GetGameTextIndex(TextName.SpeciesNames);
        int langCount = config.LanguageCount;

        for (int lang = 0; lang < langCount; lang++)
        {
            var langGameRef = gameRef.GetRelativeGARC(lang, gameRef.Name);
            string gamePath = Path.Combine(config.RomFS, langGameRef.Reference);
            if (!File.Exists(gamePath))
                continue;

            var g = config.GetGARCByReference(langGameRef);
            byte[][] gFiles = g.Files;
            string[] langSpecies = TextFile.GetStrings(config, gFiles[speciesIdx], config.RemapCharacters);
            string[] tradeStrings = TextFile.GetStrings(config, gFiles[gtFile], config.RemapCharacters);

            foreach (var entry in entries)
            {
                if (entry.NicknameStringIndex < tradeStrings.Length)
                {
                    if (entry.NicknameWasRandomizedOrEdited)
                    {
                        tradeStrings[entry.NicknameStringIndex] = entry.CurrentNickname;
                    }
                    else if (entry.OriginalGivenSpecies < langSpecies.Length &&
                             entry.CurrentGivenSpecies < langSpecies.Length &&
                             tradeStrings[entry.NicknameStringIndex].Equals(langSpecies[entry.OriginalGivenSpecies], StringComparison.OrdinalIgnoreCase))
                    {
                        tradeStrings[entry.NicknameStringIndex] = langSpecies[entry.CurrentGivenSpecies];
                    }
                    else if (lang == config.Language &&
                             !string.Equals(entry.CurrentNickname, entry.OriginalNickname, StringComparison.Ordinal))
                    {
                        tradeStrings[entry.NicknameStringIndex] = entry.CurrentNickname;
                    }
                }

                if (entry.OTStringIndex < tradeStrings.Length && entry.OTWasRandomizedOrEdited)
                    tradeStrings[entry.OTStringIndex] = entry.CurrentOTName;
            }

            gFiles[gtFile] = TextFile.GetBytes(config, tradeStrings, config.RemapCharacters);
            g.Files = gFiles;
            g.Save();

            if (updateDialogues && config.XY && storyRef != null)
            {
                var langStoryRef = storyRef.GetRelativeGARC(lang, storyRef.Name);
                string storyPath = Path.Combine(config.RomFS, langStoryRef.Reference);
                if (File.Exists(storyPath))
                {
                    var s = config.GetGARCByReference(langStoryRef);
                    byte[][] sFiles = s.Files;
                    foreach (var (tradeIdx, storyFile) in XyHardcodedDialogues)
                    {
                        if (tradeIdx >= entries.Count || storyFile >= sFiles.Length)
                            continue;

                        var entry = entries[tradeIdx];
                        string[] lines = TextFile.GetStrings(config, sFiles[storyFile], config.RemapCharacters);
                        UpdateDialogueLinesForEntry(lines, null, entry, langSpecies);
                        sFiles[storyFile] = TextFile.GetBytes(config, lines, config.RemapCharacters);
                    }
                    s.Files = sFiles;
                    s.Save();
                }
            }
        }

        if (config.GARCGameText != null)
            config.InitializeGameText();
    }

    private void SaveGen7TextsAllLanguages(List<InGameTradeEntry> entries, bool updateDialogues)
    {
        var storyRef = config.GetGARCReference("storytext");
        var gameRef = config.GetGARCReference("gametext");
        if (storyRef == null || gameRef == null)
            return;

        int storyFile = Gen7StoryTextFile;
        int speciesIdx = config.GetGameTextIndex(TextName.SpeciesNames);
        int langCount = config.LanguageCount;

        for (int lang = 0; lang < langCount; lang++)
        {
            var langStoryRef = storyRef.GetRelativeGARC(lang, storyRef.Name);
            string storyPath = Path.Combine(config.RomFS, langStoryRef.Reference);
            if (!File.Exists(storyPath))
                continue;

            var langGameRef = gameRef.GetRelativeGARC(lang, gameRef.Name);
            string gamePath = Path.Combine(config.RomFS, langGameRef.Reference);
            string[] langSpecies;
            if (File.Exists(gamePath))
            {
                var g = config.GetGARCByReference(langGameRef);
                langSpecies = TextFile.GetStrings(config, g.GetFile(speciesIdx), config.RemapCharacters);
            }
            else
            {
                langSpecies = speciesNames;
            }

            var s = config.GetGARCByReference(langStoryRef);
            byte[][] sFiles = s.Files;
            if (storyFile >= sFiles.Length)
                continue;

            string[] lines = TextFile.GetStrings(config, sFiles[storyFile], config.RemapCharacters);

            foreach (var entry in entries)
            {
                if (entry.NicknameStringIndex < lines.Length)
                {
                    if (entry.NicknameWasRandomizedOrEdited)
                    {
                        lines[entry.NicknameStringIndex] = entry.CurrentNickname;
                    }
                    else if (entry.OriginalGivenSpecies < langSpecies.Length &&
                             entry.CurrentGivenSpecies < langSpecies.Length &&
                             lines[entry.NicknameStringIndex].Equals(langSpecies[entry.OriginalGivenSpecies], StringComparison.OrdinalIgnoreCase))
                    {
                        lines[entry.NicknameStringIndex] = langSpecies[entry.CurrentGivenSpecies];
                    }
                    else if (lang == config.Language &&
                             !string.Equals(entry.CurrentNickname, entry.OriginalNickname, StringComparison.Ordinal))
                    {
                        lines[entry.NicknameStringIndex] = entry.CurrentNickname;
                    }
                }

                if (entry.OTStringIndex < lines.Length && entry.OTWasRandomizedOrEdited)
                    lines[entry.OTStringIndex] = entry.CurrentOTName;

                if (updateDialogues && Gen7HardcodedDialogueLines.TryGetValue(entry.Index, out int[] lineIndices))
                    UpdateDialogueLinesForEntry(lines, lineIndices, entry, langSpecies);
            }

            sFiles[storyFile] = TextFile.GetBytes(config, lines, config.RemapCharacters);
            s.Files = sFiles;
            s.Save();
        }
    }

    private static void UpdateDialogueLinesForEntry(
        string[] lines,
        int[] lineIndices,
        InGameTradeEntry entry,
        string[] langSpecies)
    {
        string oldGiven = GetSafeSpeciesName(langSpecies, entry.OriginalGivenSpecies);
        string newGiven = GetSafeSpeciesName(langSpecies, entry.CurrentGivenSpecies);
        string oldReq = entry.OriginalRequestedSpecies > 0 ? GetSafeSpeciesName(langSpecies, entry.OriginalRequestedSpecies) : null;
        string newReq = entry.CurrentRequestedSpecies > 0 ? GetSafeSpeciesName(langSpecies, entry.CurrentRequestedSpecies) : null;

        if (string.IsNullOrEmpty(oldGiven) || string.IsNullOrEmpty(newGiven))
            return;

        if (lineIndices == null)
        {
            for (int i = 0; i < lines.Length; i++)
                lines[i] = ReplaceSpeciesInText(lines[i], oldReq, newReq, oldGiven, newGiven);
        }
        else
        {
            foreach (int idx in lineIndices)
            {
                if (idx >= 0 && idx < lines.Length)
                    lines[idx] = ReplaceSpeciesInText(lines[idx], oldReq, newReq, oldGiven, newGiven);
            }
        }
    }

    private static string ReplaceSpeciesInText(
        string text,
        string oldReq,
        string newReq,
        string oldGiven,
        string newGiven)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        if (!string.IsNullOrEmpty(oldReq) && !string.IsNullOrEmpty(newReq))
        {
            if (string.Equals(oldReq, oldGiven, StringComparison.Ordinal))
            {
                if (string.Equals(newReq, newGiven, StringComparison.Ordinal))
                    return text.Replace(oldGiven, newGiven, StringComparison.Ordinal);

                // Edge case (e.g., Phantump-for-Phantump where only Given changed):
                // if both names appear in the line, keep earlier (request) and update last (offer)
                int first = text.IndexOf(oldGiven, StringComparison.Ordinal);
                int last = text.LastIndexOf(oldGiven, StringComparison.Ordinal);
                if (first >= 0 && last > first)
                    return text[..last] + newGiven + text[(last + oldGiven.Length)..];

                return text;
            }

            const string reqToken = "\uE001";
            const string givenToken = "\uE002";
            string staged = text
                .Replace(oldReq, reqToken, StringComparison.Ordinal)
                .Replace(oldGiven, givenToken, StringComparison.Ordinal);
            return staged
                .Replace(reqToken, newReq, StringComparison.Ordinal)
                .Replace(givenToken, newGiven, StringComparison.Ordinal);
        }

        return text.Replace(oldGiven, newGiven, StringComparison.Ordinal);
    }

    private static string GetSafeSpeciesName(string[] names, ushort species)
    {
        return species > 0 && species < names.Length ? names[species] : null;
    }

    private static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
