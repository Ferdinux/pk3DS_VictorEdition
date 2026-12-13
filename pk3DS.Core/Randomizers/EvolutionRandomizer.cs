using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using pk3DS.Core.CTR;
using pk3DS.Core.Structures;

namespace pk3DS.Core.Randomizers;

public sealed class EvolutionTweakOptions
{
    public bool RemoveImpossibleEvolutions { get; set; }
    public bool FixMoveBasedEvolutions { get; set; }
    public bool CapEvolutionLevels { get; set; }
    public int MaxEvolutionLevel { get; set; } = 40;
    public bool LowerFriendshipTo160 { get; set; }
    public bool FixInkayEvolution { get; set; }
    public bool FixPartySpeciesEvolutions { get; set; }
    public bool UnifyRockruffUSUM { get; set; }
    public bool RemoveDayNightRestrictions { get; set; }
}

public sealed class EvolutionTweakReport
{
    public int ImpossibleConverted { get; set; }
    public int MoveBasedConverted { get; set; }
    public int InkayFixed { get; set; }
    public int PartyFixed { get; set; }
    public int RockruffUnified { get; set; }
    public int DayNightConverted { get; set; }
    public int LevelsCapped { get; set; }
    public string FriendshipStatus { get; set; } = "Not selected";
}

public class EvolutionRandomizer : IRandomizer
{
    private const int ItemSunStone = 80;
    private const int ItemMoonStone = 81;
    private const int ItemWaterStone = 84;
    private const int ItemDuskStone = 108;

    private static readonly HashSet<int> LevelThresholdMethodsGen6 =
        [4, 9, 10, 11, 12, 13, 14, 15, 23, 24, 28, 30, 31, 32, 33, 34];

    private static readonly HashSet<int> LevelThresholdMethodsGen7 =
        [.. LevelThresholdMethodsGen6, 36, 37, 38, 39, 40, 41];

    private static readonly byte[] FriendshipLocatorGen6 = [0xDC, 0x00, 0x50, 0xE3, 0xBC, 0x00, 0x00, 0x2A];
    private static readonly byte[] FriendshipLocatorGen7 = [0xDC, 0x00, 0x50, 0xE3, 0xF7, 0x00, 0x00, 0x2A];

    private readonly EvolutionSet[] Evolutions;
    private readonly GameConfig Config;

    public readonly SpeciesRandomizer Randomizer;
    public readonly FormRandomizer FormRandomizer;

    public EvolutionRandomizer(GameConfig config, EvolutionSet[] evolutions)
    {
        Config = config;
        Evolutions = evolutions;
        Randomizer = new SpeciesRandomizer(Config);
        FormRandomizer = new FormRandomizer(config);
    }

    public void Execute()
    {
        for (var i = 0; i < Evolutions.Length; i++)
        {
            var evo = Evolutions[i];
            Randomize(evo, i);
        }
    }

    public void ExecuteTrade()
    {
        ExecuteTweaks(new EvolutionTweakOptions { RemoveImpossibleEvolutions = true });
    }

    public void ExecuteEvolveEveryLevel()
    {
        foreach (var evo in Evolutions)
            MakeEvolveEveryLevel(evo);
    }

    public EvolutionTweakReport ExecuteTweaks(EvolutionTweakOptions opts, string exeFSPath = null)
    {
        ArgumentNullException.ThrowIfNull(opts);
        var report = new EvolutionTweakReport();

        if (opts.RemoveImpossibleEvolutions)
            ApplyImpossibleEvolutions(opts.FixMoveBasedEvolutions, report);

        if (opts.UnifyRockruffUSUM && Config.USUM)
            ApplyUnifyRockruffUSUM(report);

        if (opts.FixInkayEvolution)
            ApplyFixInkay(report);

        if (opts.FixPartySpeciesEvolutions)
            ApplyFixPartySpecies(report);

        if (opts.RemoveDayNightRestrictions)
            ApplyRemoveDayNightRestrictions(report);

        if (opts.CapEvolutionLevels)
            ApplyCapEvolutionLevels(Math.Clamp(opts.MaxEvolutionLevel, 10, 100), report);

        if (opts.LowerFriendshipTo160)
            report.FriendshipStatus = PatchFriendshipThreshold(exeFSPath);

        return report;
    }

