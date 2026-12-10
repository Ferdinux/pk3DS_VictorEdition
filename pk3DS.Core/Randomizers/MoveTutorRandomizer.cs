using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using pk3DS.Core.CTR;
using pk3DS.Core.Structures;
using pk3DS.Core.Structures.PersonalInfo;

namespace pk3DS.Core.Randomizers;

public enum MoveTutorCompatibilityMode
{
    Unchanged,
    PreferSameType,
    RandomCompletely,
    Full,
}

public sealed record MoveTutorMoveInfo(ushort Id, string Name, string TypeName, int Category, int Power);

public sealed class MoveTutorSlot
{
    public int Index { get; }
    public int LocationIndex { get; }
    public string LocationName { get; }
    public int ShopOffset { get; }
    public int CompatGroup { get; internal set; }
    public int CompatBitIndex { get; internal set; }
    public int CompatByteOffset { get; internal set; }

    public ushort OriginalMove { get; internal set; }
    public ushort CurrentMove { get; set; }
    public ushort OriginalBP { get; internal set; }
    public ushort CurrentBP { get; set; }
    public bool IsLocked { get; set; }

    public bool IsPaired => CompatGroup >= 0 && CompatBitIndex >= 0 && CompatByteOffset >= 0;

    public MoveTutorSlot(
        int index,
        int locationIndex,
        string locationName,
        int shopOffset,
        ushort originalMove,
        ushort originalBP)
    {
        Index = index;
        LocationIndex = locationIndex;
        LocationName = locationName;
        ShopOffset = shopOffset;
        OriginalMove = originalMove;
        CurrentMove = originalMove;
        OriginalBP = originalBP;
        CurrentBP = originalBP;
        CompatGroup = -1;
        CompatBitIndex = -1;
        CompatByteOffset = -1;
    }
}

public sealed class MoveTutorRandomizerOptions
{
    public bool AvoidTMsHMs { get; set; } = true;
    public bool ForceGoodDamaging { get; set; }
    public int GoodDamagingPercent { get; set; } = 50;
    public bool ExcludeSelectedMoves { get; set; } = true;
    public HashSet<int> CustomExcludedMoves { get; set; }
    public bool SetFixedBP { get; set; }
    public ushort FixedBPValue { get; set; } = 4;
}

/// <summary>
/// Loads, edits, randomizes, and saves Move Tutors for ORAS and USUM while keeping
/// the shop/display table and the Personal compatibility table synchronized 1-to-1.
/// </summary>
public sealed class MoveTutorHandler
{
    private readonly record struct CompatEntry(int Group, int BitIndex, int ByteOffset, ushort MoveId);

    private static readonly byte[] OrasShopPrefix = [0x8A, 0x02, 0x00, 0x00, 0x30, 0x00, 0x00, 0x00];
    private static readonly int[] OrasShopBoothCounts = [17, 19, 16, 8];
    private static readonly int[] OrasCompatCounts = [15, 17, 16, 15];
    private static readonly byte[] OrasCompatLocator = [0xC2, 0x01, 0x57, 0x01, 0xA2, 0x00, 0x12, 0x02, 0x44, 0x01, 0xBA, 0x01];
    private static readonly byte[] OrasCompatVanillaSig =
    [
        0x00, 0x46, 0x6F, 0x72, 0x6D, 0x61, 0x74, 0x54, 0x79, 0x70, 0x65, 0x00, 0x00, 0x45, 0x64, 0x67,
        0x65, 0x49, 0x44, 0x00, 0xFF,
    ];
    private static readonly byte[] OrasCompatPatchedSig =
    [
        0x00, 0x46, 0x6F, 0x72, 0x6D, 0x61, 0x74, 0x54, 0x79, 0x70, 0x65, 0x00, 0x00, 0x45, 0x64, 0x67,
        0x65, 0x49, 0x44, 0x00, 0x00, 0x63, 0x3A, 0x5C, 0x72, 0x65, 0x76, 0x69, 0x73, 0x69, 0x6F, 0x6E,
        0x31, 0x5F, 0x73, 0x61, 0x6E, 0x67, 0x6F, 0x5C, 0x73, 0x61, 0x6E, 0x67, 0x6F, 0x5F, 0x70, 0x72,
        0x6F, 0x6A, 0x65, 0x63, 0x74, 0x5C, 0x70, 0x72, 0x6F, 0x67, 0x5C, 0x73, 0x72, 0x63, 0x2F, 0x73,
        0x79, 0x73, 0x74, 0x65, 0x6D, 0x2F, 0x6D, 0x6F, 0x74, 0x69, 0x6F, 0x6E, 0x2F, 0x4D, 0x6F, 0x74,
        0x69, 0x6F, 0x6E, 0x2E, 0x63, 0x70, 0x70, 0x00, 0x00,
    ];
    private static readonly byte[] OrasTMSignature = [0xD4, 0x00, 0xAE, 0x02, 0xAF, 0x02, 0xB0, 0x02];

