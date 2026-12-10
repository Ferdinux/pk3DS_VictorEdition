using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using pk3DS.Core.CTR;
using pk3DS.Core.Structures;

namespace pk3DS.Core.Randomizers;

public enum BinaryPatchKind
{
    FastestText,
    NationalDexAtStart,
    RetainAltFormes,
    GuaranteedCatch,
    WildMiniorCore,
}

public sealed record BinaryPatchStatus(
    BinaryPatchKind Kind,
    string Name,
    string Description,
    bool IsSupported,
    bool TouchesCRO,
    bool IsApplied,
    bool CanRevert,
    string Detail);

/// <summary>
/// Manages 3DS binary patches (Apply, Detect, Revert) for XY, ORAS, SM, and USUM.
/// Original bytes are persisted to a backup JSON outside the ROM folder so patches can be safely reverted.
/// </summary>
public sealed class BinaryPatchManager
{
    private sealed record PatchRegion(
        string Key,
        bool InBattleCro,
        byte[] SearchAnchor,
        int AnchorStartOffset,
        int RelativeTargetOffset,
        byte[] PatchedBytes,
        byte[] FallbackOriginalBytes,
        int AlternateAnchorRelativeOffset = int.MinValue);

    private readonly GameConfig config;
    private readonly string romFSPath;
    private readonly string exeFSPath;
    private readonly string backupFilePath;

    private string codeBinPath;
    private string battleCroPath;
    private byte[] codeData;
    private byte[] battleCroData;

    public string GameKey => config.XY ? "XY" : config.ORAS ? "ORAS" : config.USUM ? "USUM" : "SM";

    public BinaryPatchManager(GameConfig config, string romFSPath, string exeFSPath, string backupDirectory)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        this.romFSPath = romFSPath;
        this.exeFSPath = exeFSPath;

        string dir = string.IsNullOrEmpty(backupDirectory) ? Path.GetTempPath() : backupDirectory;
        Directory.CreateDirectory(dir);
        string romHash = ComputeShortHash(romFSPath ?? exeFSPath ?? GameKey);
        backupFilePath = Path.Combine(dir, $"patch_backup_{GameKey}_{romHash}.json");