    private void ApplyImpossibleEvolutions(bool fixMoveBased, EvolutionTweakReport report)
    {
        for (int i = 0; i < Evolutions.Length; i++)
        {
            var evos = Evolutions[i]?.PossibleEvolutions;
            if (evos == null)
                continue;

            var extraHeldNightSlots = new List<(int Species, int Item, int Form)>();

            foreach (var v in evos)
            {
                if (v.Method == 0)
                    continue;

                switch (v.Method)
                {
                    case 5: // Pure Trade -> Level 37
                        SetLevelEvolution(v, 37);
                        report.ImpossibleConverted++;
                        break;

                    case 6: // Trade with Held Item
                        if (i == 79) // Slowpoke -> Slowking uses Water Stone instead (already has Level 37 -> Slowbro)
                        {
                            v.Method = 8; // Used Item
                            v.Argument = ItemWaterStone;
                            v.Level = 0;
                        }
                        else
                        {
                            v.Method = 19; // Level Up with Held Item (Day)
                            v.Level = 0;
                            extraHeldNightSlots.Add((v.Species, v.Argument, v.Form));
                        }
                        report.ImpossibleConverted++;
                        break;

                    case 7: // Trade for opposite (Karrablast <-> Shelmet) -> Level Up with Party
                        v.Argument = i == 588 ? 616 : (i == 616 ? 588 : v.Argument);
                        v.Method = 22;
                        v.Level = 0;
                        report.ImpossibleConverted++;
                        break;

                    case 21 when fixMoveBased: // Level Up with Move
                        int learnLevel = FindMoveLearnLevel(i, v.Argument);
                        SetLevelEvolution(v, learnLevel);
                        report.MoveBasedConverted++;
                        break;

                    case 36 when Config.Generation == 7: // Cosmoem version-specific
                        v.Method = v.Species == 791 ? 32 : 33; // Solgaleo Day (32), Lunala Night (33)
                        v.Argument = 0;
                        if (v.Level <= 0)
                            v.Level = 53;
                        report.ImpossibleConverted++;
                        break;

                    case 37 when Config.Generation == 7: // Rockruff version-specific Day
                        v.Method = 32;
                        v.Argument = 0;
                        if (v.Level <= 0)
                            v.Level = 25;
                        report.ImpossibleConverted++;
                        break;

                    case 38 when Config.Generation == 7: // Rockruff version-specific Night
                        v.Method = 33;
                        v.Argument = 0;
                        if (v.Level <= 0)
                            v.Level = 25;
                        report.ImpossibleConverted++;
                        break;
                }
            }

            // Ensure Trade+Item evolutions also work at Night (Method 20).
            foreach (var (species, item, form) in extraHeldNightSlots)
            {
                bool alreadyHasNight = evos.Any(e => e.Method == 20 && e.Species == species && e.Argument == item && e.Form == form);
                if (!alreadyHasNight)
                    TryAddEvolution(evos, 20, item, species, form, 0);
            }
        }
    }

    private void ApplyUnifyRockruffUSUM(EvolutionTweakReport report)
    {
        const int rockruffSpecies = 744;
        const int lycanrocSpecies = 745;

        if (rockruffSpecies < Evolutions.Length)
        {
            var baseEvos = Evolutions[rockruffSpecies]?.PossibleEvolutions;
            if (baseEvos != null)
            {
                bool hasDusk = baseEvos.Any(e => e.Species == lycanrocSpecies && e.Form == 2 && e.Method is 40 or 8);
                if (!hasDusk && InsertPriorityEvolution(baseEvos, 40, 0, lycanrocSpecies, 2, 25))
                    report.RockruffUnified++;
            }
        }

        int ownTempoIdx = Config.Personal != null ? Config.Personal.GetFormIndex(rockruffSpecies, 1) : -1;
        if (ownTempoIdx > 0 && ownTempoIdx < Evolutions.Length && ownTempoIdx != rockruffSpecies)
        {
            var otEvos = Evolutions[ownTempoIdx]?.PossibleEvolutions;
            if (otEvos != null)
            {
                bool hasMidday = otEvos.Any(e => e.Species == lycanrocSpecies && e.Form == 0 && e.Method != 0);
                if (!hasMidday && TryAddEvolution(otEvos, 32, 0, lycanrocSpecies, 0, 25))
                    report.RockruffUnified++;

                bool hasMidnight = otEvos.Any(e => e.Species == lycanrocSpecies && e.Form == 1 && e.Method != 0);
                if (!hasMidnight && TryAddEvolution(otEvos, 33, 0, lycanrocSpecies, 1, 25))
                    report.RockruffUnified++;
            }
        }
    }

