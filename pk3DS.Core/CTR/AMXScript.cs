using System;
using System.Collections.Generic;
using System.IO;

namespace pk3DS.Core.CTR;

/// <summary>
/// Decompresses and recompresses 3DS AMX script binaries (used by Gen 6 map/item scripts).
/// </summary>
public sealed class AMXScript
{
    private const uint AmxMagic = 0x0A0AF1E0;

    private readonly ushort ptrOffset;
    private readonly ushort ptrCount;
    private readonly int scriptInstrStart;
    private readonly int scriptMovementStart;
    private readonly int finalOffset;
    private readonly int allocatedMemory;
    private readonly byte[] extraData;

    public byte[] DecData { get; set; }

    public AMXScript(byte[] encData)
    {
        ArgumentNullException.ThrowIfNull(encData);
        if (encData.Length < 0x1C)
            throw new InvalidDataException("AMX script data is too short.");

        int length = BitConverter.ToInt32(encData, 0x00);
        uint magic = BitConverter.ToUInt32(encData, 0x04);
        if (magic != AmxMagic)
            throw new InvalidDataException($"Invalid AMX magic: 0x{magic:X8}");
        if (length > encData.Length)
            throw new InvalidDataException($"AMX declared length ({length}) exceeds buffer length ({encData.Length}).");

        ptrOffset = BitConverter.ToUInt16(encData, 0x08);
        ptrCount = BitConverter.ToUInt16(encData, 0x0A);
        scriptInstrStart = BitConverter.ToInt32(encData, 0x0C);
        scriptMovementStart = BitConverter.ToInt32(encData, 0x10);
        finalOffset = BitConverter.ToInt32(encData, 0x14);
        allocatedMemory = BitConverter.ToInt32(encData, 0x18);

        int extraLen = scriptInstrStart - 0x1C;
        extraData = new byte[extraLen];
        if (extraLen > 0)
            Buffer.BlockCopy(encData, 0x1C, extraData, 0, extraLen);

        int compLen = length - scriptInstrStart;
        byte[] compressed = new byte[compLen];
        if (compLen > 0)
            Buffer.BlockCopy(encData, scriptInstrStart, compressed, 0, compLen);

        int decompLen = finalOffset - scriptInstrStart;
        DecData = DecompressBytes(compressed, decompLen);
    }

    public byte[] ToBytes()
    {
        byte[] compressed = CompressScript(DecData);
        int totalLength = 0x1C + extraData.Length + compressed.Length;

        using var ms = new MemoryStream(totalLength);
        using var bw = new BinaryWriter(ms);

        bw.Write(totalLength);
        bw.Write(AmxMagic);
        bw.Write(ptrOffset);
        bw.Write(ptrCount);
        bw.Write(scriptInstrStart);
        bw.Write(scriptMovementStart);
        bw.Write(finalOffset);
        bw.Write(allocatedMemory);
        bw.Write(extraData);
        bw.Write(compressed);

        return ms.ToArray();
    }

    private static byte[] DecompressBytes(byte[] data, int length)
    {
        byte[] code = new byte[length];
        int i = 0, j = 0, x = 0, f = 0;
        while (i < code.Length)
        {
            int b = data[f++];
            int v = b & 0x7F;
            if (++j == 1)
            {
                x = (v & 0x40) != 0 ? (-1 << 6) | v : v;
            }
            else
            {
                x = (x << 7) | (v & 0xFF);
            }

            if ((b & 0x80) != 0)
                continue;

            code[i++] = (byte)(x & 0xFF);
            code[i++] = (byte)((x >> 8) & 0xFF);
            code[i++] = (byte)((x >> 16) & 0xFF);
            code[i++] = (byte)((x >> 24) & 0xFF);
            j = 0;
        }
        return code;
    }

    private static byte[] CompressScript(byte[] data)
    {
        if (data == null || data.Length % 4 != 0)
            throw new InvalidDataException("AMX script payload must be 4-byte aligned.");

        using var ms = new MemoryStream(data.Length);
        var bytes = new List<byte>(5);

        for (int pos = 0; pos < data.Length; pos += 4)
        {
            bytes.Clear();
            int instructionTemp = BitConverter.ToInt32(data, pos);
            uint instruction = (uint)instructionTemp;
            bool sign = (instruction & 0x80000000u) != 0;
            uint shadow = (uint)(sign ? ~instructionTemp : instructionTemp);

            do
            {
                byte byteVal = (byte)(instruction & 0x7Fu);
                if (bytes.Count > 0)
                    byteVal |= 0x80;
                bytes.Add(byteVal);

                instruction >>= 7;
                shadow >>= 7;
            }
            while (shadow != 0);

            if (bytes.Count < 5)
            {
                int signBit = sign ? 0x40 : 0x00;
                if ((bytes[^1] & 0x40) != signBit)
                    bytes.Add((byte)(sign ? 0xFF : 0x80));
            }

            for (int k = bytes.Count - 1; k >= 0; k--)
                ms.WriteByte(bytes[k]);
        }

        return ms.ToArray();
    }
}