        LoadBinaries();
    }

    private static string ComputeShortHash(string input)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(input.ToLowerInvariant()));
        return Convert.ToHexString(hash[..4]);
    }

    private void LoadBinaries()
    {
        if (!string.IsNullOrEmpty(exeFSPath))
        {
            string candidate = ExeFS.FindCodeBin(exeFSPath);
            if (candidate != null && File.Exists(candidate))
            {
                byte[] bytes = File.ReadAllBytes(candidate);
                if (bytes.Length % 0x200 == 0)
                {
                    codeBinPath = candidate;
                    codeData = bytes;
                }
            }
        }

        if (!string.IsNullOrEmpty(romFSPath))
        {
            string croName = config.Generation == 6 ? "DllBattle.cro" : "Battle.cro";
            string candidate = Path.Combine(romFSPath, croName);
            if (File.Exists(candidate))
            {
                battleCroPath = candidate;
                battleCroData = File.ReadAllBytes(candidate);
            }
        }
    }

    public List<BinaryPatchStatus> GetStatuses()
    {
        var backups = LoadBackupMap();
        var list = new List<BinaryPatchStatus>(5);

        foreach (BinaryPatchKind kind in Enum.GetValues<BinaryPatchKind>())
            list.Add(EvaluatePatch(kind, backups));

        return list;
    }

    public bool AnyPatchTouchesCRO(IEnumerable<BinaryPatchKind> kinds)
    {
        var statuses = GetStatuses().ToDictionary(s => s.Kind);
        return kinds.Any(k => statuses.TryGetValue(k, out var s) && s.IsSupported && s.TouchesCRO);
    }

    public (int Applied, int Reverted) ApplyDesiredStates(IReadOnlyDictionary<BinaryPatchKind, bool> desiredStates)
    {
        LoadBinaries();
        var backups = LoadBackupMap();
        bool codeDirty = false;
        bool croDirty = false;
        int applied = 0;
        int reverted = 0;

        foreach (var (kind, wantApplied) in desiredStates)
        {
            var status = EvaluatePatch(kind, backups);
            if (!status.IsSupported)
                continue;

            if (wantApplied && !status.IsApplied)
            {
                if (ApplySingle(kind, backups, ref codeDirty, ref croDirty))
                    applied++;
            }
            else if (!wantApplied && status.IsApplied && status.CanRevert)
            {
                if (RevertSingle(kind, backups, ref codeDirty, ref croDirty))
                    reverted++;
            }
        }

        SaveBackupMap(backups);
        if (codeDirty && codeData != null && codeBinPath != null)
            File.WriteAllBytes(codeBinPath, codeData);
        if (croDirty && battleCroData != null && battleCroPath != null)
            File.WriteAllBytes(battleCroPath, battleCroData);

        return (applied, reverted);
    }

    private BinaryPatchStatus EvaluatePatch(BinaryPatchKind kind, Dictionary<string, string> backups)
    {
        var (name, desc, supported, touchesCro) = GetPatchMetadata(kind);
        if (!supported)
            return new BinaryPatchStatus(kind, name, desc, false, touchesCro, false, false, "Not available for this game.");

        var regions = GetRegions(kind);
        if (regions.Count == 0)
            return new BinaryPatchStatus(kind, name, desc, false, touchesCro, false, false, "Unavailable.");

        int matchedApplied = 0;
        int matchedVanilla = 0;
        bool canRevert = true;

        foreach (var r in regions)
        {
            byte[] buf = r.InBattleCro ? battleCroData : codeData;
            if (buf == null)
                return new BinaryPatchStatus(kind, name, desc, false, touchesCro, false, false, r.InBattleCro ? "Battle CRO missing." : "Decompressed code.bin missing.");

            if (!TryLocateRegion(buf, r, out int targetOffset))
                return new BinaryPatchStatus(kind, name, desc, false, touchesCro, false, false, "Signature not found in this ROM.");

            if (BytesMatch(buf, targetOffset, r.PatchedBytes))
                matchedApplied++;
            else
                matchedVanilla++;

            if (!backups.ContainsKey(r.Key) && r.FallbackOriginalBytes == null)
                canRevert = false;
        }

        bool isApplied = matchedApplied == regions.Count;
        string detail = isApplied ? "Applied" : matchedVanilla == regions.Count ? "Not Applied" : "Partially Applied";
        return new BinaryPatchStatus(kind, name, desc, true, touchesCro, isApplied, canRevert, detail);
    }

    private bool ApplySingle(BinaryPatchKind kind, Dictionary<string, string> backups, ref bool codeDirty, ref bool croDirty)
    {
        var regions = GetRegions(kind);
        var resolved = new List<(PatchRegion Region, int TargetOffset)>(regions.Count);

        foreach (var r in regions)
        {
            byte[] buf = r.InBattleCro ? battleCroData : codeData;
            if (buf == null || !TryLocateRegion(buf, r, out int targetOffset))
                return false;
            resolved.Add((r, targetOffset));
        }

        foreach (var (r, targetOffset) in resolved)
        {
            byte[] buf = r.InBattleCro ? battleCroData : codeData;
            if (!BytesMatch(buf, targetOffset, r.PatchedBytes))
            {
                if (!backups.ContainsKey(r.Key))
                {
                    byte[] orig = new byte[r.PatchedBytes.Length];
                    Array.Copy(buf, targetOffset, orig, 0, orig.Length);
                    backups[r.Key] = Convert.ToHexString(orig);
                }
                Array.Copy(r.PatchedBytes, 0, buf, targetOffset, r.PatchedBytes.Length);
                if (r.InBattleCro) croDirty = true;
                else codeDirty = true;
            }
        }

        return true;
    }

    private bool RevertSingle(BinaryPatchKind kind, Dictionary<string, string> backups, ref bool codeDirty, ref bool croDirty)
    {
        var regions = GetRegions(kind);
        var resolved = new List<(PatchRegion Region, int TargetOffset, byte[] OrigBytes)>(regions.Count);

        foreach (var r in regions)
        {
            byte[] buf = r.InBattleCro ? battleCroData : codeData;
            if (buf == null || !TryLocateRegion(buf, r, out int targetOffset))
                return false;

            byte[] orig = null;
            if (backups.TryGetValue(r.Key, out string hex))
                orig = Convert.FromHexString(hex);
            else if (r.FallbackOriginalBytes != null)
                orig = r.FallbackOriginalBytes;

            if (orig == null || orig.Length != r.PatchedBytes.Length)
                return false;

            resolved.Add((r, targetOffset, orig));
        }

        foreach (var (r, targetOffset, orig) in resolved)
        {
            byte[] buf = r.InBattleCro ? battleCroData : codeData;
            Array.Copy(orig, 0, buf, targetOffset, orig.Length);
            if (r.InBattleCro) croDirty = true;
            else codeDirty = true;
        }

        return true;
    }

    private (string Name, string Description, bool Supported, bool TouchesCRO) GetPatchMetadata(BinaryPatchKind kind)
    {
        bool gen6 = config.Generation == 6;
        bool oras = config.ORAS;
        bool gen7 = config.Generation == 7;
        bool demo = config.Version is GameVersion.ORASDEMO or GameVersion.SMDEMO;
        if (demo)
            return (kind.ToString(), string.Empty, false, false);

        return kind switch
        {
            BinaryPatchKind.FastestText => (
                "Fastest Text",
                "Renders dialogue & battle text instantaneously instead of letter-by-letter.",
                gen6 || gen7,
                false),
            BinaryPatchKind.NationalDexAtStart => (
                "National Pokédex at Start (XY / ORAS)",
                "Unlocks full Pokédex registration from the start (and lets ORAS open Dex before catching Hoenn Pokémon).",
                gen6,
                false),
            BinaryPatchKind.RetainAltFormes => (
                "Retain Alt Formes / Permamegas",
                gen6 ? (oras ? "Prevents Megas & Primals from reverting on load or after battle." : "Prevents Megas from reverting when loading your save.")
                     : "Prevents Megas, Primals, Ash-Greninja, Zygarde-100%, Ultra Necrozma, Wishiwashi & Minior from reverting.",
                gen6 || gen7,
                oras || gen7),
            BinaryPatchKind.GuaranteedCatch => (
                "Guaranteed 100% Catch Rate",
                "Forces all Poké Balls to succeed 100% of the time (like Master Balls).",
                gen6 || gen7,
                true),
            BinaryPatchKind.WildMiniorCore => (
                "Wild Minior Core Spawn Patch (Gen 7)",
                "Allows Core-forme Minior slots in wild encounters instead of forcing Meteor forme.",
                gen7,
                false),
            _ => (kind.ToString(), string.Empty, false, false),
        };
    }

    private List<PatchRegion> GetRegions(BinaryPatchKind kind)
    {
        var list = new List<PatchRegion>();
        bool gen6 = config.Generation == 6;
        bool xy = config.XY;
        bool oras = config.ORAS;
        bool gen7 = config.Generation == 7;
        bool usum = config.USUM;

        switch (kind)
        {
            case BinaryPatchKind.FastestText when gen6:
                list.Add(new("G6_Fast0", false, Hex("1080BDE80000A0E31080BDE8F0412DE9"), 0, 16,
                    Hex("0340A0E3"), Hex("0140A0E1")));
                list.Add(new("G6_Fast1", false, Hex("485080E59C4040E24C50C0E5EC009FE5"), 0, 16,
                    Hex("0350A0E3"), Hex("0050D0E5")));
                break;

            case BinaryPatchKind.FastestText when gen7:
                list.Add(new("G7_Fast0", false, Hex("1080BDE80E000500F0412DE9"), 0, 12,
                    Hex("0340A0E3"), Hex("0140A0E1")));
                list.Add(new("G7_Fast1", false, Hex("34019FE50060A0E3"), 0, 8,
                    Hex("0350A0E3"), Hex("0050D0E5")));
                break;

            case BinaryPatchKind.NationalDexAtStart when gen6:
                list.Add(new("G6_NatDexFlag", false, Hex("010000E21080BDE8170F122F"), 0, -4,
                    Hex("0100A0E3"), Hex("080094E5")));
                if (xy)
                {
                    // After patching 12 bytes, match suffix 010055E3 at +12 from target!
                    list.Add(new("XY_GetDexFlag", false, Hex("000055E30100A0030A00000A010055E3"), 0, 0,
                        Hex("000000000100A0E30A0000EA"), Hex("000055E30100A0030A00000A"),
                        AlternateAnchorRelativeOffset: -12)); // handled cleanly via alt check below!
                }
                else if (oras)
                {
                    list.Add(new("ORAS_Hoenn31", false, Hex("170F122F1CC15800"), 0, 8 + 31,
                        [0xEA], [0x0A]));
                    list.Add(new("ORAS_Hoenn32", false, Hex("170F122F1CC15800"), 0, 8 + 32,
                        Hex("0700A0E1000050E30100A003F09FBDE8"),
                        Hex("0A0020A0E30210A0E10200A0E1FFCBF0EB")));
                    list.Add(new("ORAS_Hoenn208", false, Hex("170F122F1CC15800"), 0, 8 + 208,
                        Hex("D2FFFFEA"), Hex("0700A0E1")));
                }
                break;

            case BinaryPatchKind.RetainAltFormes when xy:
                list.Add(new("XY_SaveLoadRev", false, Hex("09EB000094E5141094E54A0B80E2"), 0, 14 + 0x10,
                    Hex("00000000"), Hex("20B009EB")));
                break;

            case BinaryPatchKind.RetainAltFormes when oras:
                list.Add(new("ORAS_SaveLoadRev", false, Hex("09EB000094E5141094E5120A80E2"), 0, 14 + 0x10,
                    Hex("00000000"), Hex("331E0AEB")));
                list.Add(new("ORAS_AfterBattleRev", true, Hex("E4FFFFEA0000000000000000"), 0, 12,
                    Hex("FFFF"), Hex("7E01")));
                break;

            case BinaryPatchKind.RetainAltFormes when gen7:
                if (usum)
                {
                    byte[] pref = Hex("00EB040094E50C1094E5030B80E2EE0F80E2");
                    list.Add(new("USUM_SaveLoadRev0", false, pref, 0, pref.Length + 8,
                        Hex("00000000"), Hex("C6FD00EB")));
                    list.Add(new("USUM_SaveLoadRev1", false, pref, 0, pref.Length + 16,
                        Hex("00000000"), Hex("A4FF00EB")));
                }
                else
                {
                    byte[] pref = Hex("00EB040094E50C1094E5F70E80E2");
                    list.Add(new("SM_SaveLoadRev", false, pref, 0, pref.Length + 8,
                        Hex("00000000"), null));
                }

                byte[] abPref = Hex("0055E10B00001A0010A0E30700A0E1");
                list.Add(new("G7_AfterBattle_Kyogre", true, abPref, 0, abPref.Length,
                    Hex("00000000"), usum ? Hex("1608FEEB") : null));
                list.Add(new("G7_AfterBattle_Groudon", true, abPref, 0, abPref.Length + 60,
                    Hex("00000000"), usum ? Hex("0708FEEB") : null));
                list.Add(new("G7_AfterBattle_Wishiwashi", true, abPref, 0, abPref.Length + 92,
                    Hex("00000000"), usum ? Hex("FF07FEEB") : null));
                // Minior check is also stubbed by UPR's patchFormeReversion at +148
                if (usum)
                {
                    list.Add(new("G7_AfterBattle_Minior", true, abPref, 0, abPref.Length + 148,
                        Hex("00000000"), null));
                }
                break;

            case BinaryPatchKind.GuaranteedCatch:
                // Anchor on the stable suffix 000050E30100A013 so target at -4 is locatable both before & after patching
                list.Add(new("GuarCatch", true, Hex("000050E30100A013"), 0, -4,
                    Hex("00000000"), Hex("050000BA")));
                break;

            case BinaryPatchKind.WildMiniorCore when gen7:
                list.Add(new("G7_WildMinior", false, Hex("032C42E2062052E2"), 0, 8,
                    Hex("00000000"), Hex("0800000A")));
                break;
        }

        return list;
    }

    private static bool TryLocateRegion(byte[] buf, PatchRegion r, out int targetOffset)
    {
        int start = r.InBattleCro ? 0 : Math.Min(0x80000, buf.Length);
        int pos = Util.IndexOfBytes(buf, r.SearchAnchor, start, 0);
        if (pos < 0 && start > 0)
            pos = Util.IndexOfBytes(buf, r.SearchAnchor, 0, 0);

        if (pos >= 0)
        {
            targetOffset = pos + r.RelativeTargetOffset;
            return targetOffset >= 0 && targetOffset + r.PatchedBytes.Length <= buf.Length;
        }

        // Special fallback for XY GetDexFlag when already patched
        if (r.Key == "XY_GetDexFlag")
        {
            byte[] patchedAnchor = Hex("000000000100A0E30A0000EA010055E3");
            pos = Util.IndexOfBytes(buf, patchedAnchor, 0, 0);
            if (pos >= 0)
            {
                targetOffset = pos;
                return targetOffset >= 0 && targetOffset + r.PatchedBytes.Length <= buf.Length;
            }
        }

        targetOffset = -1;
        return false;
    }

    private static bool BytesMatch(byte[] buf, int offset, byte[] pattern)
    {
        if (offset < 0 || offset + pattern.Length > buf.Length)
            return false;
        for (int i = 0; i < pattern.Length; i++)
        {
            if (buf[offset + i] != pattern[i])
                return false;
        }
        return true;
    }

    private Dictionary<string, string> LoadBackupMap()
    {
        try
        {
            if (File.Exists(backupFilePath))
            {
                string json = File.ReadAllText(backupFilePath, Encoding.UTF8);
                return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
            }
        }
        catch { }
        return [];
    }

    private void SaveBackupMap(Dictionary<string, string> backups)
    {
        if (backups.Count == 0)
            return;
        string json = JsonSerializer.Serialize(backups, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(backupFilePath, json, Encoding.UTF8);
    }

    private static byte[] Hex(string hex) => Convert.FromHexString(hex);
}