    private void ApplyFixInkay(EvolutionTweakReport report)
    {
        foreach (var evoSet in Evolutions)
        {
            var evos = evoSet?.PossibleEvolutions;
            if (evos == null)
                continue;

            foreach (var v in evos)
            {
                if (v.Method != 28) // Level Up with 3DS Upside Down
                    continue;

                int lvl = GetEvolutionLevel(v);
                if (lvl <= 0)
                    lvl = 30;
                SetLevelEvolution(v, lvl);
                report.InkayFixed++;
            }
        }
    }

    private void ApplyFixPartySpecies(EvolutionTweakReport report)
    {
        foreach (var evoSet in Evolutions)
        {
            var evos = evoSet?.PossibleEvolutions;
            if (evos == null)
                continue;

            foreach (var v in evos)
            {
                if (v.Method != 22) // Level Up with Party Species
                    continue;

                SetLevelEvolution(v, 35);
                report.PartyFixed++;
            }
        }
    }

    private void ApplyRemoveDayNightRestrictions(EvolutionTweakReport report)
    {
        foreach (var evoSet in Evolutions)
        {
            var evos = evoSet?.PossibleEvolutions;
            if (evos == null)
                continue;

            // Snapshot original methods so Day/Night pairing works deterministically regardless of slot order.
            var origMethods = evos.Select(e => e.Method).ToArray();
            bool hasDayFriend = origMethods.Contains(2);
            bool hasNightFriend = origMethods.Contains(3);
            bool hasDayLevel = origMethods.Any(m => m is 32 or 37);
            bool hasNightLevel = origMethods.Any(m => m is 33 or 38);

            var extraHeldPairs = new List<(int Method, int Item, int Species, int Form)>();

            for (int idx = 0; idx < evos.Length; idx++)
            {
                var v = evos[idx];
                int m = origMethods[idx];
                if (m == 0)
                    continue;

                switch (m)
                {
                    case 40: // Level Up at Dusk (Rockruff -> Dusk Lycanroc) -> Dusk Stone
                        v.Method = 8;
                        v.Argument = ItemDuskStone;
                        v.Level = 0;
                        report.DayNightConverted++;
                        break;

                    case 2: // Friendship Morning/Day
                        if (hasNightFriend)
                        {
                            v.Method = 8;
                            v.Argument = ItemSunStone;
                            v.Level = 0;
                        }
                        else
                        {
                            v.Method = 1; // Friendship Any Time
                        }
                        report.DayNightConverted++;
                        break;

                    case 3: // Friendship Night
                        if (hasDayFriend)
                        {
                            v.Method = 8;
                            v.Argument = ItemMoonStone;
                            v.Level = 0;
                        }
                        else
                        {
                            v.Method = 1; // Friendship Any Time
                        }
                        report.DayNightConverted++;
                        break;

                    case 32: // Level @ Morning/Day
                    case 37: // Version Day
                        if (hasNightLevel)
                        {
                            v.Method = 8;
                            v.Argument = ItemSunStone;
                            v.Level = 0;
                        }
                        else
                        {
                            int lvl = GetEvolutionLevel(v);
                            if (lvl <= 0)
                                lvl = 25;
                            SetLevelEvolution(v, lvl);
                        }
                        report.DayNightConverted++;
                        break;

                    case 33: // Level @ Night
                    case 38: // Version Night
                        if (hasDayLevel)
                        {
                            v.Method = 8;
                            v.Argument = ItemMoonStone;
                            v.Level = 0;
                        }
                        else
                        {
                            int lvl = GetEvolutionLevel(v);
                            if (lvl <= 0)
                                lvl = 25;
                            SetLevelEvolution(v, lvl);
                        }
                        report.DayNightConverted++;
                        break;

                    case 19: // Held Item (Day) -> ensure Night twin also exists
                    {
                        bool hasNightTwin = evos.Any(e => e.Method == 20 && e.Species == v.Species && e.Argument == v.Argument && e.Form == v.Form);
                        if (!hasNightTwin)
                            extraHeldPairs.Add((20, v.Argument, v.Species, v.Form));
                        break;
                    }

                    case 20: // Held Item (Night) -> ensure Day twin also exists
                    {
                        bool hasDayTwin = evos.Any(e => e.Method == 19 && e.Species == v.Species && e.Argument == v.Argument && e.Form == v.Form);
                        if (!hasDayTwin)
                            extraHeldPairs.Add((19, v.Argument, v.Species, v.Form));
                        break;
                    }
                }
            }

            foreach (var (pairMethod, item, species, form) in extraHeldPairs)
            {
                if (TryAddEvolution(evos, pairMethod, item, species, form, 0))
                    report.DayNightConverted++;
            }
        }
    }