    private const int UsumShopCountsOffset = 0x52D2;
    private const int UsumShopEntriesOffset = 0x54DE;
    private static readonly byte[] UsumCompatPrefix = [0x5F, 0x6F, 0x6E, 0x5F, 0x6F, 0x66, 0x66, 0xFF];
    private static readonly byte[] UsumTMSignature = [0x03, 0x40, 0x03, 0x41, 0x03, 0x42, 0x03, 0x43, 0x03];

    private static readonly HashSet<int> BaseIllegalMoves =
    [
        0,
        165, // Struggle
        448, // Chatter
        617, // Light of Ruin
        621, // Hyperspace Fury
    ];

    private static readonly HashSet<int> BannedForGoodDamaging =
    [
        12, 32, 49, 82, 90, 99, 120, 132, 138, 153, 173, 205, 206, 248, 252, 255,
        264, 301, 329, 353, 364, 387, 389, 485, 492, 704,
    ];

    private static readonly int[] DefaultBrokenMoveIds =
    [
        12,  // Guillotine
        32,  // Horn Drill
        49,  // Sonic Boom
        82,  // Dragon Rage
        90,  // Fissure
        120, // Self-Destruct
        150, // Splash
        153, // Explosion
        166, // Sketch
        329, // Sheer Cold
        606, // Celebrate
        607, // Hold Hands
    ];

    private static readonly string[] OrasLocationNames = ["Battle Resort 1", "Battle Resort 2", "Battle Resort 3", "Battle Resort 4"];
    private static readonly string[] UsumLocationNames = ["Big Wave Beach", "Heahea Beach", "Ula'ula Beach", "Battle Tree"];

    private readonly GameConfig config;
    private readonly string romFSPath;
    private readonly string exeFSPath;
    private readonly string[] moveNames;
    private readonly string[] typeNames;

    private string codeBinPath;
    private string shopCroPath;
    private byte[] codeData;
    private byte[] croData;

    public string GameKey => config.ORAS ? "ORAS" : config.USUM ? "USUM" : config.Version.ToString();
    public string[] LocationNames => config.ORAS ? OrasLocationNames : UsumLocationNames;
    public int UnpairedCount { get; private set; }
    public bool HasTMsLoaded { get; private set; }
    public HashSet<ushort> CurrentTMsHMs { get; } = [];

