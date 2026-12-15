using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using pk3DS.Core.Structures;

namespace pk3DS.Core.Randomizers;

/// <summary>
/// Reads the current game's three starters and keeps each rival battle's starter slot
/// synchronized with the player's starter choice and level progression.
/// </summary>
public sealed class RivalStarterHandler
{
    public sealed record StarterStage(int Species, int Form, int MinLevel);
    private sealed record RivalAssignment(int StarterIndex, bool SlotZero);

    private static readonly int[] LevelBasedMethodsGen6 = [4, 9, 10, 11, 12, 13, 14, 23, 24, 28, 30, 31, 32, 33, 34];

    private static readonly Dictionary<int, int[]> MegaDictionaryXY = new()
    {
        { 003, [659] },
        { 006, [660, 678] },
        { 009, [661] },
        { 065, [679] },
        { 094, [656] },
        { 115, [675] },
        { 127, [671] },
        { 130, [676] },
        { 142, [672] },
        { 150, [662, 663] },
        { 181, [658] },
        { 212, [670] },
        { 214, [680] },
        { 229, [666] },
        { 248, [669] },
        { 257, [664] },
        { 282, [657] },
        { 303, [681] },
        { 306, [667] },
        { 308, [665] },
        { 310, [682] },
        { 354, [668] },
        { 359, [677] },
        { 380, [684] },
        { 381, [685] },
        { 445, [683] },
        { 448, [673] },
        { 460, [674] },
    };

    private static readonly Dictionary<int, int[]> MegaDictionaryAO = new()
    {
        { 015, [770] },
        { 018, [762] },
        { 080, [760] },
        { 208, [761] },
        { 254, [753] },
        { 260, [752] },
        { 302, [754] },
        { 319, [759] },
        { 323, [767] },
        { 334, [755] },
        { 362, [763] },
        { 373, [769] },
        { 376, [758] },
        { 428, [768] },
        { 475, [756] },
        { 531, [757] },
        { 719, [764] },
    };

    private static readonly HashSet<int> AllMegaStones = BuildAllMegaStoneSet();

    private readonly GameConfig config;
    private readonly Dictionary<int, int[]> megaDictionary;
    private readonly Dictionary<int, RivalAssignment> rivalAssignments;
    private readonly List<StarterStage>[] starterChains;

    public (int Species, int Form)[] Starters { get; }

