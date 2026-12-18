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
    public int TradeEvolutionLevel { get; set; } = 37;
    public bool FixMoveBasedEvolutions { get; set; }
    public int MoveEvoFallbackLevel { get; set; } = 45;
    public bool CapEvolutionLevels { get; set; }
    public int MaxEvolutionLevel { get; set; } = 40;
    public bool LowerFriendshipTo160 { get; set; }
    public int FriendshipThreshold { get; set; } = 160;
    public bool DeferCodeBinPatch { get; set; }
    public bool FixInkayEvolution { get; set; }
    public bool FixPartySpeciesEvolutions { get; set; }
    public bool UnifyRockruffUSUM { get; set; }
    public bool RemoveDayNightRestrictions { get; set; }
}

public enum EvolutionTweakCategory
{
    ImpossibleEvos,
    MoveBasedEvos,
    CapLevels,
    Friendship,
    FixInkay,
    PartySpecies,
    DayNight,
    RockruffUnify,
}

public sealed class EvolutionTweakChange
{
    public int SpeciesIndex { get; init; }
    public string SpeciesName { get; init; } = string.Empty;
    public int SlotIndex { get; init; }
    public EvolutionTweakCategory Category { get; init; }
    public string CategoryLabel { get; init; } = string.Empty;
    public string BeforeText { get; init; } = string.Empty;
    public string AfterText { get; init; } = string.Empty;
}

public sealed class EvolutionTweakPreviewResult
{
    public List<EvolutionTweakChange> Changes { get; init; } = [];
    public EvolutionTweakReport Report { get; init; } = new();
    public int AffectedPokemonCount { get; init; }
    public string FriendshipStatus { get; init; } = string.Empty;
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

