using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using pk3DS.Core.CTR;

namespace pk3DS.Core.Randomizers;

public enum FieldItemMode
{
    Shuffle,
    Random,
    RandomEven,
}

public sealed class FieldItemSlot
{
    public int Index { get; }
    public string Category { get; }
    public ushort OriginalItemId { get; }
    public ushort CurrentItemId { get; set; }
    public bool IsModifiable { get; }
    public bool IsTM { get; }

    internal int StorageKind { get; }
    internal int AreaOrScriptIndex { get; }
    internal int SubIndex { get; }
    internal int ByteOffset { get; }

    public FieldItemSlot(
        int index,
        string category,
        ushort originalItemId,
        bool isModifiable,
        bool isTM,
        int storageKind,
        int areaOrScriptIndex,
        int subIndex,
        int byteOffset)
    {
        Index = index;
        Category = category;
        OriginalItemId = originalItemId;
        CurrentItemId = originalItemId;
        IsModifiable = isModifiable;
        IsTM = isTM;
        StorageKind = storageKind;
        AreaOrScriptIndex = areaOrScriptIndex;
        SubIndex = subIndex;
        ByteOffset = byteOffset;
    }
}

/// <summary>
/// Loads, randomizes, and saves field/hidden items (and ORAS mega stones / Gen 7 berry piles)
/// following the UPR FVX placement and item filtering rules.
/// </summary>
public sealed class FieldItemHandler
{
    private const int KindXYNormal = 1;
    private const int KindXYHidden = 2;
    private const int KindORASNormal = 3;
    private const int KindORASHiddenCode = 4;
    private const int KindORASMegaStone = 5;
    private const int KindGen7Field = 6;
    private const int KindGen7Berry = 7;

    private const int XYFieldScript = 17;
    private const int XYFieldOffset = 0xB04;
    private const int XYHiddenScript = 26;
    private const int XYHiddenOffset = 0xB18;

    private const int ORASFieldScript = 39;
    private const int ORASFieldOffset = 0xB64;
    private const int ORASHiddenCount = 170;
    private const int ORASMegaScript = 57;
    private const int ORASMegaOffset = 0xABA;
    private const int ORASMegaStride = 0x20;
    private const int ORASMegaCount = 27;

    private static readonly byte[] ORASHiddenPrefix =
    [
        0xA1, 0x00, 0xA2, 0x00, 0xA3, 0x00, 0xA4, 0x00, 0xA5, 0x00,
        0x14, 0x00, 0x01, 0x00, 0x53, 0x00, 0x4A, 0x00, 0x84, 0x00, 0x09, 0x00,
    ];

    private readonly GameConfig config;
    private readonly string exeFSPath;
    private readonly string[] itemNames;
    private readonly HashSet<int> bannedItems;
    private readonly HashSet<int> badItems;
    private readonly HashSet<int> megaStones;
    private readonly int[] requiredFieldTMs;

    private GARCFile scriptsGarc;
    private LazyGARCFile encGarc;
    private string codeBinPath;
    private int hiddenCodeOffset = -1;

    public bool HasHiddenItemsCodeBin { get; private set; }
    public string CodeBinStatusMessage { get; private set; } = string.Empty;

    public string GameKey => config.XY ? "XY" : config.ORAS ? "ORAS" : config.SM ? "SM" : "USUM";

    public bool IsSupported => config.Version is GameVersion.XY or GameVersion.ORAS or GameVersion.SM or GameVersion.SN or GameVersion.MN or GameVersion.USUM or GameVersion.US or GameVersion.UM;

