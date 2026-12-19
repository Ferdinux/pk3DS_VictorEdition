using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using pk3DS.Core.Structures;
using pk3DS.Core.Structures.PersonalInfo;

namespace pk3DS.Core.Randomizers;

public class PersonalRandomizer : IRandomizer
{
    private readonly Random rnd = Util.Rand;

    private const int tmcount = 100;
    private const int eggGroupCount = 16;

    private readonly GameConfig Game;
    private readonly PersonalInfo[] Table;

    // Randomization Settings
    public int TypeCount;
    public bool ModifyCatchRate = true;
    public bool ModifyLearnsetTM = true;
    public bool ModifyLearnsetHM = true;
    public bool ModifyLearnsetTypeTutors = true;
    public bool ModifyLearnsetMoveTutors = true;
    public bool ModifyHeldItems = true;

    public bool ModifyAbilities = true;
    public bool AllowWonderGuard = true;
    public bool PreserveShedinjaWonderGuard = true;
    public bool EnsureTwoAbilities = true;
    public bool AbilitiesFollowEvolutions = true;
    public HashSet<int> CustomBannedAbilities { get; set; }

    public bool ModifyStats = true;
    public bool ShuffleStats = true;
    public decimal StatDeviation = 25;
    public bool[] StatsToRandomize = [true, true, true, true, true, true];

    public bool ModifyTypes = true;
    public decimal SameTypeChance = 50;
    public bool ModifyEggGroup = true;
    public decimal SameEggGroupChance = 50;

    //public bool Advanced { get; set; } = false;
    public bool TMInheritance { get; set; }
    public bool ModifyLearnsetSmartly { get; set; }
    public bool SmartTMCompatPreferSameType { get; set; } = true;
    public bool SmartTMCompatLevelUpSanity { get; set; } = true;
    public bool SmartTMCompatFollowEvos { get; set; } = true;

    public int ClassicTMHMPercent { get; set; } = 35;
    public int ClassicMoveTutorPercent { get; set; } = 30;
    public int ClassicTypeTutorPercent { get; set; } = 2;
    public int SmartSameTypePercent { get; set; } = 90;
    public int SmartNormalTypePercent { get; set; } = 50;
    public int SmartOtherTypePercent { get; set; } = 25;
    public int SmartTypeTutorSameTypePercent { get; set; } = 60;
    public int SmartTypeTutorOtherTypePercent { get; set; } = 5;
    public int FollowEvoNewTypePercent { get; set; } = 90;
    public int FollowEvoOtherPercent { get; set; } = 10;

    public ushort[] MoveIDsTMs { private get; set; }
    public ushort[] MoveIDsHMs { private get; set; }
    public ushort[] MoveIDsTypeTutors { private get; set; }
    public ushort[] MoveIDsSpecialTutors { private get; set; }
    public Move[] Moves => Game.Moves;
    public EvolutionSet[] Evos => Game.Evolutions;

    public PersonalRandomizer(PersonalInfo[] table, GameConfig game)
    {
        Game = game;
        Table = table;
        const string bannedPath = "bannedabilities.txt";
        if (File.Exists(bannedPath))
        {
            var data = File.ReadAllLines(bannedPath);
            var list = new List<int>(BannedAbilities);
            foreach (var line in data)
            {
                if (int.TryParse(line.Trim(), out int abilityId))
                    list.Add(abilityId);
            }
            BannedAbilities = list;
        }
    }

    public void Execute()
    {
        PrepareAbilityPool();
        var originalWonderGuardIndices = new HashSet<int>();
        if (PreserveShedinjaWonderGuard)
        {
            for (int i = 1; i < Table.Length; i++)
            {
                if (Table[i].Abilities.Contains(AbilityFilterCatalog.WonderGuardId))
                    originalWonderGuardIndices.Add(i);
            }
        }

        for (var i = 1; i < Table.Length; i++)
            Randomize(Table[i], i);

        if (ModifyAbilities && AbilitiesFollowEvolutions)
            PropagateAbilitiesUpEvolutions(Table, Evos, originalWonderGuardIndices);

        if ((SmartTMCompatFollowEvos || TMInheritance) && (ModifyLearnsetTM || ModifyLearnsetHM || ModifyLearnsetTypeTutors || ModifyLearnsetMoveTutors))
            PropagateMoveCompatUpEvolutions(Table, Evos);
    }