public static class ModernGenUpdater
{
    public static int UpdateBaseStats(GameConfig config, int targetGen)
    {
        ArgumentNullException.ThrowIfNull(config);
        int gameGen = config.Generation;
        if (gameGen is not (6 or 7) || targetGen <= gameGen)
            return 0;

        var table = config.Personal.Table;
        var modifiedSpecies = new HashSet<int>();

        void SetStat(int index, int statIdx, int value)
        {
            if (index <= 0 || index >= table.Length)
                return;
            var stats = table[index].Stats;
            if (stats[statIdx] != value)
            {
                stats[statIdx] = value;
                table[index].Stats = stats;
                modifiedSpecies.Add(index);
            }
        }

        if (targetGen >= 7 && gameGen < 7)
        {
            SetStat(24, 1, 95);   // Arbok Atk
            SetStat(51, 1, 100);  // Dugtrio Atk
            SetStat(83, 1, 90);   // Farfetch'd Atk
            SetStat(85, 3, 110);  // Dodrio Spe
            SetStat(101, 3, 150); // Electrode Spe
            SetStat(103, 5, 75);  // Exeggutor SpD
            SetStat(164, 4, 86);  // Noctowl SpA
            SetStat(168, 5, 70);  // Ariados SpD
            SetStat(211, 2, 85);  // Qwilfish Def
            SetStat(219, 0, 60);  // Magcargo HP
            SetStat(219, 4, 90);  // Magcargo SpA
            SetStat(222, 0, 65);  // Corsola HP
            SetStat(222, 2, 95);  // Corsola Def
            SetStat(222, 5, 95);  // Corsola SpD
            SetStat(226, 0, 85);  // Mantine HP
            SetStat(277, 4, 75);  // Swellow SpA
            SetStat(279, 4, 95);  // Pelipper SpA
            SetStat(284, 4, 100); // Masquerain SpA
            SetStat(284, 3, 80);  // Masquerain Spe
            SetStat(301, 3, 90);  // Delcatty Spe
            SetStat(313, 2, 75);  // Volbeat Def
            SetStat(313, 5, 85);  // Volbeat SpD
            SetStat(314, 2, 75);  // Illumise Def
            SetStat(314, 5, 85);  // Illumise SpD
            SetStat(337, 0, 90);  // Lunatone HP
            SetStat(338, 0, 90);  // Solrock HP
            SetStat(358, 0, 75);  // Chimecho HP
            SetStat(358, 2, 80);  // Chimecho Def
            SetStat(358, 5, 90);  // Chimecho SpD
            SetStat(527, 0, 65);  // Woobat HP
            SetStat(558, 1, 105); // Crustle Atk
            SetStat(614, 1, 130); // Beartic Atk
            SetStat(615, 0, 80);  // Cryogonal HP
            SetStat(615, 2, 50);  // Cryogonal Def

            int megaAlakazam = table[65].FormeIndex(65, 1);
            SetStat(megaAlakazam, 5, 105); // Mega Alakazam SpD
        }

        if (targetGen >= 8 && gameGen < 8)
        {
            SetStat(681, 2, 140); // Aegislash Shield Def
            SetStat(681, 5, 140); // Aegislash Shield SpD
            int aegislashBlade = table[681].FormeIndex(681, 1);
            SetStat(aegislashBlade, 1, 140); // Aegislash Blade Atk
            SetStat(aegislashBlade, 4, 140); // Aegislash Blade SpA
        }

        if (targetGen >= 9 && gameGen < 9)
        {
            SetStat(488, 2, 110); // Cresselia Def
            SetStat(488, 5, 120); // Cresselia SpD
        }

        if (modifiedSpecies.Count > 0)
        {
            byte[][] files = config.GARCPersonal.Files;
            for (int i = 0; i < table.Length && i < files.Length - 1; i++)
                files[i] = table[i].Write();
            for (int i = 0; i < files.Length - 1; i++)
                files[i].CopyTo(files[^1], i * files[i].Length);

            config.GARCPersonal.Files = files;
            config.GARCPersonal.Save();
            config.InitializePersonal();
        }

        return modifiedSpecies.Count;
    }