    private void ApplyCapEvolutionLevels(int maxLevel, EvolutionTweakReport report)
    {
        int maxIntermediateLevel = (int)Math.Ceiling(0.75 * maxLevel);
        var hasFurtherEvos = new HashSet<int>();
        for (int s = 1; s < Evolutions.Length; s++)
        {
            var list = Evolutions[s]?.PossibleEvolutions;
            if (list != null && list.Any(e => e.Method != 0 && e.Method != 15 && e.Species > 0 && e.Species != s))
                hasFurtherEvos.Add(s);
        }

        var levelMethods = Config.Generation == 6 ? LevelThresholdMethodsGen6 : LevelThresholdMethodsGen7;

        foreach (var evoSet in Evolutions)
        {
            var evos = evoSet?.PossibleEvolutions;
            if (evos == null)
                continue;

            foreach (var v in evos)
            {
                if (v.Method == 0 || v.Species <= 0 || !levelMethods.Contains(v.Method))
                    continue;

                int curLvl = GetEvolutionLevel(v);
                if (curLvl <= 0)
                    continue;

                int targetCap = TargetStillEvolves(v.Species, v.Form, hasFurtherEvos) ? maxIntermediateLevel : maxLevel;
                if (curLvl > targetCap)
                {
                    SetLevelValueOnly(v, targetCap);
                    report.LevelsCapped++;
                }
            }
        }
    }

    private bool TargetStillEvolves(int species, int form, HashSet<int> hasFurtherEvos)
    {
        if (hasFurtherEvos.Contains(species))
            return true;

        if (Config.Personal != null && form > 0)
        {
            int idx = Config.Personal.GetFormIndex(species, form);
            if (idx > 0 && hasFurtherEvos.Contains(idx))
                return true;
        }
        return false;
    }

    private int FindMoveLearnLevel(int speciesIndex, int moveId)
    {
        var learnsets = Config.Learnsets;
        if (learnsets != null && moveId > 0 && speciesIndex > 0 && speciesIndex < learnsets.Length)
        {
            var ls = learnsets[speciesIndex];
            if (ls?.Moves != null && ls.Levels != null)
            {
                for (int i = 0; i < ls.Moves.Length && i < ls.Levels.Length; i++)
                {
                    if (ls.Moves[i] == moveId && ls.Levels[i] > 1)
                        return ls.Levels[i];
                }
            }
        }
        return 45;
    }

    private int GetEvolutionLevel(EvolutionMethod v) =>
        Config.Generation == 6 ? v.Argument : v.Level;

    private void SetLevelValueOnly(EvolutionMethod v, int lvl)
    {
        if (Config.Generation == 6)
            v.Argument = lvl;
        else
            v.Level = lvl;
    }

    private void SetLevelEvolution(EvolutionMethod v, int lvl)
    {
        v.Method = 4; // Level Up
        if (Config.Generation == 6)
        {
            v.Argument = lvl;
        }
        else
        {
            v.Argument = 0;
            v.Level = lvl;
        }
    }