    private void PrepareAbilityPool()
    {
        const int WonderGuard = 25;
        int maxAbil = Game.Info.MaxAbilityID;
        var banned = CustomBannedAbilities != null
            ? new HashSet<int>(CustomBannedAbilities)
            : new HashSet<int>(BannedAbilities);
        if (!AllowWonderGuard)
            banned.Add(WonderGuard);

        var pool = new List<int>(maxAbil);
        for (int id = 1; id <= maxAbil; id++)
        {
            if (!banned.Contains(id))
                pool.Add(id);
        }

        if (pool.Count == 0)
        {
            for (int id = 1; id <= maxAbil; id++)
                pool.Add(id);
        }
        allowedAbilityPool = pool;
    }

    private List<int> allowedAbilityPool = [];

    private int[] BuildFormByIndexMap(PersonalInfo[] table)
    {
        var formByIdx = new int[table.Length];
        int maxSpecies = Math.Min(Game?.MaxSpeciesID ?? (table.Length - 1), table.Length - 1);
        for (int sp = 1; sp <= maxSpecies; sp++)
        {
            formByIdx[sp] = 0;
            int formeCount = table[sp].FormeCount;
            for (int f = 1; f < formeCount; f++)
            {
                int idx = table[sp].FormeIndex(sp, f);
                if (idx > 0 && idx < table.Length)
                    formByIdx[idx] = f;
            }
        }
        return formByIdx;
    }

    private bool[] BuildHasPreEvolutionMap(PersonalInfo[] table, EvolutionSet[] evos, int[] formByIdx)
    {
        var hasPreEvo = new bool[table.Length];
        if (evos == null)
            return hasPreEvo;

        for (int s = 1; s < table.Length && s < evos.Length; s++)
        {
            var list = evos[s]?.PossibleEvolutions;
            if (list == null)
                continue;
            int parentForm = formByIdx[s];
            foreach (var evo in list)
            {
                if (evo.Method == 0 || evo.Species <= 0 || evo.Species >= table.Length)
                    continue;
                int form = evo.Form >= 0 ? evo.Form : parentForm;
                int evoIdx = table[evo.Species].FormeIndex(evo.Species, form);
                if (evoIdx <= 0 || evoIdx >= table.Length)
                    evoIdx = evo.Species;
                if (evoIdx != s)
                    hasPreEvo[evoIdx] = true;
            }
        }
        return hasPreEvo;
    }

    private void PropagateAbilitiesUpEvolutions(PersonalInfo[] table, EvolutionSet[] evos, HashSet<int> originalWonderGuardIndices)
    {
        if (evos == null || evos.Length == 0)
            return;

        int[] formByIdx = BuildFormByIndexMap(table);
        bool[] hasPreEvo = BuildHasPreEvolutionMap(table, evos, formByIdx);
        var visited = new HashSet<int>();

        void Traverse(int fromIdx)
        {
            if (!visited.Add(fromIdx) || fromIdx <= 0 || fromIdx >= evos.Length || fromIdx >= table.Length)
                return;

            var list = evos[fromIdx]?.PossibleEvolutions;
            if (list == null)
                return;

            var srcAbils = table[fromIdx].Abilities;
            int parentForm = formByIdx[fromIdx];
            foreach (var evo in list)
            {
                if (evo.Method == 0 || evo.Species <= 0 || evo.Species >= table.Length)
                    continue;

                int targetForm = evo.Form >= 0 ? evo.Form : parentForm;
                int evoIdx = table[evo.Species].FormeIndex(evo.Species, targetForm);
                if (evoIdx <= 0 || evoIdx >= table.Length)
                    evoIdx = evo.Species;

                if (PreserveShedinjaWonderGuard && originalWonderGuardIndices.Contains(evoIdx))
                    continue;

                table[evoIdx].Abilities = (int[])srcAbils.Clone();
                Traverse(evoIdx);
            }
        }

        for (int i = 1; i < table.Length && i < evos.Length; i++)
        {
            if (!hasPreEvo[i])
                Traverse(i);
        }
    }