    public static int UpdateMoves(GameConfig config, int targetGen, bool keepRecoveryPP = true)
    {
        ArgumentNullException.ThrowIfNull(config);
        int gameGen = config.Generation;
        if (gameGen is not (6 or 7) || targetGen <= gameGen)
            return 0;

        var moves = config.Moves;
        var modifiedMoves = new HashSet<int>();

        void SetPower(int id, int val)
        {
            if (id < moves.Length && moves[id].Power != val) { moves[id].Power = val; modifiedMoves.Add(id); }
        }
        void SetPP(int id, int val)
        {
            if (id < moves.Length && moves[id].PP != val) { moves[id].PP = val; modifiedMoves.Add(id); }
        }
        void SetAcc(int id, int val)
        {
            if (id < moves.Length && moves[id].Accuracy != val) { moves[id].Accuracy = val; modifiedMoves.Add(id); }
        }
        void SetCat(int id, int val)
        {
            if (id < moves.Length && moves[id].Category != val) { moves[id].Category = val; modifiedMoves.Add(id); }
        }

        if (targetGen >= 7 && gameGen < 7)
        {
            SetPower(141, 80);  // Leech Life
            SetPP(141, 10);
            SetPower(33, 40);   // Tackle
            SetAcc(86, 90);     // Thunder Wave
            SetAcc(207, 85);    // Swagger
            SetAcc(464, 50);    // Dark Void
            SetPower(389, 70);  // Sucker Punch
            SetPower(565, 50);  // Fell Stinger
            SetPower(560, 100); // Flying Press
            SetPower(595, 75);  // Mystical Fire
            SetPower(570, 65);  // Parabolic Charge
            SetCat(594, 2);     // Water Shuriken -> Special
        }

        if (targetGen >= 8 && gameGen < 8)
        {
            SetPower(229, 50); // Rapid Spin
            if (gameGen == 7)
                SetPower(718, 120); // Multi-Attack
        }

        if (targetGen >= 9 && gameGen < 9)
        {
            SetPower(295, 95); // Luster Purge
            SetPower(296, 95); // Mist Ball

            if (!keepRecoveryPP)
            {
                SetPP(105, 5); // Recover
                SetPP(135, 5); // Soft-Boiled
                SetPP(156, 5); // Rest
                SetPP(208, 5); // Milk Drink
                SetPP(303, 5); // Slack Off
                SetPP(355, 5); // Roost
                if (gameGen >= 7)
                    SetPP(659, 5); // Shore Up
            }
        }

        if (modifiedMoves.Count > 0)
        {
            var g = config.GARCMoves;
            byte[][] packed = moves.Select(m => m.Write()).ToArray();
            g.Files = config.XY ? packed : [Mini.PackMini(packed, "WD")];
            g.Save();
            config.InitializeMoves();
        }

        return modifiedMoves.Count;
    }
}