    private static readonly byte[] FriendshipTailGen6 = [0x00, 0x50, 0xE3, 0xBC, 0x00, 0x00, 0x2A];
    private static readonly byte[] FriendshipTailGen7 = [0x00, 0x50, 0xE3, 0xF7, 0x00, 0x00, 0x2A];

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
        return RunTweaksInternal(Evolutions, opts, exeFSPath, dryRun: false, touched: null);
    }

    public EvolutionTweakPreviewResult PreviewTweaks(
        EvolutionTweakOptions opts,
        string exeFSPath,
        string[] speciesNames,
        string[] methodNames,
        string[] itemNames,
        string[] moveNames,
        string[] typeNames)
    {
        ArgumentNullException.ThrowIfNull(opts);

        var cloned = CloneEvolutionSets();
        var beforeSnapshots = new (int Method, int Argument, int Species, int Form, int Level)[cloned.Length][];
        for (int s = 0; s < cloned.Length; s++)
        {
            var evos = cloned[s]?.PossibleEvolutions;
            if (evos == null)
            {
                beforeSnapshots[s] = [];
                continue;
            }

            beforeSnapshots[s] = new (int, int, int, int, int)[evos.Length];
            for (int k = 0; k < evos.Length; k++)
                beforeSnapshots[s][k] = (evos[k].Method, evos[k].Argument, evos[k].Species, evos[k].Form, evos[k].Level);
        }

        var touched = new Dictionary<(int SpeciesIdx, int SlotIdx), EvolutionTweakCategory>();
        var report = RunTweaksInternal(cloned, opts, exeFSPath, dryRun: true, touched);
        var changes = new List<EvolutionTweakChange>();

        for (int s = 1; s < cloned.Length; s++)
        {
            var evos = cloned[s]?.PossibleEvolutions;
            var orig = beforeSnapshots[s];
            if (evos == null || orig.Length == 0)
                continue;

            string monName = SafeName(speciesNames, s, $"#{s:000}");
            for (int k = 0; k < evos.Length && k < orig.Length; k++)
            {
                var before = orig[k];
                var after = evos[k];
                bool changed = before.Method != after.Method
                    || before.Argument != after.Argument
                    || before.Species != after.Species
                    || before.Form != after.Form
                    || before.Level != after.Level;

                if (!changed)
                    continue;

                var cat = touched.TryGetValue((s, k), out var recorded)
                    ? recorded
                    : EvolutionTweakCategory.ImpossibleEvos;

                changes.Add(new EvolutionTweakChange
                {
                    SpeciesIndex = s,
                    SpeciesName = $"{monName} (#{s:000})",
                    SlotIndex = k + 1,
                    Category = cat,
                    CategoryLabel = GetCategoryLabel(cat),
                    BeforeText = FormatSlot(before.Method, before.Argument, before.Species, before.Form, before.Level, speciesNames, methodNames, itemNames, moveNames, typeNames),
                    AfterText = FormatSlot(after.Method, after.Argument, after.Species, after.Form, after.Level, speciesNames, methodNames, itemNames, moveNames, typeNames),
                });
            }
        }

        if (opts.LowerFriendshipTo160)
        {
            int target = Math.Clamp(opts.FriendshipThreshold, 1, 255);
            var (found, currentVal, status) = InspectFriendshipThreshold(exeFSPath, target);
            report.FriendshipStatus = status;
            if (found && currentVal != target)
            {
                changes.Add(new EvolutionTweakChange
                {
                    SpeciesIndex = -1,
                    SpeciesName = "[Global ExeFS code.bin]",
                    SlotIndex = 0,
                    Category = EvolutionTweakCategory.Friendship,
                    CategoryLabel = GetCategoryLabel(EvolutionTweakCategory.Friendship),
                    BeforeText = $"Friendship threshold >= {currentVal}",
                    AfterText = $"Friendship threshold >= {target}",
                });
            }
        }

        int affectedMons = changes.Where(c => c.SpeciesIndex > 0).Select(c => c.SpeciesIndex).Distinct().Count();
        return new EvolutionTweakPreviewResult
        {
            Changes = changes,
            Report = report,
            AffectedPokemonCount = affectedMons,
            FriendshipStatus = report.FriendshipStatus,
        };
    }

    private EvolutionSet[] CloneEvolutionSets()
    {
        var copy = new EvolutionSet[Evolutions.Length];
        for (int i = 0; i < Evolutions.Length; i++)
        {
            byte[] raw = Evolutions[i].Write();
            copy[i] = Config.Generation == 6 ? new EvolutionSet6(raw) : new EvolutionSet7(raw);
        }
        return copy;
    }

    private EvolutionTweakReport RunTweaksInternal(
        EvolutionSet[] targetEvos,
        EvolutionTweakOptions opts,
        string exeFSPath,
        bool dryRun,
        Dictionary<(int SpeciesIdx, int SlotIdx), EvolutionTweakCategory> touched)
    {
        var report = new EvolutionTweakReport();

        if (opts.RemoveImpossibleEvolutions)
            ApplyImpossibleEvolutions(targetEvos, opts, report, touched);

        if (opts.FixMoveBasedEvolutions)
            ApplyMoveBasedEvolutions(targetEvos, opts, report, touched);

        if (opts.UnifyRockruffUSUM && Config.USUM)
            ApplyUnifyRockruffUSUM(targetEvos, report, touched);

        if (opts.FixInkayEvolution)
            ApplyFixInkay(targetEvos, report, touched);

        if (opts.FixPartySpeciesEvolutions)
            ApplyFixPartySpecies(targetEvos, report, touched);

        if (opts.RemoveDayNightRestrictions)
            ApplyRemoveDayNightRestrictions(targetEvos, report, touched);

        if (opts.CapEvolutionLevels)
            ApplyCapEvolutionLevels(targetEvos, Math.Clamp(opts.MaxEvolutionLevel, 10, 100), report, touched);

        if (opts.LowerFriendshipTo160)
        {
            int threshold = Math.Clamp(opts.FriendshipThreshold, 1, 255);
            if (dryRun || opts.DeferCodeBinPatch)
            {
                string status = InspectFriendshipThreshold(exeFSPath, threshold).Status;
                report.FriendshipStatus = !dryRun && opts.DeferCodeBinPatch && status.StartsWith("Will patch", StringComparison.Ordinal)
                    ? status + " (will apply on Save)"
                    : status;
            }
            else
            {
                report.FriendshipStatus = PatchFriendshipThreshold(exeFSPath, threshold);
            }
        }

        return report;
    }

    private static void RecordTouch(Dictionary<(int SpeciesIdx, int SlotIdx), EvolutionTweakCategory> touched, int speciesIdx, int slotIdx, EvolutionTweakCategory category)
    {
        if (touched != null)
            touched[(speciesIdx, slotIdx)] = category;
    }

    private void ApplyImpossibleEvolutions(
        EvolutionSet[] targetEvos,
        EvolutionTweakOptions opts,
        EvolutionTweakReport report,
        Dictionary<(int SpeciesIdx, int SlotIdx), EvolutionTweakCategory> touched)
    {
        int tradeLevel = Math.Clamp(opts.TradeEvolutionLevel, 1, 100);

        for (int i = 0; i < targetEvos.Length; i++)
        {
            var evos = targetEvos[i]?.PossibleEvolutions;
            if (evos == null)
                continue;

            var extraHeldNightSlots = new List<(int Species, int Item, int Form)>();

            for (int k = 0; k < evos.Length; k++)
            {
                var v = evos[k];
                if (v.Method == 0)
                    continue;

                switch (v.Method)
                {
                    case 5: // Pure Trade -> Configurable Level (default 37)
                        SetLevelEvolution(v, tradeLevel);
                        report.ImpossibleConverted++;
                        RecordTouch(touched, i, k, EvolutionTweakCategory.ImpossibleEvos);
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
                        RecordTouch(touched, i, k, EvolutionTweakCategory.ImpossibleEvos);
                        break;

                    case 7: // Trade for opposite (Karrablast <-> Shelmet) -> Level Up with Party
                        v.Argument = i == 588 ? 616 : (i == 616 ? 588 : v.Argument);
                        v.Method = 22;
                        v.Level = 0;
                        report.ImpossibleConverted++;
                        RecordTouch(touched, i, k, EvolutionTweakCategory.ImpossibleEvos);
                        break;

                    case 36 when Config.Generation == 7: // Cosmoem version-specific
                        v.Method = v.Species == 791 ? 32 : 33; // Solgaleo Day (32), Lunala Night (33)
                        v.Argument = 0;
                        if (v.Level <= 0)
                            v.Level = 53;
                        report.ImpossibleConverted++;
                        RecordTouch(touched, i, k, EvolutionTweakCategory.ImpossibleEvos);
                        break;

                    case 37 when Config.Generation == 7: // Rockruff version-specific Day
                        v.Method = 32;
                        v.Argument = 0;
                        if (v.Level <= 0)
                            v.Level = 25;
                        report.ImpossibleConverted++;
                        RecordTouch(touched, i, k, EvolutionTweakCategory.ImpossibleEvos);
                        break;

                    case 38 when Config.Generation == 7: // Rockruff version-specific Night
                        v.Method = 33;
                        v.Argument = 0;
                        if (v.Level <= 0)
                            v.Level = 25;
                        report.ImpossibleConverted++;
                        RecordTouch(touched, i, k, EvolutionTweakCategory.ImpossibleEvos);
                        break;
                }
            }

            // Ensure Trade+Item evolutions also work at Night (Method 20).
            foreach (var (species, item, form) in extraHeldNightSlots)
            {
                bool alreadyHasNight = evos.Any(e => e.Method == 20 && e.Species == species && e.Argument == item && e.Form == form);
                if (!alreadyHasNight)
                {
                    int addedSlot = TryAddEvolution(evos, 20, item, species, form, 0);
                    if (addedSlot >= 0)
                        RecordTouch(touched, i, addedSlot, EvolutionTweakCategory.ImpossibleEvos);
                }
            }
        }
    }

    private void ApplyMoveBasedEvolutions(
        EvolutionSet[] targetEvos,
        EvolutionTweakOptions opts,
        EvolutionTweakReport report,
        Dictionary<(int SpeciesIdx, int SlotIdx), EvolutionTweakCategory> touched)
    {
        int moveFallbackLevel = Math.Clamp(opts.MoveEvoFallbackLevel, 1, 100);
        for (int i = 0; i < targetEvos.Length; i++)
        {
            var evos = targetEvos[i]?.PossibleEvolutions;
            if (evos == null)
                continue;

            for (int k = 0; k < evos.Length; k++)
            {
                var v = evos[k];
                if (v.Method != 21) // Level Up with Move
                    continue;

                int learnLevel = FindMoveLearnLevel(i, v.Argument, moveFallbackLevel);
                SetLevelEvolution(v, learnLevel);
                report.MoveBasedConverted++;
                RecordTouch(touched, i, k, EvolutionTweakCategory.MoveBasedEvos);
            }
        }
    }

    private void ApplyUnifyRockruffUSUM(
        EvolutionSet[] targetEvos,
        EvolutionTweakReport report,
        Dictionary<(int SpeciesIdx, int SlotIdx), EvolutionTweakCategory> touched)
    {
        const int rockruffSpecies = 744;
        const int lycanrocSpecies = 745;

        if (rockruffSpecies < targetEvos.Length)
        {
            var baseEvos = targetEvos[rockruffSpecies]?.PossibleEvolutions;
            if (baseEvos != null)
            {
                bool hasDusk = baseEvos.Any(e => e.Species == lycanrocSpecies && e.Form == 2 && e.Method is 40 or 8);
                if (!hasDusk && InsertPriorityEvolution(baseEvos, 40, 0, lycanrocSpecies, 2, 25))
                {
                    report.RockruffUnified++;
                    for (int k = 0; k < baseEvos.Length; k++)
                    {
                        if (baseEvos[k].Method != 0)
                            RecordTouch(touched, rockruffSpecies, k, EvolutionTweakCategory.RockruffUnify);
                    }
                }
            }
        }

        int ownTempoIdx = Config.Personal != null ? Config.Personal.GetFormIndex(rockruffSpecies, 1) : -1;
        if (ownTempoIdx > 0 && ownTempoIdx < targetEvos.Length && ownTempoIdx != rockruffSpecies)
        {
            var otEvos = targetEvos[ownTempoIdx]?.PossibleEvolutions;
            if (otEvos != null)
            {
                bool hasMidday = otEvos.Any(e => e.Species == lycanrocSpecies && e.Form == 0 && e.Method != 0);
                if (!hasMidday)
                {
                    int slot = TryAddEvolution(otEvos, 32, 0, lycanrocSpecies, 0, 25);
                    if (slot >= 0)
                    {
                        report.RockruffUnified++;
                        RecordTouch(touched, ownTempoIdx, slot, EvolutionTweakCategory.RockruffUnify);
                    }
                }

                bool hasMidnight = otEvos.Any(e => e.Species == lycanrocSpecies && e.Form == 1 && e.Method != 0);
                if (!hasMidnight)
                {
                    int slot = TryAddEvolution(otEvos, 33, 0, lycanrocSpecies, 1, 25);
                    if (slot >= 0)
                    {
                        report.RockruffUnified++;
                        RecordTouch(touched, ownTempoIdx, slot, EvolutionTweakCategory.RockruffUnify);
                    }
                }
            }
        }
    }

    private void ApplyFixInkay(
        EvolutionSet[] targetEvos,
        EvolutionTweakReport report,
        Dictionary<(int SpeciesIdx, int SlotIdx), EvolutionTweakCategory> touched)
    {
        for (int i = 0; i < targetEvos.Length; i++)
        {
            var evos = targetEvos[i]?.PossibleEvolutions;
            if (evos == null)
                continue;

            for (int k = 0; k < evos.Length; k++)
            {
                var v = evos[k];
                if (v.Method != 28) // Level Up with 3DS Upside Down
                    continue;

                int lvl = GetEvolutionLevel(v);
                if (lvl <= 0)
                    lvl = 30;
                SetLevelEvolution(v, lvl);
                report.InkayFixed++;
                RecordTouch(touched, i, k, EvolutionTweakCategory.FixInkay);
            }
        }
    }

    private void ApplyFixPartySpecies(
        EvolutionSet[] targetEvos,
        EvolutionTweakReport report,
        Dictionary<(int SpeciesIdx, int SlotIdx), EvolutionTweakCategory> touched)
    {
        for (int i = 0; i < targetEvos.Length; i++)
        {
            var evos = targetEvos[i]?.PossibleEvolutions;
            if (evos == null)
                continue;

            for (int k = 0; k < evos.Length; k++)
            {
                var v = evos[k];
                if (v.Method != 22) // Level Up with Party Species
                    continue;

                SetLevelEvolution(v, 35);
                report.PartyFixed++;
                RecordTouch(touched, i, k, EvolutionTweakCategory.PartySpecies);
            }
        }
    }

    private void ApplyRemoveDayNightRestrictions(
        EvolutionSet[] targetEvos,
        EvolutionTweakReport report,
        Dictionary<(int SpeciesIdx, int SlotIdx), EvolutionTweakCategory> touched)
    {
        for (int i = 0; i < targetEvos.Length; i++)
        {
            var evos = targetEvos[i]?.PossibleEvolutions;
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
                        RecordTouch(touched, i, idx, EvolutionTweakCategory.DayNight);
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
                        RecordTouch(touched, i, idx, EvolutionTweakCategory.DayNight);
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
                        RecordTouch(touched, i, idx, EvolutionTweakCategory.DayNight);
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
                        RecordTouch(touched, i, idx, EvolutionTweakCategory.DayNight);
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
                        RecordTouch(touched, i, idx, EvolutionTweakCategory.DayNight);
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
                int slot = TryAddEvolution(evos, pairMethod, item, species, form, 0);
                if (slot >= 0)
                {
                    report.DayNightConverted++;
                    RecordTouch(touched, i, slot, EvolutionTweakCategory.DayNight);
                }
            }
        }
    }

    private void ApplyCapEvolutionLevels(
        EvolutionSet[] targetEvos,
        int maxLevel,
        EvolutionTweakReport report,
        Dictionary<(int SpeciesIdx, int SlotIdx), EvolutionTweakCategory> touched)
    {
        int maxIntermediateLevel = (int)Math.Ceiling(0.75 * maxLevel);
        var hasFurtherEvos = new HashSet<int>();
        for (int s = 1; s < targetEvos.Length; s++)
        {
            var list = targetEvos[s]?.PossibleEvolutions;
            if (list != null && list.Any(e => e.Method != 0 && e.Method != 15 && e.Species > 0 && e.Species != s))
                hasFurtherEvos.Add(s);
        }

        var levelMethods = Config.Generation == 6 ? LevelThresholdMethodsGen6 : LevelThresholdMethodsGen7;
        int[] formByIdx = BuildFormByIndexMap(targetEvos.Length);

        for (int i = 0; i < targetEvos.Length; i++)
        {
            var evos = targetEvos[i]?.PossibleEvolutions;
            if (evos == null)
                continue;

            int parentForm = formByIdx[i];
            for (int k = 0; k < evos.Length; k++)
            {
                var v = evos[k];
                if (v.Method == 0 || v.Species <= 0 || !levelMethods.Contains(v.Method))
                    continue;

                int curLvl = GetEvolutionLevel(v);
                if (curLvl <= 0)
                    continue;

                int effectiveForm = v.Form >= 0 ? v.Form : parentForm;
                int targetCap = TargetStillEvolves(v.Species, effectiveForm, hasFurtherEvos) ? maxIntermediateLevel : maxLevel;
                if (curLvl > targetCap)
                {
                    SetLevelValueOnly(v, targetCap);
                    report.LevelsCapped++;
                    RecordTouch(touched, i, k, EvolutionTweakCategory.CapLevels);
                }
            }
        }
    }

    private int[] BuildFormByIndexMap(int length)
    {
        var formByIdx = new int[length];
        var personal = Config.Personal;
        if (personal == null)
            return formByIdx;

        int maxSpecies = Math.Min(Config.MaxSpeciesID, Math.Min(personal.Table.Length - 1, length - 1));
        for (int sp = 1; sp <= maxSpecies; sp++)
        {
            formByIdx[sp] = 0;
            int formeCount = personal[sp].FormeCount;
            for (int f = 1; f < formeCount; f++)
            {
                int idx = personal.GetFormIndex(sp, f);
                if (idx > 0 && idx < length)
                    formByIdx[idx] = f;
            }
        }
        return formByIdx;
    }

    private bool TargetStillEvolves(int species, int form, HashSet<int> hasFurtherEvos)
    {
        if (Config.Personal != null && form > 0)
        {
            int idx = Config.Personal.GetFormIndex(species, form);
            if (idx > 0)
                return hasFurtherEvos.Contains(idx);
        }
        return hasFurtherEvos.Contains(species);
    }

    private int FindMoveLearnLevel(int speciesIndex, int moveId, int fallbackLevel)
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
        return fallbackLevel;
    }

    public static string GetCategoryLabel(EvolutionTweakCategory cat) => cat switch
    {
        EvolutionTweakCategory.ImpossibleEvos => "Impossible / Trade Evo",
        EvolutionTweakCategory.MoveBasedEvos => "Move-Based Evo",
        EvolutionTweakCategory.CapLevels => "Level Cap",
        EvolutionTweakCategory.Friendship => "Friendship Threshold",
        EvolutionTweakCategory.FixInkay => "Inkay Upside-Down Fix",
        EvolutionTweakCategory.PartySpecies => "Party Species Fix",
        EvolutionTweakCategory.DayNight => "Day/Night Restriction",
        EvolutionTweakCategory.RockruffUnify => "Rockruff Unify (USUM)",
        _ => cat.ToString(),
    };

    private string FormatSlot(
        int method,
        int argument,
        int species,
        int form,
        int level,
        string[] speciesNames,
        string[] methodNames,
        string[] itemNames,
        string[] moveNames,
        string[] typeNames)
    {
        if (method == 0 || species <= 0)
            return "(Empty slot)";

        string methodName = SafeName(methodNames, method, $"Method {method}");
        string targetName = SafeName(speciesNames, species, $"#{species:000}");
        if (Config.Generation == 7 && form > 0)
            targetName += $" (Form {form})";

        string paramText = string.Empty;
        switch (method)
        {
            case 4:
            case >= 9 and <= 15:
            case 23:
            case 24:
            case 28:
            case 30:
            case 31:
            case 32:
            case 33:
            case 34:
            case 35:
            case 39:
            case 40:
            case 41:
            {
                int lvl = Config.Generation == 6 ? argument : level;
                paramText = lvl > 0 ? $" [Lv. {lvl}]" : string.Empty;
                break;
            }

            case 6:
            case 8:
            case 17:
            case 18:
            case 19:
            case 20:
            case 42:
                paramText = $" [{SafeName(itemNames, argument, $"Item {argument}")}]";
                break;

            case 21:
                paramText = $" [{SafeName(moveNames, argument, $"Move {argument}")}]";
                break;

            case 22:
                paramText = $" [{SafeName(speciesNames, argument, $"#{argument:000}")}]";
                break;

            case 16:
                paramText = $" [Beauty >= {argument}]";
                break;

            case 29:
                paramText = $" [{SafeName(typeNames, argument, $"Type {argument}")}]";
                break;

            case 36:
            case 37:
            case 38:
                paramText = level > 0 ? $" [Lv. {level}]" : string.Empty;
                break;
        }

        return $"{methodName}{paramText} -> {targetName}";
    }

    private static string SafeName(string[] table, int idx, string fallback) =>
        table != null && idx >= 0 && idx < table.Length && !string.IsNullOrWhiteSpace(table[idx])
            ? table[idx]
            : fallback;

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

    private static int TryAddEvolution(EvolutionMethod[] evos, int method, int argument, int species, int form, int level)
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
                return i;
            }
        }
        return -1;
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

    private int FindFriendshipPatchOffset(byte[] data)
    {
        byte[] tail = Config.Generation == 6 ? FriendshipTailGen6 : FriendshipTailGen7;
        int searchStart = 0x100001;
        while (searchStart <= data.Length - tail.Length)
        {
            int hit = Util.IndexOfBytes(data, tail, searchStart, 0);
            if (hit < 0)
                return -1;

            int offset = hit - 1;
            if (offset >= 0 && offset + 39 < data.Length
                && data[offset + 13] == 0x00 && data[offset + 14] == 0x50 && data[offset + 15] == 0xE3
                && data[offset + 37] == 0x00 && data[offset + 38] == 0x50 && data[offset + 39] == 0xE3)
            {
                return offset;
            }

            searchStart = hit + 1;
        }
        return -1;
    }

    public (bool Found, int CurrentValue, string Status) InspectFriendshipThreshold(string exeFSPath, int targetThreshold)
    {
        targetThreshold = Math.Clamp(targetThreshold, 1, 255);
        if (string.IsNullOrWhiteSpace(exeFSPath) || !Directory.Exists(exeFSPath))
            return (false, -1, "Skipped (ExeFS folder not available).");

        string codeBinPath = ExeFS.FindCodeBin(exeFSPath);
        if (string.IsNullOrEmpty(codeBinPath) || !File.Exists(codeBinPath))
            return (false, -1, "Skipped (code.bin not found in ExeFS).");

        byte[] data = File.ReadAllBytes(codeBinPath);
        if (data.Length % 0x200 != 0)
            return (false, -1, "Skipped (code.bin is compressed; decompress ExeFS first).");

        int offset = FindFriendshipPatchOffset(data);
        if (offset < 0)
            return (false, -1, "Skipped (friendship pattern not found in code.bin).");

        int current = data[offset];
        bool allMatch = data[offset] == (byte)targetThreshold
            && data[offset + 12] == (byte)targetThreshold
            && data[offset + 36] == (byte)targetThreshold;

        string status = allMatch
            ? $"Already set to {targetThreshold} in code.bin."
            : $"Will patch code.bin ({current} -> {targetThreshold}).";
        return (true, current, status);
    }

    public string ApplyFriendshipThresholdPatch(string exeFSPath, int targetThreshold) =>
        PatchFriendshipThreshold(exeFSPath, targetThreshold);

    private string PatchFriendshipThreshold(string exeFSPath, int targetThreshold)
    {
        targetThreshold = Math.Clamp(targetThreshold, 1, 255);
        if (string.IsNullOrWhiteSpace(exeFSPath) || !Directory.Exists(exeFSPath))
            return "Skipped (ExeFS folder not available).";

        string codeBinPath = ExeFS.FindCodeBin(exeFSPath);
        if (string.IsNullOrEmpty(codeBinPath) || !File.Exists(codeBinPath))
            return "Skipped (code.bin not found in ExeFS).";

        byte[] data = File.ReadAllBytes(codeBinPath);
        if (data.Length % 0x200 != 0)
            return "Skipped (code.bin is compressed; decompress ExeFS first).";

        int offset = FindFriendshipPatchOffset(data);
        if (offset < 0)
            return "Skipped (friendship pattern not found in code.bin).";

        int prevVal = data[offset];
        byte targetByte = (byte)targetThreshold;
        int patchedCount = 0;
        int[] subOffsets = [0, 12, 36];
        foreach (int rel in subOffsets)
        {
            if (data[offset + rel] != targetByte)
            {
                data[offset + rel] = targetByte;
                patchedCount++;
            }
        }

        if (patchedCount > 0)
        {
            File.WriteAllBytes(codeBinPath, data);
            return $"Patched code.bin ({patchedCount} thresholds: {prevVal} -> {targetThreshold}).";
        }

        return $"Already set to {targetThreshold} in code.bin.";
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