    private static bool TryAddEvolution(EvolutionMethod[] evos, int method, int argument, int species, int form, int level)
    {
        for (int i = 0; i < evos.Length; i++)
        {
            if (evos[i].Method == 0)
            {
                evos[i] = new EvolutionMethod
                {
                    Method = method,
                    Argument = argument,
                    Species = species,
                    Form = form,
                    Level = level,
                };
                return true;
            }
        }
        return false;
    }

    private static bool InsertPriorityEvolution(EvolutionMethod[] evos, int method, int argument, int species, int form, int level)
    {
        int emptyIdx = Array.FindIndex(evos, e => e.Method == 0);
        if (emptyIdx < 0)
            return false;

        for (int i = emptyIdx; i > 0; i--)
            evos[i] = evos[i - 1];

        evos[0] = new EvolutionMethod
        {
            Method = method,
            Argument = argument,
            Species = species,
            Form = form,
            Level = level,
        };
        return true;
    }

    private string PatchFriendshipThreshold(string exeFSPath)
    {
        if (string.IsNullOrWhiteSpace(exeFSPath) || !Directory.Exists(exeFSPath))
            return "Skipped (ExeFS folder not available).";

        string codeBinPath = ExeFS.FindCodeBin(exeFSPath);
        if (string.IsNullOrEmpty(codeBinPath) || !File.Exists(codeBinPath))
            return "Skipped (code.bin not found in ExeFS).";

        byte[] data = File.ReadAllBytes(codeBinPath);
        if (data.Length % 0x200 != 0)
            return "Skipped (code.bin is compressed; decompress ExeFS first).";

        byte[] locator = Config.Generation == 6 ? FriendshipLocatorGen6 : FriendshipLocatorGen7;
        int offset = Util.IndexOfBytes(data, locator, 0x100000, 0);
        if (offset < 0 || offset + 36 >= data.Length)
        {
            // Check if already patched (0xA0 instead of 0xDC at locator[0])
            byte[] patchedLocator = (byte[])locator.Clone();
            patchedLocator[0] = 0xA0;
            int alreadyOffset = Util.IndexOfBytes(data, patchedLocator, 0x100000, 0);
            if (alreadyOffset >= 0 && alreadyOffset + 36 < data.Length &&
                data[alreadyOffset] == 160 && data[alreadyOffset + 12] == 160 && data[alreadyOffset + 36] == 160)
            {
                return "Already patched (220 -> 160 in code.bin).";
            }
            return "Skipped (friendship pattern not found in code.bin).";
        }

        int patchedCount = 0;
        int[] subOffsets = [0, 12, 36];
        foreach (int rel in subOffsets)
        {
            if (data[offset + rel] == 220)
            {
                data[offset + rel] = 160;
                patchedCount++;
            }
        }

        if (patchedCount > 0)
        {
            File.WriteAllBytes(codeBinPath, data);
            return $"Patched code.bin ({patchedCount} thresholds: 220 -> 160).";
        }

        return "Already patched (160).";
    }

    private void Randomize(EvolutionSet evo, int i)
    {
        var evos = evo.PossibleEvolutions;
        foreach (EvolutionMethod v in evos)
        {
            if (v.Method > 0)
            {
                v.Species = Randomizer.GetRandomSpecies(v.Species, i);
                v.Form = FormRandomizer.GetRandomForme(v.Species);
            }
        }
    }

    private void MakeEvolveEveryLevel(EvolutionSet evo)
    {
        var evos = evo.PossibleEvolutions;
        foreach (EvolutionMethod v in evos)
        {
            switch (Config.Generation)
            {
                case 6:
                    v.Argument = 1;
                    v.Method = 4;
                    v.Species = 1;
                    break;
                default:
                    v.Argument = 0;
                    v.Form = 0;
                    v.Level = 1;
                    v.Method = 4;
                    v.Species = 1; // will be randomized after
                    break;
            }
        }

        if (evos[1].Species != 0) // has other branched evolutions; remove them
        {
            for (int i = 1; i < evos.Length; i++)
                evos[i] = new EvolutionMethod();
        }
    }
}