public static class ShopEconomyPatcher
{
    private static readonly Dictionary<int, int> BalancedPricesGen6 = new()
    {
        [1] = 3000, [5] = 500, [30] = 400, [31] = 600, [32] = 700, [33] = 800,
        [34] = 400, [35] = 1100, [38] = 3000, [39] = 4500, [40] = 15000, [41] = 18000,
        [42] = 450, [44] = 10000, [50] = 10000, [53] = 24900, [54] = 450,
        [72] = 400, [73] = 400, [74] = 400, [75] = 400,
        [80] = 3000, [81] = 3000, [82] = 3000, [83] = 3000, [84] = 3000, [85] = 3000,
        [93] = 5000, [94] = 500, [99] = 5000, [100] = 5000, [101] = 5000, [102] = 5000,
        [103] = 8000, [104] = 5000, [105] = 5000, [107] = 3000, [108] = 3000, [109] = 3000,
        [110] = 3000, [134] = 150, [149] = 200, [150] = 250, [151] = 100, [152] = 250,
        [153] = 250, [154] = 3000, [155] = 50, [156] = 200, [157] = 500, [158] = 500,
        [159] = 100, [160] = 100, [161] = 100, [162] = 100, [163] = 100,
        [164] = 500, [165] = 500, [166] = 500, [167] = 500, [168] = 500, [169] = 500,
        [170] = 500, [171] = 500, [172] = 500, [173] = 500, [174] = 500, [175] = 500,
        [176] = 500, [177] = 500, [178] = 500, [179] = 500, [180] = 500, [181] = 500,
        [182] = 500, [183] = 500, [184] = 1000, [185] = 1000, [186] = 1000, [187] = 1000,
        [188] = 1000, [189] = 1000, [190] = 1000, [191] = 1000, [192] = 1000, [193] = 1000,
        [194] = 1000, [195] = 1000, [196] = 1000, [197] = 1000, [198] = 1000, [199] = 1000,
        [200] = 1000, [201] = 1000, [202] = 1000, [203] = 1000, [204] = 1000, [205] = 1000,
        [206] = 1000, [207] = 1000, [208] = 1000, [209] = 1000, [210] = 1000, [211] = 1000,
        [212] = 1000, [213] = 3000, [214] = 1000, [216] = 0, [217] = 4500, [218] = 1000,
        [219] = 1000, [220] = 10000, [221] = 5000, [222] = 2000, [223] = 15000, [224] = 1000,
        [226] = 3000, [227] = 3000, [230] = 3000, [231] = 10000, [232] = 5000, [233] = 3000,
        [234] = 10000, [235] = 3000, [237] = 2000, [238] = 2000, [239] = 2000, [240] = 2000,
        [241] = 2000, [242] = 2000, [243] = 2000, [244] = 2000, [245] = 2000, [246] = 2000,
        [247] = 2000, [248] = 2000, [249] = 2000, [250] = 2000, [251] = 2000, [252] = 3000,
        [253] = 6000, [254] = 2000, [255] = 3000, [265] = 1500, [266] = 2000, [267] = 2000,
        [268] = 6000, [269] = 1500, [270] = 10000, [271] = 1000, [272] = 1500, [273] = 1500,
        [275] = 2000, [276] = 1500, [277] = 3000, [278] = 1000, [279] = 1000, [280] = 1500,
        [281] = 5000, [286] = 1500, [287] = 10000, [288] = 1500, [295] = 500, [296] = 1500,
        [297] = 10000, [298] = 2000, [299] = 2000, [300] = 2000, [301] = 2000, [302] = 2000,
        [303] = 2000, [304] = 2000, [305] = 2000, [306] = 2000, [307] = 2000, [308] = 2000,
        [309] = 2000, [310] = 2000, [311] = 2000, [312] = 2000, [313] = 2000, [314] = 2000,
        [315] = 2000, [316] = 1000, [317] = 2000, [318] = 2000, [319] = 15000, [320] = 1000,
        [321] = 3000, [322] = 3000, [323] = 3000, [324] = 3000, [325] = 3000, [326] = 5000,
        [327] = 5000, [328] = 10000, [334] = 20000, [338] = 20000, [341] = 20000, [342] = 20000,
        [343] = 20000, [345] = 20000, [347] = 20000, [352] = 20000, [360] = 20000, [364] = 20000,
        [365] = 20000, [377] = 10000, [379] = 10000, [395] = 20000, [397] = 10000, [398] = 10000,
        [400] = 10000, [403] = 10000, [504] = 150, [537] = 3000, [538] = 10000, [539] = 1000,
        [540] = 6000, [541] = 1000, [542] = 1000, [543] = 1000, [544] = 2000, [545] = 1000,
        [546] = 1000, [547] = 1000, [548] = 1000, [549] = 1000, [550] = 1000, [551] = 1000,
        [552] = 1000, [553] = 1000, [554] = 1000, [555] = 1000, [556] = 1000, [557] = 1000,
        [558] = 1000, [559] = 1000, [560] = 1000, [561] = 1000, [562] = 1000, [563] = 1000,
        [564] = 1000, [572] = 5000, [573] = 5000, [576] = 1000, [586] = 0, [591] = 450,
        [618] = 10000, [639] = 2000, [640] = 6000, [644] = 2000, [645] = 5000, [646] = 3000,
        [647] = 3000, [650] = 3000, [656] = 10000, [657] = 10000, [658] = 10000, [659] = 10000,
        [660] = 10000, [661] = 10000, [662] = 20000, [663] = 20000, [664] = 10000, [665] = 5000,
        [666] = 10000, [667] = 10000, [668] = 5000, [669] = 20000, [670] = 10000, [671] = 10000,
        [672] = 10000, [673] = 10000, [674] = 5000, [675] = 5000, [676] = 10000, [677] = 5000,
        [678] = 10000, [679] = 10000, [680] = 10000, [681] = 3000, [682] = 5000, [683] = 20000,
        [684] = 20000, [685] = 20000, [686] = 1000, [687] = 1000, [688] = 1000, [708] = 450,
        [709] = 450, [710] = 5000, [711] = 5000, [715] = 1000, [752] = 10000, [753] = 10000,
        [754] = 3000, [755] = 5000, [756] = 10000, [757] = 5000, [758] = 20000, [759] = 5000,
        [760] = 5000, [761] = 10000, [762] = 5000, [763] = 5000, [764] = 20000, [767] = 5000,
        [768] = 5000, [769] = 20000, [770] = 3000,
    };