    public MoveTutorHandler(GameConfig config, string romFSPath, string exeFSPath)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        this.romFSPath = romFSPath;
        this.exeFSPath = exeFSPath;
        moveNames = config.GetText(TextName.MoveNames);
        typeNames = config.GetText(TextName.Types);
    }

    public List<MoveTutorSlot> Load()
    {
        if (!config.ORAS && !config.USUM)
            throw new NotSupportedException("Move Tutor editing is only supported for ORAS and USUM.");
        if (string.IsNullOrEmpty(exeFSPath))
            throw new InvalidOperationException("No ExeFS path loaded.");

        codeBinPath = ExeFS.FindCodeBin(exeFSPath)
            ?? throw new FileNotFoundException("No code.bin / .code.bin found in ExeFS.");
        codeData = File.ReadAllBytes(codeBinPath);
        if (codeData.Length % 0x200 != 0)
            throw new InvalidDataException("code.bin is compressed and cannot be edited. Decompress ExeFS code.bin first.");

        CurrentTMsHMs.Clear();
        HasTMsLoaded = false;

        List<MoveTutorSlot> slots;
        List<CompatEntry> compatEntries;

        if (config.ORAS)
        {
            slots = LoadOrasShopSlots();
            compatEntries = LoadOrasCompatEntries();
            LoadOrasTMs();
        }
        else
        {
            if (string.IsNullOrEmpty(romFSPath))
                throw new InvalidOperationException("No RomFS path loaded.");
            shopCroPath = Path.Combine(romFSPath, "Shop.cro");
            if (!File.Exists(shopCroPath))
                throw new FileNotFoundException("Shop.cro not found in RomFS.", shopCroPath);
            croData = File.ReadAllBytes(shopCroPath);

            slots = LoadUsumShopSlots();
            compatEntries = LoadUsumCompatEntries(slots.Count);
            LoadUsumTMs();
        }

        PairSlotsToCompat(slots, compatEntries);
        return slots;
    }

    private List<MoveTutorSlot> LoadOrasShopSlots()
    {
        int prefixPos = Util.IndexOfBytes(codeData, OrasShopPrefix, 0x400000, 0);
        if (prefixPos < 0)
            throw new InvalidDataException("Could not locate ORAS Move Tutor shop table in .code.bin.");

        int cursor = prefixPos + OrasShopPrefix.Length;
        var slots = new List<MoveTutorSlot>(60);
        int globalIdx = 0;

        for (int locIdx = 0; locIdx < OrasShopBoothCounts.Length; locIdx++)
        {
            int count = OrasShopBoothCounts[locIdx];
            string locName = OrasLocationNames[locIdx];
            for (int i = 0; i < count; i++)
            {
                int entryOffset = cursor + (globalIdx * 8);
                ushort moveId = BitConverter.ToUInt16(codeData, entryOffset);
                ushort bp = BitConverter.ToUInt16(codeData, entryOffset + 4);
                slots.Add(new MoveTutorSlot(globalIdx, locIdx, locName, entryOffset, moveId, bp));
                globalIdx++;
            }
        }
        return slots;
    }

    private List<CompatEntry> LoadOrasCompatEntries()
    {
        int offset = FindOrasCompatOffset(codeData);
        if (offset < 0)
            throw new InvalidDataException("Could not locate ORAS Move Tutor compatibility table in .code.bin.");

        var entries = new List<CompatEntry>(63);
        int pos = offset;
        for (int g = 0; g < OrasCompatCounts.Length; g++)
        {
            int count = OrasCompatCounts[g];
            for (int bit = 0; bit < count; bit++)
            {
                ushort mv = BitConverter.ToUInt16(codeData, pos);
                entries.Add(new CompatEntry(g, bit, pos, mv));
                pos += 2;
            }
            pos += 2; // 0x026E end-cap between groups
        }
        return entries;
    }

    private static int FindOrasCompatOffset(byte[] data)
    {
        int pos = Util.IndexOfBytes(data, OrasCompatVanillaSig, 0x400000, 0);
        if (pos >= 0)
            return pos + OrasCompatVanillaSig.Length;

        pos = Util.IndexOfBytes(data, OrasCompatPatchedSig, 0x400000, 0);
        if (pos >= 0)
            return pos + OrasCompatPatchedSig.Length;

        return Util.IndexOfBytes(data, OrasCompatLocator, 0x400000, 0);
    }

    /// <summary>
    /// Reads the live Move Tutor compatibility move IDs from <c>code.bin</c> in exact
    /// Personal compatibility bit order (63 moves for ORAS, 67 for USUM).
    /// Returns an empty array if <c>code.bin</c> is missing, compressed, or unsupported.
    /// </summary>
    public static ushort[] GetCurrentCompatTutorMoves(GameConfig config, string exeFSPath)
    {
        if (config == null || (!config.ORAS && !config.USUM) || string.IsNullOrEmpty(exeFSPath))
            return [];

        string codeBinPath = ExeFS.FindCodeBin(exeFSPath);
        if (string.IsNullOrEmpty(codeBinPath) || !File.Exists(codeBinPath))
            return [];

        try
        {
            byte[] data = File.ReadAllBytes(codeBinPath);
            if (data.Length % 0x200 != 0)
                return [];

            if (config.ORAS)
            {
                int offset = FindOrasCompatOffset(data);
                if (offset < 0)
                    return [];

                var result = new ushort[OrasCompatCounts.Sum()];
                int idx = 0;
                int pos = offset;
                for (int g = 0; g < OrasCompatCounts.Length; g++)
                {
                    int count = OrasCompatCounts[g];
                    for (int bit = 0; bit < count; bit++)
                    {
                        if (pos + 2 > data.Length)
                            return [];
                        result[idx++] = BitConverter.ToUInt16(data, pos);
                        pos += 2;
                    }
                    pos += 2; // 0x026E end-cap between groups
                }
                return result;
            }

            if (config.USUM)
            {
                int pos = Util.IndexOfBytes(data, UsumCompatPrefix, 0x400000, 0);
                if (pos < 0)
                    return [];

                int start = pos + UsumCompatPrefix.Length;
                const int usumCompatCount = 67;
                if (start + (usumCompatCount * 2) > data.Length)
                    return [];

                var result = new ushort[usumCompatCount];
                for (int i = 0; i < usumCompatCount; i++)
                    result[i] = BitConverter.ToUInt16(data, start + (i * 2));
                return result;
            }
        }
        catch
        {
            return [];
        }

        return [];
    }

    private void LoadOrasTMs()
    {
        int pos = Util.IndexOfBytes(codeData, OrasTMSignature, 0x400000, 0);
        if (pos < 0)
            return;

        int ofs = pos + OrasTMSignature.Length;
        for (int i = 0; i < 107; i++)
            CurrentTMsHMs.Add(BitConverter.ToUInt16(codeData, ofs + (2 * i)));
        HasTMsLoaded = true;
    }

    private List<MoveTutorSlot> LoadUsumShopSlots()
    {
        if (croData.Length < UsumShopEntriesOffset)
            throw new InvalidDataException("Shop.cro is smaller than expected.");

        int[] counts = new int[4];
        int total = 0;
        for (int i = 0; i < 4; i++)
        {
            counts[i] = croData[UsumShopCountsOffset + i];
            total += counts[i];
        }

        if (UsumShopEntriesOffset + (total * 4) > croData.Length)
            throw new InvalidDataException("Shop.cro tutor counts exceed file length.");

        var slots = new List<MoveTutorSlot>(total);
        int globalIdx = 0;
        for (int locIdx = 0; locIdx < 4; locIdx++)
        {
            string locName = UsumLocationNames[locIdx];
            for (int i = 0; i < counts[locIdx]; i++)
            {
                int entryOffset = UsumShopEntriesOffset + (globalIdx * 4);
                ushort moveId = BitConverter.ToUInt16(croData, entryOffset);
                ushort bp = BitConverter.ToUInt16(croData, entryOffset + 2);
                slots.Add(new MoveTutorSlot(globalIdx, locIdx, locName, entryOffset, moveId, bp));
                globalIdx++;
            }
        }
        return slots;
    }

    private List<CompatEntry> LoadUsumCompatEntries(int count)
    {
        int pos = Util.IndexOfBytes(codeData, UsumCompatPrefix, 0x400000, 0);
        if (pos < 0)
            throw new InvalidDataException("Could not locate USUM Move Tutor compatibility table in code.bin.");

        int start = pos + UsumCompatPrefix.Length;
        var entries = new List<CompatEntry>(count);
        for (int i = 0; i < count; i++)
        {
            int entryPos = start + (i * 2);
            ushort mv = BitConverter.ToUInt16(codeData, entryPos);
            entries.Add(new CompatEntry(0, i, entryPos, mv));
        }
        return entries;
    }

    private void LoadUsumTMs()
    {
        int pos = Util.IndexOfBytes(codeData, UsumTMSignature, 0x400000, 0);
        if (pos < 0)
            return;

        int ofs = pos + UsumTMSignature.Length + 0x22;
        if (ofs + 200 > codeData.Length)
            return;

        for (int i = 0; i < 100; i++)
            CurrentTMsHMs.Add(BitConverter.ToUInt16(codeData, ofs + (2 * i)));
        HasTMsLoaded = true;
    }

    private void PairSlotsToCompat(List<MoveTutorSlot> slots, List<CompatEntry> compatEntries)
    {
        bool[] used = new bool[compatEntries.Count];
        int unpaired = 0;

        foreach (var slot in slots)
        {
            int match = -1;
            for (int i = 0; i < compatEntries.Count; i++)
            {
                if (!used[i] && compatEntries[i].MoveId == slot.OriginalMove)
                {
                    match = i;
                    break;
                }
            }

            if (match >= 0)
            {
                used[match] = true;
                var entry = compatEntries[match];
                slot.CompatGroup = entry.Group;
                slot.CompatBitIndex = entry.BitIndex;
                slot.CompatByteOffset = entry.ByteOffset;
            }
            else
            {
                unpaired++;
            }
        }

        UnpairedCount = unpaired;
    }

    public HashSet<int> GetIllegalMoves()
    {
        var illegal = new HashSet<int>(BaseIllegalMoves);
        if (config.Generation == 7)
        {
            illegal.Add(464); // Dark Void (restricted in Gen 7)
            foreach (int zMove in Legal.Z_Moves)
                illegal.Add(zMove);
        }
        return illegal;
    }

    public List<MoveTutorMoveInfo> GetValidMoveInfos()
    {
        var illegal = GetIllegalMoves();
        int maxId = Math.Min(config.Info.MaxMoveID, Math.Min(moveNames.Length - 1, config.Moves.Length - 1));
        var list = new List<MoveTutorMoveInfo>(maxId);

        for (int id = 1; id <= maxId; id++)
        {
            if (illegal.Contains(id))
                continue;

            string name = moveNames[id];
            if (string.IsNullOrWhiteSpace(name))
                continue;

            var mv = config.Moves[id];
            string typeName = (mv.Type >= 0 && mv.Type < typeNames.Length) ? typeNames[mv.Type] : $"Type {mv.Type}";
            list.Add(new MoveTutorMoveInfo((ushort)id, name, typeName, mv.Category, mv.Power));
        }

        return list;
    }

    public List<ushort> GetValidTutorMoves() => GetValidMoveInfos().Select(m => m.Id).ToList();

    public HashSet<int> GetDefaultBrokenMoves()
    {
        var validSet = new HashSet<int>(GetValidTutorMoves().Select(id => (int)id));
        return [.. DefaultBrokenMoveIds.Where(validSet.Contains)];
    }

    public Dictionary<string, HashSet<int>> GetQuickToggleGroups()
    {
        var validIds = GetValidTutorMoves().Select(id => (int)id).ToHashSet();
        HashSet<int> Filter(IEnumerable<int> ids) => [.. ids.Where(validIds.Contains)];

        var statusMoves = new HashSet<int>();
        foreach (int id in validIds)
        {
            if (id < config.Moves.Length && config.Moves[id].Category == 0)
                statusMoves.Add(id);
        }

        return new Dictionary<string, HashSet<int>>
        {
            ["OHKO Moves"] = Filter([12, 32, 90, 329]),
            ["Fixed-Damage Moves"] = Filter([49, 69, 82, 101, 149, 162, 283, 515]),
            ["Self-KO Moves"] = Filter([120, 153, 262, 361, 461, 515]),
            ["Status Moves"] = statusMoves,
            ["Recharge / Two-Turn Moves"] = Filter([63, 76, 130, 143, 307, 308, 338, 416, 459, 553, 554, 566, 601]),
            ["Recovery Moves"] = Filter([105, 135, 156, 208, 234, 235, 236, 273, 303, 355, 456, 659, 668]),
            ["Sleep Moves"] = Filter([47, 79, 95, 142, 147, 281, 320, 464]),
        };
    }

    public bool IsGoodDamaging(int moveId)
    {
        if (moveId <= 0 || moveId >= config.Moves.Length || BannedForGoodDamaging.Contains(moveId))
            return false;

        var mv = config.Moves[moveId];
        if (mv.Category is not (1 or 2))
            return false;

        double hitCount = (mv.HitMin == 2 && mv.HitMax == 5)
            ? 3.0
            : (mv.HitMin > 1 && mv.HitMin == mv.HitMax) ? mv.HitMin : 1.0;

        double effPower = mv.Power * hitCount;
        bool perfectAcc = mv.Accuracy == 0 || mv.Accuracy >= 101;
        return effPower >= 100 || (effPower >= 50 && (mv.Accuracy >= 90 || perfectAcc));
    }

    public void Randomize(List<MoveTutorSlot> slots, MoveTutorRandomizerOptions opts, Random rng = null)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(opts);
        rng ??= Util.Rand;

        var unlocked = slots.Where(s => !s.IsLocked).ToList();
        if (unlocked.Count == 0)
            return;

        var lockedMoves = new HashSet<ushort>(slots.Where(s => s.IsLocked).Select(s => s.CurrentMove));
        var excluded = (opts.ExcludeSelectedMoves && opts.CustomExcludedMoves != null)
            ? opts.CustomExcludedMoves
            : [];

        var candidates = new List<ushort>();
        foreach (ushort id in GetValidTutorMoves())
        {
            if (lockedMoves.Contains(id))
                continue;
            if (opts.AvoidTMsHMs && CurrentTMsHMs.Contains(id))
                continue;
            if (excluded.Contains(id))
                continue;
            candidates.Add(id);
        }

        if (candidates.Count < unlocked.Count)
        {
            throw new InvalidOperationException(
                $"Not enough valid moves left to fill {unlocked.Count} unlocked tutor slots (only {candidates.Count} moves available after exclusions).");
        }

        var shuffledSlots = unlocked.ToList();
        Shuffle(shuffledSlots, rng);

        if (opts.ForceGoodDamaging && opts.GoodDamagingPercent > 0)
        {
            int goodTarget = (int)Math.Round(shuffledSlots.Count * Math.Clamp(opts.GoodDamagingPercent, 0, 100) / 100.0);
            var goodPool = candidates.Where(id => IsGoodDamaging(id)).ToList();
            var otherPool = candidates.Where(id => !IsGoodDamaging(id)).ToList();

            Shuffle(goodPool, rng);
            Shuffle(otherPool, rng);

            int goodAssigned = Math.Min(goodTarget, Math.Min(goodPool.Count, shuffledSlots.Count));
            for (int i = 0; i < goodAssigned; i++)
                shuffledSlots[i].CurrentMove = goodPool[i];

            var remainingPool = new List<ushort>(goodPool.Count - goodAssigned + otherPool.Count);
            for (int i = goodAssigned; i < goodPool.Count; i++)
                remainingPool.Add(goodPool[i]);
            remainingPool.AddRange(otherPool);
            Shuffle(remainingPool, rng);

            int remIdx = 0;
            for (int i = goodAssigned; i < shuffledSlots.Count; i++)
                shuffledSlots[i].CurrentMove = remainingPool[remIdx++];
        }
        else
        {
            Shuffle(candidates, rng);
            for (int i = 0; i < shuffledSlots.Count; i++)
                shuffledSlots[i].CurrentMove = candidates[i];
        }

        if (opts.SetFixedBP)
        {
            foreach (var slot in unlocked)
                slot.CurrentBP = opts.FixedBPValue;
        }
    }

    public void Save(
        List<MoveTutorSlot> slots,
        MoveTutorCompatibilityMode compatMode = MoveTutorCompatibilityMode.Unchanged,
        bool followEvolutions = true,
        Random rng = null)
    {
        ArgumentNullException.ThrowIfNull(slots);
        if (codeData == null || string.IsNullOrEmpty(codeBinPath))
            throw new InvalidOperationException("Move Tutor data has not been loaded.");

        if (config.ORAS)
        {
            foreach (var slot in slots)
            {
                BitConverter.GetBytes(slot.CurrentMove).CopyTo(codeData, slot.ShopOffset);
                BitConverter.GetBytes(slot.CurrentBP).CopyTo(codeData, slot.ShopOffset + 4);
                if (slot.CompatByteOffset >= 0)
                    BitConverter.GetBytes(slot.CurrentMove).CopyTo(codeData, slot.CompatByteOffset);
            }
            File.WriteAllBytes(codeBinPath, codeData);
        }
        else
        {
            if (croData == null || string.IsNullOrEmpty(shopCroPath))
                throw new InvalidOperationException("Shop.cro data has not been loaded.");

            foreach (var slot in slots)
            {
                BitConverter.GetBytes(slot.CurrentMove).CopyTo(croData, slot.ShopOffset);
                BitConverter.GetBytes(slot.CurrentBP).CopyTo(croData, slot.ShopOffset + 2);
                if (slot.CompatByteOffset >= 0)
                    BitConverter.GetBytes(slot.CurrentMove).CopyTo(codeData, slot.CompatByteOffset);
            }
            File.WriteAllBytes(shopCroPath, croData);
            File.WriteAllBytes(codeBinPath, codeData);
        }

        foreach (var slot in slots)
        {
            slot.OriginalMove = slot.CurrentMove;
            slot.OriginalBP = slot.CurrentBP;
        }

        if (compatMode != MoveTutorCompatibilityMode.Unchanged)
            ApplyCompatibility(slots, compatMode, followEvolutions, rng ?? Util.Rand);
    }

    public void ApplyCompatibility(
        List<MoveTutorSlot> slots,
        MoveTutorCompatibilityMode compatMode,
        bool followEvolutions,
        Random rng = null)
    {
        if (compatMode == MoveTutorCompatibilityMode.Unchanged)
            return;

        rng ??= Util.Rand;
        var table = config.Personal.Table;
        var pairedSlots = slots.Where(s => s.CompatGroup >= 0 && s.CompatBitIndex >= 0).ToList();
        if (pairedSlots.Count == 0 || table.Length <= 1)
            return;

        if (compatMode == MoveTutorCompatibilityMode.Full)
        {
            for (int i = 1; i < table.Length; i++)
            {
                var tutors = table[i].SpecialTutors;
                foreach (var s in pairedSlots)
                {
                    if (s.CompatGroup < tutors.Length && s.CompatBitIndex < tutors[s.CompatGroup].Length)
                        tutors[s.CompatGroup][s.CompatBitIndex] = true;
                }
                table[i].SpecialTutors = tutors;
            }
        }
        else
        {
            bool preferSameType = compatMode == MoveTutorCompatibilityMode.PreferSameType;
            var specFormMap = BuildSpeciesFormMap(table);
            var childrenByParent = BuildEvolutionGraph(table, specFormMap);
            var hasParent = new bool[table.Length];
            foreach (var children in childrenByParent)
            {
                foreach (int child in children)
                    hasParent[child] = true;
            }

            if (!followEvolutions)
            {
                for (int i = 1; i < table.Length; i++)
                    RandomizeEntryCompatibility(table[i], pairedSlots, preferSameType, rng);
            }
            else
            {
                var visited = new bool[table.Length];
                var queue = new Queue<int>();

                for (int i = 1; i < table.Length; i++)
                {
                    if (hasParent[i])
                        continue;

                    RandomizeEntryCompatibility(table[i], pairedSlots, preferSameType, rng);
                    visited[i] = true;
                    queue.Enqueue(i);
                }

                while (queue.Count > 0)
                {
                    int parentIdx = queue.Dequeue();
                    var parentEntry = table[parentIdx];

                    foreach (int childIdx in childrenByParent[parentIdx])
                    {
                        var childEntry = table[childIdx];
                        if (!visited[childIdx])
                        {
                            PropagateCompatToUnvisitedChild(parentEntry, childEntry, pairedSlots, preferSameType, rng);
                            visited[childIdx] = true;
                            queue.Enqueue(childIdx);
                        }
                        else
                        {
                            MergeCompatIntoVisitedChild(parentEntry, childEntry, pairedSlots);
                        }
                    }
                }

                // Fallback for any disconnected cycle
                for (int i = 1; i < table.Length; i++)
                {
                    if (!visited[i])
                        RandomizeEntryCompatibility(table[i], pairedSlots, preferSameType, rng);
                }
            }
        }

        byte[][] files = config.GARCPersonal.Files;
        for (int i = 0; i < table.Length && i < files.Length - 1; i++)
            files[i] = table[i].Write();
        for (int i = 0; i < files.Length - 1; i++)
            files[i].CopyTo(files[^1], i * files[i].Length);

        config.GARCPersonal.Files = files;
        config.GARCPersonal.Save();
        config.InitializePersonal();
    }

    private (int Species, int Form)[] BuildSpeciesFormMap(PersonalInfo[] table)
    {
        var map = new (int Species, int Form)[table.Length];
        int maxSpecies = Math.Min(config.MaxSpeciesID, table.Length - 1);
        for (int sp = 1; sp <= maxSpecies; sp++)
        {
            map[sp] = (sp, 0);
            int formeCount = table[sp].FormeCount;
            for (int f = 1; f < formeCount; f++)
            {
                int idx = table[sp].FormeIndex(sp, f);
                if (idx > 0 && idx < table.Length)
                    map[idx] = (sp, f);
            }
        }
        return map;
    }

    private List<int>[] BuildEvolutionGraph(PersonalInfo[] table, (int Species, int Form)[] specFormMap)
    {
        var edges = new List<int>[table.Length];
        for (int i = 0; i < table.Length; i++)
            edges[i] = [];

        var evos = config.Evolutions;
        if (evos == null)
            return edges;

        for (int parentIdx = 1; parentIdx < table.Length && parentIdx < evos.Length; parentIdx++)
        {
            var evoList = evos[parentIdx]?.PossibleEvolutions;
            if (evoList == null)
                continue;

            int parentForm = specFormMap[parentIdx].Form;
            foreach (var evo in evoList)
            {
                if (evo == null || evo.Species <= 0 || evo.Species > config.MaxSpeciesID || evo.Species >= table.Length)
                    continue;

                int targetForm = evo.Form < 0 ? parentForm : evo.Form;
                int childIdx = table[evo.Species].FormeIndex(evo.Species, targetForm);
                if (childIdx <= 0 || childIdx >= table.Length || childIdx == parentIdx)
                    continue;

                if (!edges[parentIdx].Contains(childIdx))
                    edges[parentIdx].Add(childIdx);
            }
        }

        return edges;
    }

    private void RandomizeEntryCompatibility(
        PersonalInfo entry,
        List<MoveTutorSlot> pairedSlots,
        bool preferSameType,
        Random rng)
    {
        var tutors = entry.SpecialTutors;
        foreach (var slot in pairedSlots)
        {
            if (slot.CompatGroup >= tutors.Length || slot.CompatBitIndex >= tutors[slot.CompatGroup].Length)
                continue;

            double prob = GetLearnProbability(entry, slot.CurrentMove, preferSameType);
            tutors[slot.CompatGroup][slot.CompatBitIndex] = rng.NextDouble() < prob;
        }
        entry.SpecialTutors = tutors;
    }

    private void PropagateCompatToUnvisitedChild(
        PersonalInfo parent,
        PersonalInfo child,
        List<MoveTutorSlot> pairedSlots,
        bool preferSameType,
        Random rng)
    {
        var pTutors = parent.SpecialTutors;
        var cTutors = child.SpecialTutors;

        foreach (var slot in pairedSlots)
        {
            if (slot.CompatGroup >= pTutors.Length || slot.CompatBitIndex >= pTutors[slot.CompatGroup].Length)
                continue;
            if (slot.CompatGroup >= cTutors.Length || slot.CompatBitIndex >= cTutors[slot.CompatGroup].Length)
                continue;

            if (pTutors[slot.CompatGroup][slot.CompatBitIndex])
            {
                cTutors[slot.CompatGroup][slot.CompatBitIndex] = true;
                continue;
            }

            double gainProb = 0.25;
            if (preferSameType)
            {
                gainProb = 0.10;
                int mvType = GetMoveType(slot.CurrentMove);
                if (mvType >= 0 && HasGainedType(parent, child, mvType))
                    gainProb = 0.90;
            }
            cTutors[slot.CompatGroup][slot.CompatBitIndex] = rng.NextDouble() < gainProb;
        }

        child.SpecialTutors = cTutors;
    }

    private static void MergeCompatIntoVisitedChild(
        PersonalInfo parent,
        PersonalInfo child,
        List<MoveTutorSlot> pairedSlots)
    {
        var pTutors = parent.SpecialTutors;
        var cTutors = child.SpecialTutors;

        foreach (var slot in pairedSlots)
        {
            if (slot.CompatGroup < pTutors.Length && slot.CompatBitIndex < pTutors[slot.CompatGroup].Length &&
                slot.CompatGroup < cTutors.Length && slot.CompatBitIndex < cTutors[slot.CompatGroup].Length &&
                pTutors[slot.CompatGroup][slot.CompatBitIndex])
            {
                cTutors[slot.CompatGroup][slot.CompatBitIndex] = true;
            }
        }

        child.SpecialTutors = cTutors;
    }

    private int GetMoveType(int moveId)
    {
        return (moveId > 0 && moveId < config.Moves.Length) ? config.Moves[moveId].Type : -1;
    }

    private double GetLearnProbability(PersonalInfo pi, int moveId, bool preferSameType)
    {
        if (!preferSameType)
            return 0.50;

        int mvType = GetMoveType(moveId);
        if (mvType >= 0 && (pi.Types[0] == mvType || pi.Types[1] == mvType))
            return 0.90;
        if (mvType == 0) // Normal
            return 0.50;
        return 0.25;
    }

    private static bool HasGainedType(PersonalInfo parent, PersonalInfo child, int mvType)
    {
        bool childHasType = child.Types[0] == mvType || child.Types[1] == mvType;
        bool parentHasType = parent.Types[0] == mvType || parent.Types[1] == mvType;
        return childHasType && !parentHasType;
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