    public RivalStarterHandler(GameConfig config, string romFSPath)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        Starters = ReadCurrentStarters(config, romFSPath);
        megaDictionary = BuildMegaDictionary(config);
        rivalAssignments = BuildRivalAssignments(config);
        starterChains = BuildStarterChains(config, Starters);
    }

    public static bool IsMegaStone(int itemId) => AllMegaStones.Contains(itemId);

    public static bool DoesSpeciesMatchMegaStone(int species, int itemId) =>
        (MegaDictionaryXY.TryGetValue(species, out int[] xyStones) && xyStones.Contains(itemId))
        || (MegaDictionaryAO.TryGetValue(species, out int[] aoStones) && aoStones.Contains(itemId));

    public IReadOnlyList<StarterStage> GetStarterChain(int starterIndex)
        => starterChains[starterIndex];

    public bool IsRivalTrainer(int trainerId) => rivalAssignments.ContainsKey(trainerId);

    public (int Species, int Form) ResolveStarterForLevel(int starterIndex, int level)
    {
        var chain = starterChains[starterIndex];
        var chosen = chain[0];
        for (int i = 1; i < chain.Count; i++)
        {
            if (level >= chain[i].MinLevel)
                chosen = chain[i];
            else
                break;
        }
        return (chosen.Species, chosen.Form);
    }

    public bool ApplyToGen6Trainer(
        int trainerId,
        TrainerData6 trainer,
        int originalTeamCount,
        bool originallyHadMega,
        MoveRandomizer moveRand,
        LearnsetRandomizer learnRand,
        bool rMove,
        bool rNoMove,
        bool rMetronome,
        bool rForceHighPower,
        int rForceHighPowerLevel,
        bool canItems = true)
    {
        if (!rivalAssignments.TryGetValue(trainerId, out var assignment) || trainer.Team == null || trainer.Team.Length == 0)
            return false;

        // Extra Pokémon added via team-size rules are inserted before the last slot to keep the ace/starter last.
        int slotIndex = assignment.SlotZero
            ? 0
            : trainer.Team.Length - 1;

        var pk = trainer.Team[slotIndex];
        var (species, form) = ResolveStarterForLevel(assignment.StarterIndex, pk.Level);
        pk.Species = (ushort)species;
        pk.Form = (ushort)form;

        if (canItems)
        {
            if (originallyHadMega && megaDictionary.TryGetValue(species, out int[] stones) && stones.Length > 0)
            {
                trainer.Item = true;
                pk.Item = (ushort)stones[Util.Rand.Next(stones.Length)];
                pk.Form = 0; // Mega form triggers in battle from holding the Mega Stone
            }
            else if (IsMegaStone(pk.Item) && !DoesSpeciesMatchMegaStone(species, pk.Item))
            {
                pk.Item = 0;
            }
        }

        if (rMove)
        {
            var moves = moveRand.GetRandomMoveset(pk.Species, 4);
            for (int m = 0; m < 4; m++)
                pk.Moves[m] = (ushort)moves[m];
        }
        else if (rNoMove)
        {
            trainer.Moves = true;
            var moves = learnRand.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4);
            for (int m = 0; m < 4; m++)
                pk.Moves[m] = (ushort)moves[m];
        }
        else if (rMetronome)
        {
            trainer.Moves = true;
            pk.Moves = [118, 0, 0, 0];
        }
        else if (trainer.Moves)
        {
            // "Don't Modify" with custom trainer moves enabled: refresh to valid level-up moves
            // so the replaced starter does not keep the original starter's moveset.
            var moves = learnRand.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4);
            for (int m = 0; m < 4; m++)
                pk.Moves[m] = (ushort)moves[m];
        }

        if (rForceHighPower && pk.Level >= rForceHighPowerLevel)
        {
            trainer.Moves = true;
            var moves = learnRand.GetHighPoweredMoves(pk.Species, pk.Form, 4);
            for (int m = 0; m < 4; m++)
                pk.Moves[m] = (ushort)moves[m];
        }

        return true;
    }

    public bool ApplyToGen7Trainer(
        int trainerId,
        TrainerData7 trainer,
        int originalTeamCount,
        bool originallyHadMega,
        MoveRandomizer moveRand,
        LearnsetRandomizer learnRand,
        int moveModeIndex,
        bool forceHighPower,
        int forceHighPowerLevel,
        bool canItems = true)
    {
        if (!rivalAssignments.TryGetValue(trainerId, out var assignment) || trainer.Pokemon == null || trainer.Pokemon.Count == 0)
            return false;

        // Extra Pokémon added via team-size rules are inserted before the last slot to keep the ace/starter last.
        int slotIndex = assignment.SlotZero
            ? 0
            : trainer.Pokemon.Count - 1;

        var pk = trainer.Pokemon[slotIndex];
        var (species, form) = ResolveStarterForLevel(assignment.StarterIndex, pk.Level);
        pk.Species = species;
        pk.Form = form;

        if (canItems)
        {
            if (originallyHadMega && megaDictionary.TryGetValue(species, out int[] stones) && stones.Length > 0)
            {
                pk.Item = stones[Util.Rand.Next(stones.Length)];
                pk.Form = 0;
            }
            else if ((IsMegaStone(pk.Item) && !DoesSpeciesMatchMegaStone(species, pk.Item))
                || (SensibleHeldItemPicker.IsSpeciesSpecificZCrystal(pk.Item) && !SensibleHeldItemPicker.DoesSpeciesMatchSpecificZCrystal(species, form, pk.Item)))
            {
                pk.Item = 0;
            }
        }

        pk.Moves = moveModeIndex switch
        {
            1 => moveRand.GetRandomMoveset(pk.Species, 4),
            2 => learnRand.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4),
            3 => [118, 0, 0, 0],
            _ => pk.Moves.Any(m => m != 0)
                ? learnRand.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4)
                : pk.Moves,
        };

        if (forceHighPower && pk.Level >= forceHighPowerLevel)
            pk.Moves = learnRand.GetHighPoweredMoves(pk.Species, pk.Form, 4);

        if (moveModeIndex > 1 || (moveModeIndex == 0 && pk.Moves.Any(m => m != 0)))
        {
            var moves = pk.Moves;
            if (moveRand.SanitizeMovesetForBannedMoves(moves, pk.Species))
                pk.Moves = moves;
        }

        return true;
    }

    public static (int Species, int Form)[] ReadCurrentStarters(GameConfig config, string romFSPath)
    {
        if (config.Generation == 6)
        {
            int[] fallback = config.ORAS ? [252, 255, 258] : [650, 653, 656];
            if (!string.IsNullOrEmpty(romFSPath))
            {
                string croPath = Path.Combine(romFSPath, "DllPoke3Select.cro");
                if (File.Exists(croPath))
                {
                    byte[] data = File.ReadAllBytes(croPath);
                    if (data.Length >= 0xBC)
                    {
                        int offset = BitConverter.ToInt32(data, 0xB8) + (config.ORAS ? 0 : 0x10);
                        if (offset >= 0 && offset + (2 * 0x54) + 2 <= data.Length)
                        {
                            var result = new (int Species, int Form)[3];
                            bool valid = true;
                            for (int i = 0; i < 3; i++)
                            {
                                int sp = BitConverter.ToUInt16(data, offset + (i * 0x54));
                                if (sp <= 0 || sp > config.MaxSpeciesID)
                                {
                                    valid = false;
                                    break;
                                }
                                result[i] = (sp, 0);
                            }
                            if (valid)
                                return result;
                        }
                    }
                }
            }
            return [(fallback[0], 0), (fallback[1], 0), (fallback[2], 0)];
        }
        else
        {
            int[] fallback = [722, 725, 728];
            try
            {
                var staticGarc = config.GetGARCData("encounterstatic");
                if (staticGarc.Files.Length > 0 && staticGarc.Files[0].Length >= 3 * 0x14)
                {
                    byte[] file0 = staticGarc.Files[0];
                    var result = new (int Species, int Form)[3];
                    bool valid = true;
                    for (int i = 0; i < 3; i++)
                    {
                        int entryOffset = i * 0x14;
                        int sp = BitConverter.ToUInt16(file0, entryOffset);
                        int form = file0[entryOffset + 2];
                        if (sp <= 0 || sp > config.MaxSpeciesID)
                        {
                            valid = false;
                            break;
                        }
                        result[i] = (sp, form);
                    }
                    if (valid)
                        return result;
                }
            }
            catch
            {
                // Fall back to default Gen 7 starters if GARC cannot be read.
            }
            return [(fallback[0], 0), (fallback[1], 0), (fallback[2], 0)];
        }
    }

    private static List<StarterStage>[] BuildStarterChains(GameConfig config, (int Species, int Form)[] starters)
    {
        var chains = new List<StarterStage>[3];
        for (int s = 0; s < 3; s++)
        {
            var chain = new List<StarterStage> { new(starters[s].Species, starters[s].Form, 1) };
            var visited = new HashSet<int> { starters[s].Species };

            int currentSpecies = starters[s].Species;
            int currentForm = starters[s].Form;
            int prevMinLevel = 1;

            for (int step = 0; step < 2; step++)
            {
                int evoIndex = config.Generation == 6
                    ? currentSpecies
                    : config.Personal[currentSpecies].FormeIndex(currentSpecies, currentForm);

                if (evoIndex <= 0 || evoIndex >= config.Evolutions.Length)
                    break;

                var evos = config.Evolutions[evoIndex]?.PossibleEvolutions;
                if (evos == null)
                    break;

                var candidates = new List<(int Species, int Form, int MinLevel)>();
                foreach (var evo in evos)
                {
                    if (evo.Method is 0 or 15) // None or Shedinja extra spawn
                        continue;
                    if (evo.Species <= 0 || evo.Species > config.MaxSpeciesID || visited.Contains(evo.Species))
                        continue;

                    int reqLevel;
                    int nextForm;
                    if (config.Generation == 6)
                    {
                        bool isLevelBased = LevelBasedMethodsGen6.Contains(evo.Method) && evo.Argument is > 0 and <= 100;
                        reqLevel = isLevelBased
                            ? evo.Argument
                            : step == 0 ? 30 : 36;
                        nextForm = 0;
                    }
                    else
                    {
                        reqLevel = evo.Level > 0
                            ? evo.Level
                            : step == 0 ? 30 : 36;
                        nextForm = evo.Form >= 0 ? evo.Form : currentForm;
                    }

                    reqLevel = Math.Max(prevMinLevel, reqLevel);
                    candidates.Add((evo.Species, nextForm, reqLevel));
                }

                if (candidates.Count == 0)
                    break;

                var pick = candidates.Count == 1
                    ? candidates[0]
                    : candidates[Util.Rand.Next(candidates.Count)];

                chain.Add(new StarterStage(pick.Species, pick.Form, pick.MinLevel));
                visited.Add(pick.Species);
                currentSpecies = pick.Species;
                currentForm = pick.Form;
                prevMinLevel = pick.MinLevel;
            }

            chains[s] = chain;
        }

        return chains;
    }

    private static Dictionary<int, RivalAssignment> BuildRivalAssignments(GameConfig config)
    {
        var map = new Dictionary<int, RivalAssignment>();

        void AddGroup(int[] baseIds, int[] starterIndices, bool slotZero)
        {
            foreach (int baseId in baseIds)
            {
                for (int offset = 0; offset < 3; offset++)
                    map[baseId + offset] = new RivalAssignment(starterIndices[offset], slotZero);
            }
        }

        if (config.XY)
        {
            // Serena & Calem carry the starter weak to the rival? In XY they pick strong vs player:
            // offset +0 = Starters[1] (Fennekin), +1 = Starters[2] (Froakie), +2 = Starters[0] (Chespin).
            AddGroup([596, 575, 581, 578, 584, 607, 587, 590, 593, 599], [1, 2, 0], slotZero: false);
            AddGroup([435, 130, 329, 184, 332, 604, 335, 338, 341, 519], [1, 2, 0], slotZero: false);
            // Shauna picks weak vs player: +0 = Starters[2], +1 = Starters[0], +2 = Starters[1].
            AddGroup([137, 321], [2, 0, 1], slotZero: false);
        }
        else if (config.ORAS)
        {
            // Brendan & May pick strong vs player in ORAS, ordered +0 = [0], +1 = [1], +2 = [2].
            AddGroup([1, 289, 674, 292, 527, 699], [0, 1, 2], slotZero: false);
            AddGroup([4, 295, 677, 298, 530, 906], [0, 1, 2], slotZero: false);
        }
        else if (config.USUM)
        {
            // Hau picks weak vs player (+0 = [2], +1 = [0], +2 = [1]).
            // Early/mid Hau fights keep the starter in slot 0; others use the original last slot.
            AddGroup([12, 76, 217], [2, 0, 1], slotZero: true);
            AddGroup([491, 9, 82, 438, 220, 447, 450, 494, 356], [2, 0, 1], slotZero: false);
            // Kukui Champion fight uses the remaining starter (+0 = [1], +1 = [2], +2 = [0]).
            AddGroup([477], [1, 2, 0], slotZero: false);
        }
        else // Sun / Moon
        {
            AddGroup([12, 76, 217], [2, 0, 1], slotZero: true);
            AddGroup([6, 9, 82, 438, 220, 447, 450, 482, 356], [2, 0, 1], slotZero: false);
            AddGroup([477], [1, 2, 0], slotZero: false);
        }

        return map;
    }

    private static Dictionary<int, int[]> BuildMegaDictionary(GameConfig config)
    {
        if (config.XY)
            return new Dictionary<int, int[]>(MegaDictionaryXY);

        return MegaDictionaryAO.Concat(MegaDictionaryXY)
            .ToDictionary(pair => pair.Key, pair => pair.Value);
    }

    private static HashSet<int> BuildAllMegaStoneSet()
    {
        var set = new HashSet<int>();
        foreach (int[] stones in MegaDictionaryXY.Values)
            set.UnionWith(stones);
        foreach (int[] stones in MegaDictionaryAO.Values)
            set.UnionWith(stones);
        return set;
    }
}