    private static readonly Dictionary<int, int> BalancedPricesGen7 = new()
    {
        [1] = 3000, [5] = 500, [12] = 200, [16] = 200, [38] = 3000, [39] = 4500,
        [40] = 15000, [41] = 18000, [44] = 5000, [53] = 25000, [93] = 5000,
        [112] = 10000, [116] = 1000, [117] = 1000, [118] = 1000, [119] = 1000,
        [134] = 150, [135] = 10000, [136] = 10000, [149] = 200, [150] = 250, [151] = 100,
        [152] = 250, [153] = 250, [154] = 3000, [155] = 50, [156] = 200, [157] = 500,
        [158] = 500, [159] = 100, [160] = 100, [161] = 100, [162] = 100, [163] = 100,
        [164] = 500, [165] = 500, [166] = 500, [167] = 500, [168] = 500, [169] = 500,
        [170] = 500, [171] = 500, [172] = 500, [173] = 500, [174] = 500, [175] = 500,
        [176] = 500, [177] = 500, [178] = 500, [179] = 500, [180] = 500, [181] = 500,
        [182] = 500, [183] = 500, [184] = 1000, [185] = 1000, [186] = 1000, [187] = 1000,
        [188] = 1000, [189] = 1000, [190] = 1000, [191] = 1000, [192] = 1000, [193] = 1000,
        [194] = 1000, [195] = 1000, [196] = 1000, [197] = 1000, [198] = 1000, [199] = 1000,
        [200] = 1000, [201] = 1000, [202] = 1000, [203] = 1000, [204] = 1000, [205] = 1000,
        [206] = 1000, [207] = 1000, [208] = 1000, [209] = 1000, [210] = 1000, [211] = 1000,
        [212] = 1000, [217] = 4500, [218] = 1000, [219] = 1000, [220] = 10000, [222] = 2000,
        [223] = 15000, [224] = 1000, [225] = 200, [226] = 3000, [227] = 3000, [230] = 3000,
        [232] = 5000, [233] = 3000, [234] = 10000, [235] = 3000, [237] = 2000, [238] = 2000,
        [239] = 2000, [240] = 2000, [241] = 2000, [242] = 2000, [243] = 2000, [244] = 2000,
        [245] = 2000, [246] = 2000, [247] = 2000, [248] = 2000, [249] = 2000, [250] = 2000,
        [251] = 2000, [252] = 3000, [253] = 6000, [255] = 3000, [265] = 1500, [266] = 2000,
        [267] = 2000, [268] = 6000, [269] = 1500, [270] = 10000, [271] = 1000, [272] = 1500,
        [273] = 1500, [275] = 2000, [276] = 1500, [277] = 3000, [278] = 1000, [279] = 1000,
        [280] = 1500, [281] = 5000, [282] = 200, [283] = 200, [284] = 200, [285] = 200,
        [286] = 1500, [287] = 10000, [288] = 1500, [295] = 500, [296] = 1500, [297] = 10000,
        [298] = 2000, [299] = 2000, [300] = 2000, [301] = 2000, [302] = 2000, [303] = 2000,
        [304] = 2000, [305] = 2000, [306] = 2000, [307] = 2000, [308] = 2000, [309] = 2000,
        [310] = 2000, [311] = 2000, [312] = 2000, [313] = 2000, [316] = 1000, [319] = 15000,
        [320] = 1000, [321] = 3000, [322] = 3000, [323] = 3000, [324] = 3000, [325] = 3000,
        [334] = 20000, [338] = 20000, [341] = 20000, [342] = 20000, [345] = 20000, [352] = 20000,
        [355] = 20000, [364] = 20000, [365] = 20000, [377] = 20000, [379] = 20000, [386] = 20000,
        [395] = 20000, [397] = 20000, [398] = 20000, [492] = 300, [493] = 300, [494] = 300,
        [495] = 300, [496] = 300, [497] = 300, [498] = 300, [537] = 3000, [538] = 10000,
        [539] = 1000, [540] = 6000, [541] = 1000, [542] = 1000, [543] = 1000, [544] = 2000,
        [545] = 1000, [546] = 1000, [547] = 1000, [548] = 1000, [549] = 1000, [550] = 1000,
        [551] = 1000, [552] = 1000, [553] = 1000, [554] = 1000, [555] = 1000, [556] = 1000,
        [557] = 1000, [558] = 1000, [559] = 1000, [560] = 1000, [561] = 1000, [562] = 1000,
        [563] = 1000, [564] = 1000, [576] = 1000, [586] = 0, [618] = 20000, [619] = 20000,
        [639] = 2000, [640] = 6000, [644] = 2000, [645] = 5000, [646] = 3000, [647] = 3000,
        [648] = 200, [649] = 200, [650] = 3000, [656] = 10000, [657] = 10000, [658] = 10000,
        [659] = 10000, [660] = 10000, [661] = 10000, [662] = 20000, [663] = 20000, [664] = 10000,
        [665] = 5000, [666] = 10000, [667] = 10000, [668] = 5000, [669] = 20000, [670] = 10000,
        [671] = 10000, [672] = 10000, [673] = 10000, [674] = 5000, [675] = 5000, [676] = 10000,
        [677] = 5000, [678] = 10000, [679] = 10000, [680] = 10000, [681] = 3000, [682] = 5000,
        [683] = 20000, [684] = 20000, [685] = 20000, [686] = 1000, [687] = 1000, [688] = 1000,
        [692] = 20000, [715] = 1000, [752] = 10000, [753] = 10000, [754] = 3000, [755] = 5000,
        [756] = 10000, [757] = 5000, [758] = 20000, [759] = 5000, [760] = 5000, [761] = 10000,
        [762] = 5000, [763] = 5000, [764] = 20000, [767] = 5000, [768] = 5000, [769] = 20000,
        [770] = 3000, [851] = 300, [880] = 3000, [881] = 1000, [882] = 1000, [883] = 1000,
        [884] = 1000,
    };

