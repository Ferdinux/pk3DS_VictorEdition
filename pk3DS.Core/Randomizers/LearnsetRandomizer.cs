using pk3DS.Core.Structures;
using System;
using System.Collections.Generic;
using System.Linq;

namespace pk3DS.Core.Randomizers;

// https://twitter.com/Drayano60/status/807297858244411397
// ORAS: 10682 moves learned on levelup/birth.
// 5593 are STAB. 52.3% are STAB.
// Steelix learns the most @ 25 (so many level 1)!
// Move relearner ingame glitch fixed (52 tested), but keep below 75
public class LearnsetRandomizer : IRandomizer
{
    private readonly MoveRandomizer moverand;
    private readonly GameConfig Config;
    private readonly Learnset[] Learnsets;

    public LearnsetRandomizer(GameConfig config, Learnset[] sets)
    {
        Config = config;
        moverand = new MoveRandomizer(config);
        Learnsets = sets;
        STABPercent = 52.3m;
    }

    public bool Expand = true;
    public int ExpandTo = 25;
    public bool Spread = true;
    public int SpreadTo = 75;
    public bool STABFirst = true;
    public bool Learn4Level1 = false;
    public bool OrderByPower = true;

    public bool STAB { set => moverand.rSTAB = value; }
    public IList<int> BannedMoves { set => moverand.BannedMoves = value; }
    public decimal STABPercent { set => moverand.rSTABPercent = value; }

    public void Execute()
    {
        for (var i = 0; i < Learnsets.Length; i++)
            Randomize(Learnsets[i], i);
    }

    private void Randomize(Learnset set, int index)
    {
        int targetCount = Expand ? ExpandTo : set.Count;
        int evoCount = Config.Generation == 7 && set.Levels != null
            ? set.Levels.TakeWhile(lv => lv == 0).Count()
            : 0;
        if (evoCount >= targetCount)
            evoCount = 0;

        int[] moves = GetRandomMoves(targetCount, index, evoCount);
        int[] levels = GetRandomLevels(set, moves.Length, evoCount);

        if (Learn4Level1)
        {
            for (int i = evoCount; i < Math.Min(evoCount + 4, levels.Length); ++i)
                levels[i] = 1;
        }

        set.Moves = moves;
        set.Levels = levels;
    }

    private int[] GetRandomLevels(Learnset set, int count, int evoCount)
    {
        int[] levels = new int[count];
        if (count == 0)
            return levels;
        if (Spread)
        {
            for (int i = 0; i < evoCount; i++)
                levels[i] = 0;

            int levelUpCount = count - evoCount;
            levels[evoCount] = 1;
            decimal increment = SpreadTo / (decimal)levelUpCount;
            for (int i = 1; i < levelUpCount; i++)
                levels[evoCount + i] = Math.Max(1, (int)(i * increment));
            return levels;
        }
        if (levels.Length == set.Levels.Length)
            return set.Levels; // don't modify

        var exist = set.Levels;
        int copyLen = Math.Min(exist.Length, levels.Length);
        Array.Copy(exist, levels, copyLen);
        int lastlevel = copyLen > 0 ? Math.Max(1, exist[copyLen - 1]) : 0;
        for (int i = copyLen; i < levels.Length; i++)
            levels[i] = Math.Min(100, lastlevel + (i - copyLen + 1));

        return levels;
    }

    private int[] GetRandomMoves(int count, int index, int evoCount)
    {
        int[] moves = new int[count];
        if (count == 0)
            return moves;
        int firstMoveIdx = evoCount < count ? evoCount : 0;
        int firstMove = STABFirst ? moverand.GetRandomFirstMove(index) : MoveRandomizer.GetRandomFirstMoveAny();
        var rand = moverand.GetRandomLearnset(index, count - 1);

        // STAB Moves (if requested) come first; randomize the order of moves
        Util.Shuffle(rand);
        if (OrderByPower)
            moverand.ReorderMovesPower(rand);

        if (firstMoveIdx > 0)
            Array.Copy(rand, 0, moves, 0, firstMoveIdx);
        moves[firstMoveIdx] = firstMove;
        if (count - firstMoveIdx - 1 > 0)
            Array.Copy(rand, firstMoveIdx, moves, firstMoveIdx + 1, count - firstMoveIdx - 1);
        return moves;
    }

    public int[] GetHighPoweredMoves(int species, int form, int count = 4)
    {
        int index = Config.Personal.GetFormIndex(species, form);
        var moves = Learnsets[index].Moves.OrderByDescending(move => Config.Moves[move].Power).Distinct().Take(count).ToArray();
        Array.Resize(ref moves, count);
        return moves;
    }

    public int[] GetCurrentMoves(int species, int form, int level, int count = 4)
    {
        int i = Config.Personal.GetFormIndex(species, form);
        var moves = Learnsets[i].GetEncounterMoves(level);
        Array.Resize(ref moves, count);
        return moves;
    }
}