    private void PropagateMoveCompatUpEvolutions(PersonalInfo[] table, EvolutionSet[] evos)
    {
        if (evos == null || evos.Length == 0)
            return;

        int[] formByIdx = BuildFormByIndexMap(table);
        bool[] hasPreEvo = BuildHasPreEvolutionMap(table, evos, formByIdx);
        var visited = new HashSet<int>();

        void Traverse(int fromIdx)
        {
            if (!visited.Add(fromIdx) || fromIdx <= 0 || fromIdx >= evos.Length || fromIdx >= table.Length)
                return;

            var list = evos[fromIdx]?.PossibleEvolutions;
            if (list == null)
                return;

            var fromPi = table[fromIdx];
            int parentForm = formByIdx[fromIdx];
            foreach (var evo in list)
            {
                if (evo.Method == 0 || evo.Species <= 0 || evo.Species >= table.Length)
                    continue;

                int targetForm = evo.Form >= 0 ? evo.Form : parentForm;
                int evoIdx = table[evo.Species].FormeIndex(evo.Species, targetForm);
                if (evoIdx <= 0 || evoIdx >= table.Length)
                    evoIdx = evo.Species;

                var toPi = table[evoIdx];
                if (TMInheritance && !SmartTMCompatFollowEvos)
                {
                    toPi.TMHM = (bool[])fromPi.TMHM.Clone();
                }
                else
                {
                    InheritCompatibilityUpwards(fromPi, toPi, evoIdx);
                }

                Traverse(evoIdx);
            }
        }

        for (int i = 1; i < table.Length && i < evos.Length; i++)
        {
            if (!hasPreEvo[i])
                Traverse(i);
        }
    }

    private void InheritCompatibilityUpwards(PersonalInfo fromPi, PersonalInfo toPi, int toIdx)
    {
        HashSet<int> toLearnset = SmartTMCompatLevelUpSanity ? GetLearnsetMovesSet(toIdx) : null;

        if (ModifyLearnsetTM || ModifyLearnsetHM)
        {
            var fromTm = fromPi.TMHM;
            var toTm = toPi.TMHM;
            for (int j = 0; j < toTm.Length && j < fromTm.Length; j++)
            {
                bool isTm = j < tmcount;
                if ((isTm && !ModifyLearnsetTM) || (!isTm && !ModifyLearnsetHM))
                    continue;

                int moveId = isTm
                    ? (MoveIDsTMs != null && j < MoveIDsTMs.Length ? MoveIDsTMs[j] : 0)
                    : (MoveIDsHMs != null && (j - tmcount) < MoveIDsHMs.Length ? MoveIDsHMs[j - tmcount] : 0);

                if (fromTm[j] || (toLearnset != null && moveId > 0 && toLearnset.Contains(moveId)))
                {
                    toTm[j] = true;
                }
                else
                {
                    toTm[j] = RollFollowEvoBonus(fromPi, toPi, moveId);
                }
            }
            toPi.TMHM = toTm;
        }

        if (ModifyLearnsetTypeTutors)
        {
            var fromTt = fromPi.TypeTutors;
            var toTt = toPi.TypeTutors;
            for (int j = 0; j < toTt.Length && j < fromTt.Length; j++)
            {
                int moveId = MoveIDsTypeTutors != null && j < MoveIDsTypeTutors.Length ? MoveIDsTypeTutors[j] : 0;
                if (fromTt[j] || (toLearnset != null && moveId > 0 && toLearnset.Contains(moveId)))
                    toTt[j] = true;
            }
            toPi.TypeTutors = toTt;
        }

        if (ModifyLearnsetMoveTutors)
        {
            var fromSt = fromPi.SpecialTutors;
            var toSt = toPi.SpecialTutors;
            int flatIdx = 0;
            for (int g = 0; g < toSt.Length && g < fromSt.Length; g++)
            {
                for (int b = 0; b < toSt[g].Length && b < fromSt[g].Length; b++)
                {
                    int moveId = MoveIDsSpecialTutors != null && flatIdx < MoveIDsSpecialTutors.Length
                        ? MoveIDsSpecialTutors[flatIdx]
                        : 0;
                    flatIdx++;

                    if (fromSt[g][b] || (toLearnset != null && moveId > 0 && toLearnset.Contains(moveId)))
                    {
                        toSt[g][b] = true;
                    }
                    else
                    {
                        toSt[g][b] = RollFollowEvoBonus(fromPi, toPi, moveId);
                    }
                }
            }
            toPi.SpecialTutors = toSt;
        }
    }

    private bool IsNewlyGainedType(PersonalInfo fromPi, PersonalInfo toPi, int moveId)
    {
        if (moveId <= 0 || Moves == null || moveId >= Moves.Length)
            return false;

        int mvType = Moves[moveId].Type;
        return (toPi.Types[0] == mvType && !fromPi.Types.Contains(mvType))
            || (toPi.Types[1] == mvType && !fromPi.Types.Contains(mvType));
    }

    private bool RollFollowEvoBonus(PersonalInfo fromPi, PersonalInfo toPi, int moveId)
    {
        bool isNewType = SmartTMCompatPreferSameType && IsNewlyGainedType(fromPi, toPi, moveId);
        int chance = Math.Clamp(isNewType ? FollowEvoNewTypePercent : FollowEvoOtherPercent, 0, 100);
        return chance > 0 && rnd.Next(0, 100) < chance;
    }