    private static readonly byte[] Gen6MartSig =
    [
        0x00, 0x72, 0x6F, 0x6D, 0x3A, 0x2F, 0x44, 0x6C, 0x6C, 0x53, 0x74, 0x61, 0x72, 0x74, 0x4D, 0x65,
        0x6E, 0x75, 0x2E, 0x63, 0x72, 0x6F, 0x00,
    ];

    private static readonly byte[] Gen6MartPatchedSig =
    [
        0x00, 0x72, 0x6F, 0x6D, 0x32, 0x3A, 0x2F, 0x44, 0x6C, 0x6C, 0x53, 0x74, 0x61, 0x72, 0x74, 0x4D,
        0x65, 0x6E, 0x75, 0x2E, 0x63, 0x72, 0x6F, 0x00, 0xFF,
    ];

    private static readonly byte[] SmMartSig =
    [
        0x2D, 0x00, 0x00, 0x00, 0x3B, 0x00, 0x00, 0x00, 0x2F, 0x00, 0x00, 0x00, 0x3D, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0x00, 0x00, 0x00, 0x00,
        0x10, 0x00, 0x00, 0x00, 0x0E, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00,
    ];

    public static int BalanceShopPrices(GameConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var priceMap = config.Generation == 6 ? BalancedPricesGen6 : BalancedPricesGen7;

        var g = config.GetGARCData("item");
        byte[][] files = g.Files;
        int updated = 0;

        foreach (var (itemId, targetPrice) in priceMap)
        {
            if (itemId <= 0 || itemId >= files.Length || files[itemId].Length < 2)
                continue;

            var item = new Item(files[itemId]);
            int roundedTarget = (targetPrice / 10) * 10;
            if (item.BuyPrice != roundedTarget)
            {
                item.BuyPrice = targetPrice;
                files[itemId] = item.Write();
                updated++;
            }
        }

        if (updated > 0)
        {
            g.Files = files;
            g.Save();
        }

        return updated;
    }

