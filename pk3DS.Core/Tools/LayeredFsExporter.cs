using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using pk3DS.Core.CTR;

namespace pk3DS.Core.Tools;

public enum LayeredFsFormat
{
    CitraAzahar = 0,
    Luma3DS = 1,
}

public sealed record TitleIdOption(string TitleId, string Label, GameVersion Version);

public sealed record TrackedFileEntry(string RelativePath, bool IsExeFS, long Length, string Sha256);

public sealed record ModifiedRomFile(
    string RelativePath,
    string SourceFullPath,
    bool IsExeFS,
    long SizeBytes,
    string ChangeReason);

public sealed class RomFileSnapshot
{
    public DateTime CapturedUtc { get; }
    public Dictionary<string, TrackedFileEntry> Entries { get; }

    public RomFileSnapshot(DateTime capturedUtc, Dictionary<string, TrackedFileEntry> entries)
    {
        CapturedUtc = capturedUtc;
        Entries = entries;
    }
}

public static class LayeredFsExporter
{
    private static readonly TitleIdOption[] KnownTitles =
    [
        new("0004000000055D00", "Pokémon X (XY)", GameVersion.XY),
        new("0004000000055E00", "Pokémon Y (XY)", GameVersion.XY),
        new("000400000011C400", "Pokémon Omega Ruby (ORAS)", GameVersion.ORAS),
        new("000400000011C500", "Pokémon Alpha Sapphire (ORAS)", GameVersion.ORAS),
        new("0004000000164800", "Pokémon Sun (SM)", GameVersion.SM),
        new("0004000000175E00", "Pokémon Moon (SM)", GameVersion.SM),
        new("00040000001B5000", "Pokémon Ultra Sun (USUM)", GameVersion.USUM),
        new("00040000001B5100", "Pokémon Ultra Moon (USUM)", GameVersion.USUM),
    ];

    public static IReadOnlyList<TitleIdOption> GetCandidateTitleIds(GameConfig config)
    {
        if (config == null)
            return KnownTitles;

        if (config.XY)
            return KnownTitles.Where(t => t.Version == GameVersion.XY).ToArray();
        if (config.ORAS)
            return KnownTitles.Where(t => t.Version == GameVersion.ORAS).ToArray();
        if (config.USUM)
            return KnownTitles.Where(t => t.Version == GameVersion.USUM).ToArray();
        if (config.SM)
            return KnownTitles.Where(t => t.Version == GameVersion.SM).ToArray();

        return KnownTitles;
    }

    public static string DetectDefaultTitleId(GameConfig config, string romFSPath, string exHeaderPath)
    {
        try
        {
            if (!string.IsNullOrEmpty(exHeaderPath) && File.Exists(exHeaderPath))
            {
                var exh = new Exheader(exHeaderPath);
                string hex = exh.TitleID.ToString("X16");
                if (KnownTitles.Any(k => k.TitleId.Equals(hex, StringComparison.OrdinalIgnoreCase)))
                    return hex;
            }
        }
        catch
        {
            // Fall back to RomFS heuristics.
        }

        if (config != null && config.Generation == 7 && !string.IsNullOrEmpty(romFSPath))
        {
            string f082 = Path.Combine(romFSPath, "a", "0", "8", "2");
            string f083 = Path.Combine(romFSPath, "a", "0", "8", "3");
            bool has082 = File.Exists(f082) && new FileInfo(f082).Length > 0;
            bool has083 = File.Exists(f083) && new FileInfo(f083).Length > 0;

            if (config.USUM)
            {
                if (has083 && !has082) return "00040000001B5100"; // Ultra Moon
                if (has082 && !has083) return "00040000001B5000"; // Ultra Sun
            }
            else if (config.SM)
            {
                if (has083 && !has082) return "0004000000175E00"; // Moon
                if (has082 && !has083) return "0004000000164800"; // Sun
            }
        }

        var candidates = GetCandidateTitleIds(config);
        return candidates.Count > 0 ? candidates[0].TitleId : "0004000000000000";
    }

    public static RomFileSnapshot CaptureEditableSnapshot(GameConfig config, string romFSPath, string exeFSPath)
    {
        var entries = new Dictionary<string, TrackedFileEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in EnumerateTrackedFiles(config, romFSPath, exeFSPath))
        {
            var fi = new FileInfo(item.FullPath);
            if (!fi.Exists)
                continue;
            string key = BuildEntryKey(item.IsExeFS, item.RelativePath);
            entries[key] = new TrackedFileEntry(item.RelativePath, item.IsExeFS, fi.Length, ComputeSha256(item.FullPath));
        }