    public void Randomize(PersonalInfo z, int index)
    {
        // Randomize Types BEFORE TM/Tutor compatibility so smart type matching uses the final types.
        if (ModifyTypes)
            RandomizeTypes(z);

        HashSet<int> learnsetMoves = SmartTMCompatLevelUpSanity ? GetLearnsetMovesSet(index) : null;

        if (ModifyLearnsetTM || ModifyLearnsetHM)
            RandomizeTMHM(z, learnsetMoves);
        if (ModifyLearnsetTypeTutors)
            RandomizeTypeTutors(z, index, learnsetMoves);
        if (ModifyLearnsetMoveTutors)
            RandomizeSpecialTutors(z, learnsetMoves);
        if (ModifyStats)
            RandomizeStats(z);
        if (ShuffleStats)
            RandomShuffledStats(z);
        if (ModifyAbilities)
            RandomizeAbilities(z);
        if (ModifyEggGroup)
            RandomizeEggGroups(z);
        if (ModifyHeldItems)
            RandomizeHeldItems(z);
        if (ModifyCatchRate)
            z.CatchRate = rnd.Next(3, 251); // Random Catch Rate between 3 and 250.
    }

    private HashSet<int> GetLearnsetMovesSet(int index)
    {
        var learnsets = Game?.Learnsets;
        if (learnsets == null || index <= 0 || index >= learnsets.Length)
            return null;

        var ls = learnsets[index];
        return ls?.Moves != null ? new HashSet<int>(ls.Moves.Where(m => m > 0)) : null;
    }

    private bool ShouldLearnMove(PersonalInfo z, int moveId, HashSet<int> learnsetMoves, int fallbackPercent, bool isSpecialTypeTutor = false)
    {
        if (SmartTMCompatLevelUpSanity && learnsetMoves != null && moveId > 0 && learnsetMoves.Contains(moveId))
            return true;

        if (!SmartTMCompatPreferSameType || moveId <= 0 || Moves == null || moveId >= Moves.Length)
        {
            int pct = Math.Clamp(fallbackPercent, 0, 100);
            return pct > 0 && rnd.Next(0, 100) < pct;
        }

        int mvType = Moves[moveId].Type;
        bool sameType = z.Types[0] == mvType || z.Types[1] == mvType;
        int prob = isSpecialTypeTutor
            ? (sameType ? SmartTypeTutorSameTypePercent : SmartTypeTutorOtherTypePercent)
            : (sameType ? SmartSameTypePercent : (mvType == 0 ? SmartNormalTypePercent : SmartOtherTypePercent));

        prob = Math.Clamp(prob, 0, 100);
        return prob > 0 && rnd.Next(0, 100) < prob;
    }

    private void RandomizeTMHM(PersonalInfo z, HashSet<int> learnsetMoves)
    {
        var tms = z.TMHM;

        if (ModifyLearnsetTM)
        {
            for (int j = 0; j < tmcount && j < tms.Length; j++)
            {
                int moveId = MoveIDsTMs != null && j < MoveIDsTMs.Length ? MoveIDsTMs[j] : 0;
                tms[j] = ShouldLearnMove(z, moveId, learnsetMoves, ClassicTMHMPercent);
            }
        }

        if (ModifyLearnsetHM)
        {
            for (int j = tmcount; j < tms.Length; j++)
            {
                int hmIdx = j - tmcount;
                int moveId = MoveIDsHMs != null && hmIdx < MoveIDsHMs.Length ? MoveIDsHMs[hmIdx] : 0;
                tms[j] = ShouldLearnMove(z, moveId, learnsetMoves, ClassicTMHMPercent);
            }
        }

        z.TMHM = tms;
    }

    private void RandomizeTypeTutors(PersonalInfo z, int index, HashSet<int> learnsetMoves)
    {
        var t = z.TypeTutors;
        for (int i = 0; i < t.Length; i++)
        {
            int moveId = MoveIDsTypeTutors != null && i < MoveIDsTypeTutors.Length ? MoveIDsTypeTutors[i] : 0;
            t[i] = ShouldLearnMove(z, moveId, learnsetMoves, ClassicTypeTutorPercent, isSpecialTypeTutor: true);
        }

        // Make sure Rayquaza and Mega Rayquaza can learn Dragon Ascent.
        if (!Game.XY && t.Length > 7)
        {
            int megaRayIdx = Game.Personal != null ? Game.Personal.GetFormIndex(384, 1) : -1;
            if (index == 384 || (megaRayIdx > 0 && index == megaRayIdx))
                t[7] = true;
        }

        z.TypeTutors = t;
    }