    public FieldItemHandler(GameConfig config, string exeFSPath)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        this.exeFSPath = exeFSPath;
        itemNames = config.GetText(TextName.ItemNames);
        bannedItems = BuildBannedItems(config);
        badItems = BuildBadItems(config);
        megaStones = BuildMegaStones();
        requiredFieldTMs = BuildRequiredFieldTMs(config);
    }

    public List<FieldItemSlot> Load()
    {
        if (!IsSupported)
            throw new NotSupportedException($"Field items randomization is not supported for version {config.Version}.");

        var slots = new List<FieldItemSlot>();
        HasHiddenItemsCodeBin = false;
        CodeBinStatusMessage = string.Empty;

        if (config.XY)
        {
            scriptsGarc = config.GetGARCData("scripts");
            LoadAMXTable(slots, scriptsGarc.GetFile(XYFieldScript), XYFieldOffset, 12, "Field Item", KindXYNormal, XYFieldScript);
            LoadAMXTable(slots, scriptsGarc.GetFile(XYHiddenScript), XYHiddenOffset, 12, "Hidden Item", KindXYHidden, XYHiddenScript);
        }
        else if (config.ORAS)
        {
            scriptsGarc = config.GetGARCData("scripts");
            LoadAMXTable(slots, scriptsGarc.GetFile(ORASFieldScript), ORASFieldOffset, 12, "Field Item", KindORASNormal, ORASFieldScript);
            LoadORASHiddenFromCodeBin(slots);
            LoadORASMegaStones(slots, scriptsGarc.GetFile(ORASMegaScript));
        }
        else if (config.Generation == 7)
        {
            encGarc = config.GetlzGARCData("encdata");
            LoadGen7FieldItems(slots);
        }

        return slots;
    }

    public List<(ushort Id, string Name)> GetValidNonTMItems()
    {
        var list = new List<(ushort Id, string Name)>();
        int maxId = Math.Min(config.Info.MaxItemID, itemNames.Length - 1);
        for (int id = 1; id <= maxId; id++)
        {
            if (!IsItemAllowed(id) || IsTM(id))
                continue;
            list.Add(((ushort)id, itemNames[id]));
        }
        list.Sort((a, b) =>
        {
            int cmp = StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name);
            return cmp != 0 ? cmp : a.Id.CompareTo(b.Id);
        });
        return list;
    }

    public HashSet<int> GetDefaultBadItems()
    {
        var valid = new HashSet<int>(GetValidNonTMItems().Select(x => (int)x.Id));
        valid.IntersectWith(badItems);
        return valid;
    }

    public static IReadOnlyList<(string Label, int[] ItemIds)> GetQuickToggleGroups() =>
    [
        ("X Items (X Attack, Dire Hit, Guard Spec., etc.)", [55, 56, 57, 58, 59, 60, 61, 62]),
        ("Revives && Max Heals (Revive, Max Revive, Sacred Ash, Full Restore, Max Potion)", [23, 24, 28, 29, 37, 44]),
        ("Master Ball && Rare Candy", [1, 50]),
        ("All Mega Stones", [.. Enumerable.Range(656, 30), .. Enumerable.Range(752, 13), .. Enumerable.Range(767, 4)]),
        ("Money / Sellable Items (Nugget, Pearl, Mushroom, Star Piece, Relic, etc.)", [86, 87, 88, 89, 90, 91, 92, 106, 571, 580, 581, 582, 583, 584, 585, 586, 587, 588, 589, 590]),
    ];

    public void Randomize(
        List<FieldItemSlot> slots,
        FieldItemMode mode,
        bool banBadItems,
        bool uniqueMegaStones,
        bool leaveTMsUnchanged = false,
        ISet<int> customExcludedItems = null,
        Random rng = null)
    {
        rng ??= Util.Rand;

        var modifiable = slots.Where(s => s.IsModifiable).ToList();
        var tmSlots = modifiable.Where(s => s.IsTM).ToList();
        var nonTmSlots = modifiable.Where(s => !s.IsTM).ToList();

        if (leaveTMsUnchanged)
        {
            foreach (var slot in tmSlots)
                slot.CurrentItemId = slot.OriginalItemId;
        }
        else if (mode == FieldItemMode.Shuffle)
        {
            ShuffleSlotList(tmSlots, rng);
        }
        else
        {
            RandomizeTMSlots(tmSlots, rng);
        }

        if (mode == FieldItemMode.Shuffle)
        {
            ShuffleSlotList(nonTmSlots, rng);
        }
        else
        {
            RandomizeNonTMSlots(nonTmSlots, mode == FieldItemMode.RandomEven, banBadItems, uniqueMegaStones, customExcludedItems, rng);
        }

        // In ORAS, duplicate entries exist in the sparkling Mega Stone table; keep duplicates mapped identically.
        if (config.ORAS)
        {
            var megaStoneMap = new Dictionary<ushort, ushort>();
            foreach (var slot in slots.Where(s => s.StorageKind == KindORASMegaStone && s.IsModifiable))
            {
                if (megaStoneMap.TryGetValue(slot.OriginalItemId, out ushort existing))
                    slot.CurrentItemId = existing;
                else
                    megaStoneMap[slot.OriginalItemId] = slot.CurrentItemId;
            }
        }
    }

    public void Save(List<FieldItemSlot> slots)
    {
        if (config.XY)
        {
            byte[][] files = scriptsGarc.Files;
            files[XYFieldScript] = WriteAMXSlots(files[XYFieldScript], slots.Where(s => s.StorageKind == KindXYNormal));
            files[XYHiddenScript] = WriteAMXSlots(files[XYHiddenScript], slots.Where(s => s.StorageKind == KindXYHidden));
            scriptsGarc.Files = files;
            scriptsGarc.Save();
        }
        else if (config.ORAS)
        {
            byte[][] files = scriptsGarc.Files;
            files[ORASFieldScript] = WriteAMXSlots(files[ORASFieldScript], slots.Where(s => s.StorageKind == KindORASNormal));
            files[ORASMegaScript] = WriteAMXSlots(files[ORASMegaScript], slots.Where(s => s.StorageKind == KindORASMegaStone));
            scriptsGarc.Files = files;
            scriptsGarc.Save();

            if (HasHiddenItemsCodeBin && codeBinPath != null && hiddenCodeOffset >= 0)
            {
                byte[] code = File.ReadAllBytes(codeBinPath);
                foreach (var slot in slots.Where(s => s.StorageKind == KindORASHiddenCode))
                {
                    if (!slot.IsModifiable)
                        continue;
                    BitConverter.GetBytes(slot.CurrentItemId).CopyTo(code, slot.ByteOffset);
                }
                File.WriteAllBytes(codeBinPath, code);
            }
        }
        else if (config.Generation == 7)
        {
            var gen7Grouped = slots
                .Where(s => s.StorageKind is KindGen7Field or KindGen7Berry && s.IsModifiable)
                .GroupBy(s => s.AreaOrScriptIndex);

            foreach (var areaGroup in gen7Grouped)
            {
                int areaIdx = areaGroup.Key;
                byte[][] ed = Mini.UnpackMini(encGarc[areaIdx * 11], "ED");
                if (ed == null || ed.Length <= 11)
                    continue;

                byte[][] ei = Mini.UnpackMini(ed[10], "EI");
                byte[][] eb = Mini.UnpackMini(ed[11], "EB");

                bool modifiedEI = false;
                bool modifiedEB = false;

                foreach (var slot in areaGroup)
                {
                    if (slot.StorageKind == KindGen7Field && ei != null)
                    {
                        BitConverter.GetBytes(slot.CurrentItemId).CopyTo(ei[slot.SubIndex], slot.ByteOffset);
                        modifiedEI = true;
                    }
                    else if (slot.StorageKind == KindGen7Berry && eb != null)
                    {
                        BitConverter.GetBytes(slot.CurrentItemId).CopyTo(eb[slot.SubIndex], slot.ByteOffset);
                        modifiedEB = true;
                    }
                }

                if (modifiedEI && ei != null)
                    ed[10] = Mini.PackMini(ei, "EI");
                if (modifiedEB && eb != null)
                    ed[11] = Mini.PackMini(eb, "EB");

                encGarc[areaIdx * 11] = Mini.PackMini(ed, "ED");
            }

            encGarc.Save();
        }
    }

    private void LoadAMXTable(List<FieldItemSlot> slots, byte[] scriptBytes, int startOffset, int stride, string category, int kind, int scriptIdx)
    {
        var amx = new AMXScript(scriptBytes);
        byte[] data = amx.DecData;
        for (int offset = startOffset; offset + 1 < data.Length; offset += stride)
        {
            ushort itemId = BitConverter.ToUInt16(data, offset);
            AddSlot(slots, category, itemId, kind, scriptIdx, 0, offset);
        }
    }

    private void LoadORASMegaStones(List<FieldItemSlot> slots, byte[] scriptBytes)
    {
        var amx = new AMXScript(scriptBytes);
        byte[] data = amx.DecData;
        for (int i = 0; i < ORASMegaCount; i++)
        {
            int offset = ORASMegaOffset + (i * ORASMegaStride);
            if (offset + 1 >= data.Length)
                break;
            ushort itemId = BitConverter.ToUInt16(data, offset);
            AddSlot(slots, "Mega Stone", itemId, KindORASMegaStone, ORASMegaScript, i, offset);
        }
    }

    private void LoadORASHiddenFromCodeBin(List<FieldItemSlot> slots)
    {
        codeBinPath = FindCodeBin(exeFSPath);
        if (codeBinPath == null)
        {
            CodeBinStatusMessage = "ExeFS code.bin not found; ORAS hidden items skipped.";
            return;
        }

        byte[] code = File.ReadAllBytes(codeBinPath);
        if (code.Length % 0x200 != 0)
        {
            CodeBinStatusMessage = "code.bin is compressed; decompress it first to randomize ORAS hidden items.";
            return;
        }

        int idx = Util.IndexOfBytes(code, ORASHiddenPrefix, 0, code.Length);
        if (idx < 0)
        {
            CodeBinStatusMessage = "Hidden items table not found in code.bin.";
            return;
        }

        hiddenCodeOffset = idx + ORASHiddenPrefix.Length;
        for (int i = 0; i < ORASHiddenCount; i++)
        {
            int itemOffset = hiddenCodeOffset + (i * 0xE) + 2;
            if (itemOffset + 1 >= code.Length)
                break;
            ushort itemId = BitConverter.ToUInt16(code, itemOffset);
            AddSlot(slots, "Hidden Item", itemId, KindORASHiddenCode, 0, i, itemOffset);
        }
        HasHiddenItemsCodeBin = true;
    }

    private void LoadGen7FieldItems(List<FieldItemSlot> slots)
    {
        int numberOfAreas = encGarc.FileCount / 11;
        for (int area = 0; area < numberOfAreas; area++)
        {
            byte[][] ed = Mini.UnpackMini(encGarc[area * 11], "ED");
            if (ed == null || ed.Length <= 11)
                continue;

            byte[][] ei = Mini.UnpackMini(ed[10], "EI");
            if (ei != null)
            {
                for (int sub = 0; sub < ei.Length; sub++)
                {
                    byte[] itemData = ei[sub];
                    if (itemData.Length == 0)
                        continue;

                    int itemCount = itemData[0];
                    for (int j = 0; j < itemCount; j++)
                    {
                        int offset = (j * 64) + 52;
                        if (offset + 1 >= itemData.Length)
                            break;
                        ushort itemId = BitConverter.ToUInt16(itemData, offset);
                        AddSlot(slots, "Field/Hidden Item", itemId, KindGen7Field, area, sub, offset);
                    }
                }
            }

            byte[][] eb = Mini.UnpackMini(ed[11], "EB");
            if (eb != null)
            {
                for (int sub = 0; sub < eb.Length; sub++)
                {
                    byte[] pileData = eb[sub];
                    if (pileData.Length == 0)
                        continue;

                    int pileCount = pileData[0];
                    for (int j = 0; j < pileCount; j++)
                    {
                        for (int k = 0; k < 7; k++)
                        {
                            int offset = 4 + (j * 68) + 54 + (k * 2);
                            if (offset + 1 >= pileData.Length)
                                break;
                            ushort itemId = BitConverter.ToUInt16(pileData, offset);
                            AddSlot(slots, "Berry Pile", itemId, KindGen7Berry, area, sub, offset);
                        }
                    }
                }
            }
        }
    }

    private void AddSlot(List<FieldItemSlot> slots, string category, ushort itemId, int kind, int areaOrScript, int subIndex, int byteOffset)
    {
        bool modifiable = IsItemAllowed(itemId);
        bool isTm = IsTM(itemId);
        slots.Add(new FieldItemSlot(slots.Count, category, itemId, modifiable, isTm, kind, areaOrScript, subIndex, byteOffset));
    }

    private static byte[] WriteAMXSlots(byte[] scriptBytes, IEnumerable<FieldItemSlot> slots)
    {
        var amx = new AMXScript(scriptBytes);
        byte[] data = amx.DecData;
        foreach (var slot in slots)
        {
            if (!slot.IsModifiable)
                continue;
            BitConverter.GetBytes(slot.CurrentItemId).CopyTo(data, slot.ByteOffset);
        }
        return amx.ToBytes();
    }

    private static void ShuffleSlotList(List<FieldItemSlot> slots, Random rng)
    {
        var values = slots.Select(s => s.CurrentItemId).ToArray();
        ShuffleArray(values, rng);
        for (int i = 0; i < slots.Count; i++)
            slots[i].CurrentItemId = values[i];
    }

    private void RandomizeTMSlots(List<FieldItemSlot> tmSlots, Random rng)
    {
        if (tmSlots.Count == 0)
            return;

        var allTMs = GetAllTMItemIds();
        int needed = tmSlots.Count;

        var newTMs = new HashSet<ushort>();
        foreach (int req in requiredFieldTMs)
        {
            if (newTMs.Count >= needed)
                break;
            newTMs.Add((ushort)req);
        }

        while (newTMs.Count < needed && newTMs.Count < allTMs.Count)
            newTMs.Add(allTMs[rng.Next(allTMs.Count)]);

        var tmList = newTMs.ToList();
        while (tmList.Count < needed)
            tmList.Add(allTMs[rng.Next(allTMs.Count)]);

        var arr = tmList.ToArray();
        ShuffleArray(arr, rng);
        for (int i = 0; i < tmSlots.Count; i++)
            tmSlots[i].CurrentItemId = arr[i];
    }

    private void RandomizeNonTMSlots(List<FieldItemSlot> nonTmSlots, bool evenItems, bool banBadItems, bool uniqueMegaStones, ISet<int> customExcludedItems, Random rng)
    {
        if (nonTmSlots.Count == 0)
            return;

        ISet<int> excludedSet = customExcludedItems ?? badItems;
        var possible = new List<ushort>();
        int maxId = Math.Min(config.Info.MaxItemID, itemNames.Length - 1);
        for (int id = 1; id <= maxId; id++)
        {
            if (!IsItemAllowed(id) || IsTM(id))
                continue;
            if (banBadItems && excludedSet.Contains(id))
                continue;
            possible.Add((ushort)id);
        }

        if (possible.Count == 0)
            throw new InvalidOperationException("All non-TM items are excluded. Allow at least one item before randomizing.");

        var remaining = new Stack<ushort>();
        foreach (var slot in nonTmSlots)
        {
            ushort chosen;
            if (evenItems)
            {
                if (remaining.Count == 0)
                {
                    var batch = possible.ToArray();
                    ShuffleArray(batch, rng);
                    foreach (ushort item in batch)
                        remaining.Push(item);
                }
                chosen = remaining.Pop();
            }
            else
            {
                chosen = possible[rng.Next(possible.Count)];
            }

            slot.CurrentItemId = chosen;
            if (uniqueMegaStones && megaStones.Contains(chosen) && possible.Count > 1)
                possible.Remove(chosen);
        }
    }

    private static void ShuffleArray<T>(T[] arr, Random rng)
    {
        for (int i = arr.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
    }

    private static string FindCodeBin(string exeFSPath)
    {
        if (string.IsNullOrEmpty(exeFSPath) || !Directory.Exists(exeFSPath))
            return null;

        foreach (string file in Directory.GetFiles(exeFSPath))
        {
            string name = Path.GetFileName(file);
            if (name.Equals(".code.bin", StringComparison.OrdinalIgnoreCase) || name.Equals("code.bin", StringComparison.OrdinalIgnoreCase))
                return file;
        }
        return null;
    }

    public bool IsItemAllowed(int id)
    {
        if (id <= 0 || id > config.Info.MaxItemID || id >= itemNames.Length)
            return false;
        if (string.IsNullOrWhiteSpace(itemNames[id]))
            return false;
        return !bannedItems.Contains(id);
    }

    public static bool IsTM(int id) =>
        (id >= 328 && id <= 419) || (id >= 618 && id <= 620) || (id >= 690 && id <= 694);

    private static List<ushort> GetAllTMItemIds()
    {
        var list = new List<ushort>(100);
        for (int tm = 1; tm <= 100; tm++)
            list.Add((ushort)TmNumberToItemId(tm));
        return list;
    }

    private static int TmNumberToItemId(int tm) => tm switch
    {
        >= 1 and <= 92 => 327 + tm,
        >= 93 and <= 95 => 618 + (tm - 93),
        >= 96 and <= 100 => 690 + (tm - 96),
        _ => throw new ArgumentOutOfRangeException(nameof(tm)),
    };

    private static void AddRange(HashSet<int> set, int start, int end)
    {
        for (int i = start; i <= end; i++)
            set.Add(i);
    }

    private static HashSet<int> BuildMegaStones()
    {
        var set = new HashSet<int>();
        AddRange(set, 656, 685); // XY Mega Stones
        AddRange(set, 752, 764); // ORAS Mega Stones part 1
        AddRange(set, 767, 770); // ORAS Mega Stones part 2
        return set;
    }

    private static HashSet<int> BuildBannedItems(GameConfig config)
    {
        var set = new HashSet<int>();
        // Base XY banned items
        AddRange(set, 428, 503); // explorerKit..tidalBell
        AddRange(set, 505, 536); // dataCard01..enigmaStone
        AddRange(set, 621, 638); // xtransceiverMale..revealGlass
        set.UnionWith([216, 574, 578, 579, 616, 617]); // expShare, libertyPass, propCase, dragonSkull, lightStone, darkStone
        AddRange(set, 113, 115); // tea..autograph
        AddRange(set, 120, 133); // unused120..unused133
        AddRange(set, 420, 427); // hm01..hm08
        AddRange(set, 592, 615); // direHit2..direHit3
        AddRange(set, 641, 643); // holoCasterMale..rollerSkates
        AddRange(set, 695, 698); // powerPlantPass..commonStone
        AddRange(set, 700, 703); // elevatorKey..adventureGuide
        AddRange(set, 705, 707); // lensCase..travelTrunk
        AddRange(set, 712, 714); // lookerTicket..holoCasterFemale
        set.UnionWith([651, 689, 716, 717]); // pokeFlute, sprinklotad, megaCharm, megaGlove

        if (config.XY)
            return set;

        // ORAS+ additions
        AddRange(set, 718, 751); // machBike..meteoriteSecondForm
        AddRange(set, 765, 766); // prisonBottle..megaCuff
        AddRange(set, 771, 775); // meteoriteThirdForm..eonFlute

        if (config.ORAS)
            return set;

        // SM+ additions
        AddRange(set, 776, 794); // normaliumZHeld..pikaniumZHeld
        AddRange(set, 798, 836); // decidiumZHeld..pikashuniumZBag
        set.UnionWith([797, 845, 847, 850, 857, 858, 860]); // zRing, sparklingStone, zygardeCube, ridePager, sunFlute, moonFlute, enigmaticCard
        AddRange(set, 841, 843); // forageBag..professorsMask
        set.UnionWith([848, 859]);
        AddRange(set, 837, 840);
        AddRange(set, 861, 878); // silverRazzBerry..liftKey
        AddRange(set, 885, 903); // stretchySpring..pewterCrunchies

        if (config.SM)
            return set;

        // USUM additions
        AddRange(set, 921, 932); // solganiumZBag..kommoniumZBag
        AddRange(set, 933, 948); // zPowerRing..leftPokeBall
        AddRange(set, 949, 959); // rotoHatch..rotoCatch
        return set;
    }

    private static HashSet<int> BuildBadItems(GameConfig config)
    {
        var set = new HashSet<int> { 111, 112, 135, 136, 225, 236, 155, 274, 575, 699, 704, 571 };
        AddRange(set, 95, 98);   // mulch
        AddRange(set, 137, 148); // mails
        AddRange(set, 159, 183); // berries
        AddRange(set, 256, 259); // pokemon-specific
        AddRange(set, 260, 264); // contest scarves
        AddRange(set, 584, 590); // relic items
        AddRange(set, 652, 655); // more mulch

        if (config.XY)
        {
            AddRange(set, 70, 75); // shoal items + shards
            return set;
        }

        if (config.ORAS)
            return set;

        // Gen 7 additions
        set.Add(844); // festivalTicket
        AddRange(set, 656, 685); // XY Mega Stones
        AddRange(set, 752, 770); // ORAS Mega Stones
        AddRange(set, 904, 920); // Memories
        set.UnionWith([70, 71]); // shoalSalt, shoalShell
        AddRange(set, 65, 69); // Flutes
        return set;
    }

    private static int[] BuildRequiredFieldTMs(GameConfig config)
    {
        int[] tmNumbers;
        if (config.XY)
            tmNumbers = [1, 9, 40, 19, 65, 73, 69, 74, 81, 57, 61, 97, 95, 71, 79, 30, 31, 36, 53, 29, 22, 3, 2, 80, 26];
        else if (config.ORAS)
            tmNumbers = [37, 32, 62, 11, 86, 29, 59, 43, 53, 69, 6, 2, 13, 18, 22, 61, 30, 97, 7, 90, 26, 55, 34, 35, 64, 65, 66, 74, 79, 80, 81, 84, 89, 91, 93, 95];
        else if (config.SM)
            tmNumbers = [2, 3, 5, 6, 13, 24, 26, 28, 30, 31, 35, 36, 39, 41, 46, 49, 50, 53, 55, 57, 59, 61, 62, 64, 72, 73, 74, 79, 80, 81, 83, 84, 85, 86, 88, 91, 93, 97, 99, 100];
        else
            tmNumbers = [2, 3, 5, 6, 13, 23, 24, 26, 28, 30, 31, 32, 35, 36, 39, 41, 46, 49, 50, 53, 55, 57, 59, 61, 62, 64, 72, 73, 74, 79, 80, 81, 83, 84, 85, 86, 88, 91, 93, 97, 99, 100];

        return tmNumbers.Select(TmNumberToItemId).ToArray();
    }
}