    public static int ApplyCheapRareCandies(GameConfig config, string romFSPath, string exeFSPath, bool addToMainShops)
    {
        ArgumentNullException.ThrowIfNull(config);
        const ushort rareCandyId = 50;

        // 1. Set Rare Candy price to 10 Pokedollars
        var itemGarc = config.GetGARCData("item");
        byte[][] itemFiles = itemGarc.Files;
        if (rareCandyId < itemFiles.Length && itemFiles[rareCandyId].Length >= 2)
        {
            var candy = new Item(itemFiles[rareCandyId]);
            if (candy.BuyPrice != 10)
            {
                candy.BuyPrice = 10;
                itemFiles[rareCandyId] = candy.Write();
                itemGarc.Files = itemFiles;
                itemGarc.Save();
            }
        }

        if (!addToMainShops)
            return 0;

        int shopsUpdated = 0;
        if (config.Generation == 6)
        {
            string codePath = ExeFS.FindCodeBin(exeFSPath)
                ?? throw new FileNotFoundException("No code.bin / .code.bin found in ExeFS.");
            byte[] codeData = File.ReadAllBytes(codePath);
            if (codeData.Length % 0x200 != 0)
                throw new InvalidDataException("code.bin is compressed.");

            int pos = Util.IndexOfBytes(codeData, Gen6MartSig, 0x400000, 0);
            int ofs = pos >= 0 ? pos + Gen6MartSig.Length : -1;
            if (ofs < 0)
            {
                pos = Util.IndexOfBytes(codeData, Gen6MartPatchedSig, 0x400000, 0);
                if (pos >= 0) ofs = pos + Gen6MartPatchedSig.Length;
            }
            if (ofs < 0)
                throw new InvalidDataException("Could not locate Gen 6 Poké Mart table in code.bin.");

            byte[] counts = config.ORAS
                ? [3, 10, 14, 17, 18, 19, 19, 19, 19, 1, 9, 6, 4, 3, 8, 8, 3, 3, 4, 3, 6, 8, 7, 4]
                : [2, 11, 14, 17, 18, 19, 19, 19, 19, 1, 4, 10, 3, 9, 1, 1, 3, 3, 5, 5, 6, 7, 5, 5, 8, 3];

            int[] shopOffsets = new int[counts.Length];
            int cursor = ofs;
            for (int s = 0; s < counts.Length; s++)
            {
                shopOffsets[s] = cursor;
                cursor += counts[s] * 2;
            }

            if (config.ORAS)
            {
                // Shop 0 (0 badges): replace Antidote (18) or last item; Shops 1..8: replace Escape Rope (78) or Repel (79)
                if (ReplaceInShop(codeData, shopOffsets[0], counts[0], [18, 17], rareCandyId))
                    shopsUpdated++;
                for (int s = 1; s <= 8; s++)
                {
                    if (ReplaceInShop(codeData, shopOffsets[s], counts[s], [78, 79], rareCandyId))
                        shopsUpdated++;
                }
            }
            else
            {
                // XY: Shops 1..8 (general badge marts) + Shop 24 (Santalune City X Items, available early)
                for (int s = 1; s <= 8; s++)
                {
                    if (ReplaceInShop(codeData, shopOffsets[s], counts[s], [78, 79], rareCandyId))
                        shopsUpdated++;
                }
                if (ReplaceLastIfMissing(codeData, shopOffsets[24], counts[24], rareCandyId))
                    shopsUpdated++;
            }

            if (shopsUpdated > 0)
                File.WriteAllBytes(codePath, codeData);
        }
        else if (config.Generation == 7)
        {
            string croPath = Path.Combine(romFSPath, "Shop.cro");
            if (!File.Exists(croPath))
                throw new FileNotFoundException("Shop.cro not found in RomFS.", croPath);

            byte[] croData = File.ReadAllBytes(croPath);
            if (config.USUM)
            {
                byte[] counts = croData.Skip(0x52D2 + 4 + 7).TakeWhile(z => (sbyte)z > 0).ToArray();
                int cursor = 0x50BC;
                for (int s = 0; s < counts.Length; s++)
                {
                    if (s <= 7 && ReplaceInShop(croData, cursor, counts[s], [78, 79], rareCandyId))
                        shopsUpdated++;
                    cursor += counts[s] * 2;
                }
            }
            else
            {
                int pos = Util.IndexOfBytes(croData, SmMartSig, 0x5000, 0);
                if (pos < 0)
                    throw new InvalidDataException("Could not locate SM Poké Mart table in Shop.cro.");
                byte[] counts = [8, 11, 13, 15, 2, 3, 5, 5, 5, 6, 4, 2, 4, 8, 8, 6, 6, 4, 4, 4, 4, 4, 4, 4];
                int cursor = pos + SmMartSig.Length;
                for (int s = 0; s < counts.Length; s++)
                {
                    if (s <= 3 && ReplaceInShop(croData, cursor, counts[s], [78, 79], rareCandyId))
                        shopsUpdated++;
                    cursor += counts[s] * 2;
                }
            }

            if (shopsUpdated > 0)
                File.WriteAllBytes(croPath, croData);
        }

        return shopsUpdated;
    }

    private static bool ReplaceInShop(byte[] data, int shopOffset, int count, ushort[] preferredReplaceTargets, ushort newItem)
    {
        if (ShopContains(data, shopOffset, count, newItem))
            return false;

        foreach (ushort target in preferredReplaceTargets)
        {
            for (int i = 0; i < count; i++)
            {
                ushort existing = BitConverter.ToUInt16(data, shopOffset + (i * 2));
                if (existing == target)
                {
                    BitConverter.GetBytes(newItem).CopyTo(data, shopOffset + (i * 2));
                    return true;
                }
            }
        }

        return ReplaceLastIfMissing(data, shopOffset, count, newItem);
    }

    private static bool ReplaceLastIfMissing(byte[] data, int shopOffset, int count, ushort newItem)
    {
        if (count <= 0 || ShopContains(data, shopOffset, count, newItem))
            return false;

        BitConverter.GetBytes(newItem).CopyTo(data, shopOffset + ((count - 1) * 2));
        return true;
    }

    private static bool ShopContains(byte[] data, int shopOffset, int count, ushort itemId)
    {
        for (int i = 0; i < count; i++)
        {
            if (BitConverter.ToUInt16(data, shopOffset + (i * 2)) == itemId)
                return true;
        }
        return false;
    }
}
