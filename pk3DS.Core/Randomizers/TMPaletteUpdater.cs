using System;
using System.Collections.Generic;

namespace pk3DS.Core.Randomizers;

/// <summary>
/// Updates TM item icon palettes in Gen 6 and Gen 7 code.bin so each TM disc matches
/// the type color of its assigned move.
/// </summary>
public static class TMPaletteUpdater
{
    private static readonly byte[] Gen6ItemPalettesPrefix =
        [0x6F, 0x74, 0x61, 0x74, 0x65, 0x00, 0xFF, 0x92, 0x0A, 0x06, 0x3F];

    private static readonly byte[] Gen7ItemPalettesPrefix =
        [0x07, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x01, 0x00];

    private const int TmBlockOneCount = 92;   // TM01..TM92 -> items 328..419
    private const int TmBlockOneItemStart = 328;
    private const int TmBlockTwoCount = 3;    // TM93..TM95 -> items 618..620
    private const int TmBlockTwoItemStart = 618;
    private const int TmBlockThreeCount = 5;  // TM96..TM100 -> items 690..694
    private const int TmBlockThreeItemStart = 690;

    public static bool UpdateTMPalettes(GameConfig config, byte[] codeData, IReadOnlyList<ushort> tmMoves)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(codeData);
        ArgumentNullException.ThrowIfNull(tmMoves);

        if (config.Generation is not (6 or 7) || config.Moves == null)
            return false;

        byte[] prefix = config.Generation == 6 ? Gen6ItemPalettesPrefix : Gen7ItemPalettesPrefix;
        int pos = Util.IndexOfBytes(codeData, prefix, 0x400000, 0);
        if (pos < 0)
            pos = Util.IndexOfBytes(codeData, prefix, 0, 0);
        if (pos < 0)
            return false;

        int offsPals = pos + prefix.Length;
        bool isGen7 = config.Generation == 7;

        void WritePalette(int tmIndex, int itemId)
        {
            if (tmIndex >= tmMoves.Count)
                return;

            ushort moveId = tmMoves[tmIndex];
            int moveType = (moveId > 0 && moveId < config.Moves.Length) ? config.Moves[moveId].Type : -1;
            ushort pal = GetPaletteForType(moveType, isGen7);
            int targetOffset = offsPals + (itemId * 4);
            if (targetOffset >= 0 && targetOffset + 2 <= codeData.Length)
                BitConverter.GetBytes(pal).CopyTo(codeData, targetOffset);
        }

        for (int i = 0; i < TmBlockOneCount; i++)
            WritePalette(i, TmBlockOneItemStart + i);

        for (int i = 0; i < TmBlockTwoCount; i++)
            WritePalette(TmBlockOneCount + i, TmBlockTwoItemStart + i);

        for (int i = 0; i < TmBlockThreeCount; i++)
            WritePalette(TmBlockOneCount + TmBlockTwoCount + i, TmBlockThreeItemStart + i);

        return true;
    }

    public static ushort GetPaletteForType(int moveType, bool isGen7)
    {
        return moveType switch
        {
            0 => 312,  // Normal
            1 => 315,  // Fighting
            2 => 323,  // Flying
            3 => 313,  // Poison
            4 => 321,  // Ground
            5 => 319,  // Rock
            6 => 325,  // Bug
            7 => 322,  // Ghost
            8 => 324,  // Steel
            9 => 316,  // Fire
            10 => 317, // Water
            11 => 318, // Grass
            12 => 320, // Electric
            13 => 311, // Psychic
            14 => 314, // Ice
            15 => 310, // Dragon
            16 => 309, // Dark
            17 => isGen7 ? (ushort)555 : (ushort)546, // Fairy
            _ => 322,  // Fallback
        };
    }
}
