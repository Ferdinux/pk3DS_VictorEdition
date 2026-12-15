using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace pk3DS.WinForms;

/// <summary>
/// Manages named modular configuration presets stored alongside pk3DS by wrapping RandSettings.
/// </summary>
public static class PresetManager
{
    public const string PresetsFolderName = "Presets";

    public static string GetPresetsDirectory(string baseDir = null)
    {
        string root = string.IsNullOrEmpty(baseDir) ? AppDomain.CurrentDomain.BaseDirectory : baseDir;
        string dir = Path.Combine(root, PresetsFolderName);
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static List<string> ListPresets(string baseDir = null)
    {
        string dir = GetPresetsDirectory(baseDir);
        return Directory.GetFiles(dir, "*.preset")
            .Select(Path.GetFileNameWithoutExtension)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string SavePreset(string name, string baseDir = null)
    {
        string safe = SanitizeName(name);
        if (string.IsNullOrEmpty(safe))
            throw new ArgumentException("Preset name cannot be empty.", nameof(name));

        string dir = GetPresetsDirectory(baseDir);
        string path = Path.Combine(dir, safe + ".preset");
        string[] lines = RandSettings.Save();
        File.WriteAllLines(path, lines, Encoding.Unicode);

        // Also flush default randsettings.txt in the resolved root directory
        string root = string.IsNullOrEmpty(baseDir) ? AppDomain.CurrentDomain.BaseDirectory : baseDir;
        File.WriteAllLines(Path.Combine(root, RandSettings.FileName), lines, Encoding.Unicode);
        return safe;
    }

    public static void LoadPreset(string name, string baseDir = null)
    {
        string safe = SanitizeName(name);
        string path = Path.Combine(GetPresetsDirectory(baseDir), safe + ".preset");
        if (!File.Exists(path))
            throw new FileNotFoundException("Preset file not found.", path);

        string[] lines = File.ReadAllLines(path);
        RandSettings.Load(lines);
        string root = string.IsNullOrEmpty(baseDir) ? AppDomain.CurrentDomain.BaseDirectory : baseDir;
        File.WriteAllLines(Path.Combine(root, RandSettings.FileName), RandSettings.Save(), Encoding.Unicode);
    }

    public static bool DeletePreset(string name, string baseDir = null)
    {
        string safe = SanitizeName(name);
        string path = Path.Combine(GetPresetsDirectory(baseDir), safe + ".preset");
        if (!File.Exists(path))
            return false;

        File.Delete(path);
        return true;
    }

    public static void ExportPresetToFile(string destPath)
    {
        if (string.IsNullOrWhiteSpace(destPath))
            throw new ArgumentException("Destination path cannot be empty.", nameof(destPath));

        string[] lines = RandSettings.Save();
        File.WriteAllLines(destPath, lines, Encoding.Unicode);
    }

    public static string ImportPresetFromFile(string srcPath, string presetName = null, string baseDir = null)
    {
        if (!File.Exists(srcPath))
            throw new FileNotFoundException("Preset source file not found.", srcPath);

        string[] lines = File.ReadAllLines(srcPath);
        RandSettings.Load(lines);
        string targetName = SanitizeName(!string.IsNullOrWhiteSpace(presetName)
            ? presetName
            : Path.GetFileNameWithoutExtension(srcPath));
        if (string.IsNullOrEmpty(targetName))
            targetName = "ImportedPreset";

        return SavePreset(targetName, baseDir);
    }

    public static string SanitizeName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(raw.Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        return cleaned;
    }
}