    private void RandomizeSpecialTutors(PersonalInfo z, HashSet<int> learnsetMoves)
    {
        var tutors = z.SpecialTutors;
        int flatIdx = 0;
        foreach (bool[] tutor in tutors)
        {
            for (int i = 0; i < tutor.Length; i++)
            {
                int moveId = MoveIDsSpecialTutors != null && flatIdx < MoveIDsSpecialTutors.Length
                    ? MoveIDsSpecialTutors[flatIdx]
                    : 0;
                tutor[i] = ShouldLearnMove(z, moveId, learnsetMoves, ClassicMoveTutorPercent);
                flatIdx++;
            }
        }

        z.SpecialTutors = tutors;
    }

    private void RandomizeAbilities(PersonalInfo z)
    {
        if (allowedAbilityPool.Count == 0)
            PrepareAbilityPool();

        var abils = z.Abilities;
        if (PreserveShedinjaWonderGuard && abils.Contains(AbilityFilterCatalog.WonderGuardId))
            return;

        int a1 = GetRandomAbility();
        int a2 = (EnsureTwoAbilities || rnd.Next(0, 2) == 0)
            ? GetRandomAbility(a1)
            : a1;
        int a3 = GetRandomAbility(a1, a2);

        if (abils.Length >= 3)
        {
            abils[0] = a1;
            abils[1] = a2;
            abils[2] = a3;
        }
        else
        {
            for (int i = 0; i < abils.Length; i++)
                abils[i] = i == 0 ? a1 : (i == 1 ? a2 : a3);
        }
        z.Abilities = abils;
    }

    private void RandomizeEggGroups(PersonalInfo z)
    {
        var egg = z.EggGroups;
        egg[0] = GetRandomEggGroup();
        if (rnd.Next(0, 100) < SameEggGroupChance)
        {
            egg[1] = egg[0];
        }
        else
        {
            do
            {
                egg[1] = GetRandomEggGroup();
            } while (eggGroupCount > 2 && egg[1] == egg[0]);
        }
        z.EggGroups = egg;
    }

    private void RandomizeHeldItems(PersonalInfo z)
    {
        var item = z.Items;
        for (int j = 0; j < item.Length; j++)
            item[j] = GetRandomHeldItem();
        z.Items = item;
    }

    private void RandomizeTypes(PersonalInfo z)
    {
        var t = z.Types;
        t[0] = GetRandomType();
        if (rnd.Next(0, 100) < SameTypeChance)
        {
            t[1] = t[0];
        }
        else
        {
            do
            {
                t[1] = GetRandomType();
            } while (TypeCount > 1 && t[1] == t[0]);
        }
        z.Types = t;
    }

    private void RandomizeStats(PersonalInfo z)
    {
        // Fiddle with Base Stats, don't muck with Shedinja.
        var stats = z.Stats;
        if (stats[0] == 1)
            return;
        for (int i = 0; i < stats.Length; i++)
        {
            if (!StatsToRandomize[i])
                continue;
            var l = Math.Min(255, (int)(stats[i] * (1 - (StatDeviation / 100))));
            var h = Math.Min(255, (int)(stats[i] * (1 + (StatDeviation / 100))));
            stats[i] = Math.Max(5, rnd.Next(l, h));
        }
        z.Stats = stats;
    }

    private static void RandomShuffledStats(PersonalInfo z)
    {
        // Fiddle with Base Stats, don't muck with Shedinja.
        var stats = z.Stats;
        if (stats[0] == 1)
            return;

        Util.Shuffle(stats);
        z.Stats = stats;
    }

    private int GetRandomType() => rnd.Next(0, TypeCount);
    private int GetRandomEggGroup() => rnd.Next(1, eggGroupCount);
    private int GetRandomHeldItem() => Game.Info.HeldItems[rnd.Next(1, Game.Info.HeldItems.Length)];
    private readonly IReadOnlyList<int> BannedAbilities = [];

    private int GetRandomAbility(int exclude1 = -1, int exclude2 = -1)
    {
        if (allowedAbilityPool.Count == 0)
            return 1;

        var candidates = allowedAbilityPool.Where(id => id != exclude1 && id != exclude2).ToList();
        if (candidates.Count == 0 && exclude1 > 0)
            candidates = allowedAbilityPool.Where(id => id != exclude1).ToList();
        if (candidates.Count == 0)
            candidates = allowedAbilityPool;

        return candidates[rnd.Next(candidates.Count)];
    }
}