        return new RomFileSnapshot(DateTime.UtcNow, entries);
    }

    public static List<ModifiedRomFile> FindModifiedFiles(
        GameConfig config,
        string romFSPath,
        string exeFSPath,
        RomFileSnapshot sessionSnapshot,
        string cleanBaseRomDir)
    {
        var modified = new List<ModifiedRomFile>();
        var currentFiles = EnumerateTrackedFiles(config, romFSPath, exeFSPath);

        if (!string.IsNullOrWhiteSpace(cleanBaseRomDir) && Directory.Exists(cleanBaseRomDir))
        {
            (string baseRomFs, string baseExeFs) = ResolveBaseFolders(cleanBaseRomDir);
            foreach (var item in currentFiles)
            {
                var curInfo = new FileInfo(item.FullPath);
                if (!curInfo.Exists)
                    continue;

                string baseRoot = item.IsExeFS ? baseExeFs : baseRomFs;
                if (string.IsNullOrEmpty(baseRoot))
                {
                    modified.Add(new ModifiedRomFile(item.RelativePath, item.FullPath, item.IsExeFS, curInfo.Length, "Modified"));
                    continue;
                }

                string basePath = item.IsExeFS
                    ? FindMatchingExeFsBaseFile(baseRoot, item.RelativePath)
                    : Path.Combine(baseRoot, item.RelativePath);

                if (string.IsNullOrEmpty(basePath) || !File.Exists(basePath))
                {
                    modified.Add(new ModifiedRomFile(item.RelativePath, item.FullPath, item.IsExeFS, curInfo.Length, "New file vs base"));
                    continue;
                }

                var baseInfo = new FileInfo(basePath);
                if (curInfo.Length != baseInfo.Length || !string.Equals(ComputeSha256(item.FullPath), ComputeSha256(basePath), StringComparison.Ordinal))
                    modified.Add(new ModifiedRomFile(item.RelativePath, item.FullPath, item.IsExeFS, curInfo.Length, "Changed vs clean base"));
            }

            return modified
                .OrderBy(m => m.IsExeFS ? 0 : 1)
                .ThenBy(m => m.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // Fall back to session snapshot comparison
        if (sessionSnapshot != null)
        {
            foreach (var item in currentFiles)
            {
                var curInfo = new FileInfo(item.FullPath);
                if (!curInfo.Exists)
                    continue;

                string key = BuildEntryKey(item.IsExeFS, item.RelativePath);
                if (!sessionSnapshot.Entries.TryGetValue(key, out var baseline))
                {
                    modified.Add(new ModifiedRomFile(item.RelativePath, item.FullPath, item.IsExeFS, curInfo.Length, "New file in session"));
                    continue;
                }

                if (curInfo.Length != baseline.Length || !string.Equals(ComputeSha256(item.FullPath), baseline.Sha256, StringComparison.Ordinal))
                    modified.Add(new ModifiedRomFile(item.RelativePath, item.FullPath, item.IsExeFS, curInfo.Length, "Changed in session"));
            }
        }

        return modified
            .OrderBy(m => m.IsExeFS ? 0 : 1)
            .ThenBy(m => m.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static (string TitleFolderPath, int ExportedCount, long TotalBytes) Export(
        IReadOnlyList<ModifiedRomFile> files,
        string outputBaseDir,
        string titleId,
        LayeredFsFormat format,
        bool cleanTargetTitleDir = false)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (string.IsNullOrWhiteSpace(outputBaseDir))
            throw new ArgumentException("Output directory cannot be empty.", nameof(outputBaseDir));
        if (string.IsNullOrWhiteSpace(titleId))
            throw new ArgumentException("Title ID cannot be empty.", nameof(titleId));

        string titleRoot = Path.Combine(outputBaseDir, titleId.Trim().ToUpperInvariant());
        if (cleanTargetTitleDir && Directory.Exists(titleRoot))
            Directory.Delete(titleRoot, true);
        Directory.CreateDirectory(titleRoot);

        int count = 0;
        long totalBytes = 0;

        foreach (var file in files)
        {
            if (!File.Exists(file.SourceFullPath))
                continue;

            string destPath;
            if (file.IsExeFS)
            {
                string fileName = Path.GetFileName(file.RelativePath);
                bool isCodeBin = fileName.Equals(".code.bin", StringComparison.OrdinalIgnoreCase)
                    || fileName.Equals("code.bin", StringComparison.OrdinalIgnoreCase);

                if (isCodeBin)
                {
                    destPath = format == LayeredFsFormat.Luma3DS
                        ? Path.Combine(titleRoot, "code.bin")
                        : Path.Combine(titleRoot, "exefs", "code.bin");
                }
                else
                {
                    destPath = Path.Combine(titleRoot, "exefs", fileName);
                }
            }
            else
            {
                destPath = Path.Combine(titleRoot, "romfs", file.RelativePath);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
            File.Copy(file.SourceFullPath, destPath, true);
            count++;
            totalBytes += new FileInfo(destPath).Length;
        }

        return (titleRoot, count, totalBytes);
    }

    private static List<(string RelativePath, string FullPath, bool IsExeFS)> EnumerateTrackedFiles(
        GameConfig config,
        string romFSPath,
        string exeFSPath)
    {
        var result = new List<(string RelativePath, string FullPath, bool IsExeFS)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string relPath, string fullPath, bool isExeFs)
        {
            if (!File.Exists(fullPath))
                return;
            string key = BuildEntryKey(isExeFs, relPath);
            if (seen.Add(key))
                result.Add((relPath, fullPath, isExeFs));
        }

        if (!string.IsNullOrEmpty(exeFSPath) && Directory.Exists(exeFSPath))
        {
            foreach (string f in Directory.GetFiles(exeFSPath))
            {
                string name = Path.GetFileName(f);
                Add(name, f, isExeFs: true);
            }
        }

        if (!string.IsNullOrEmpty(romFSPath) && Directory.Exists(romFSPath))
        {
            foreach (string f in Directory.GetFiles(romFSPath, "*.cro"))
                Add(Path.GetFileName(f), f, isExeFs: false);

            foreach (string f in Directory.GetFiles(romFSPath, "*.crs"))
                Add(Path.GetFileName(f), f, isExeFs: false);

            string crrDir = Path.Combine(romFSPath, ".crr");
            if (Directory.Exists(crrDir))
            {
                foreach (string f in Directory.GetFiles(crrDir, "*.crr"))
                    Add(Path.Combine(".crr", Path.GetFileName(f)), f, isExeFs: false);
            }

            if (config?.Files != null)
            {
                foreach (var gf in config.Files)
                {
                    Add(gf.Reference, Path.Combine(romFSPath, gf.Reference), isExeFs: false);
                    if (gf.LanguageVariant)
                    {
                        int langCount = config.LanguageCount > 0 ? config.LanguageCount : 10;
                        for (int l = 0; l < langCount; l++)
                        {
                            var langRef = gf.GetRelativeGARC(l);
                            Add(langRef.Reference, Path.Combine(romFSPath, langRef.Reference), isExeFs: false);
                        }
                    }
                }
            }

            if (config != null && config.Generation == 7)
            {
                // Gen 7 field items GARC (a/0/3/6 or SM equivalents) & encounter files
                string[] extraRel =
                [
                    Path.Combine("a", "0", "3", "6"),
                    Path.Combine("a", "0", "3", "5"),
                    Path.Combine("a", "0", "8", "2"),
                    Path.Combine("a", "0", "8", "3"),
                ];
                foreach (string rel in extraRel)
                    Add(rel, Path.Combine(romFSPath, rel), isExeFs: false);
            }
        }

        return result;
    }

    private static (string RomFs, string ExeFs) ResolveBaseFolders(string baseDir)
    {
        string romFs = null;
        string exeFs = null;

        if (Directory.Exists(Path.Combine(baseDir, "a")))
            romFs = baseDir;

        foreach (string sub in Directory.GetDirectories(baseDir))
        {
            string name = new DirectoryInfo(sub).Name;
            if (romFs == null && name.Contains("rom", StringComparison.OrdinalIgnoreCase))
                romFs = sub;
            else if (exeFs == null && name.Contains("exe", StringComparison.OrdinalIgnoreCase))
                exeFs = sub;
        }

        return (romFs, exeFs);
    }

    private static string FindMatchingExeFsBaseFile(string baseExeFsDir, string exeFileName)
    {
        string exact = Path.Combine(baseExeFsDir, exeFileName);
        if (File.Exists(exact))
            return exact;

        if (exeFileName.Equals(".code.bin", StringComparison.OrdinalIgnoreCase))
        {
            string alt = Path.Combine(baseExeFsDir, "code.bin");
            if (File.Exists(alt)) return alt;
        }
        else if (exeFileName.Equals("code.bin", StringComparison.OrdinalIgnoreCase))
        {
            string alt = Path.Combine(baseExeFsDir, ".code.bin");
            if (File.Exists(alt)) return alt;
        }

        return null;
    }

    private static string BuildEntryKey(bool isExeFs, string relPath)
        => (isExeFs ? "EXE:" : "ROM:") + relPath.Replace('/', '\\');

    private static string ComputeSha256(string filePath)
    {
        using var fs = File.OpenRead(filePath);
        return Convert.ToHexString(SHA256.HashData(fs));
    }
}
