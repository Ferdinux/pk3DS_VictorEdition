using pk3DS.Core;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace pk3DS.WinForms;

public partial class ShinyRate : Form
{
    public ShinyRate()
    {
        InitializeComponent();
        if (Main.ExeFSPath == null) { WinFormsUtil.Alert("No exeFS code to load."); Close(); return; }
        codebin = Core.CTR.ExeFS.FindCodeBin(Main.ExeFSPath);
        if (codebin == null) { WinFormsUtil.Alert("No .code.bin detected."); Close(); return; }
        exefsData = File.ReadAllBytes(codebin);
        if (exefsData.Length % 0x200 != 0) { WinFormsUtil.Alert(".code.bin not decompressed. Aborting."); Close(); return; }

        // Load instruction set
        byte[] raw = Core.Properties.Resources.asm_mov;
        for (int i = 0; i < raw.Length; i += 4)
        {
            byte[] data = new byte[2];
            Array.Copy(raw, i + 2, data, 0, 2);
            InstructionList.Add(new Instruction(BitConverter.ToUInt16(raw, i), data));
        }

        // Fetch Offset
        byte[] pattern = [0x01, 0x50, 0x85, 0xE2, 0x05, 0x00, 0x50, 0xE1, 0xDE, 0xFF, 0xFF, 0xCA];
        offset = Util.IndexOfBytes(exefsData, pattern, 0, 0) - 4;
        if (offset < 0)
        {
            WinFormsUtil.Alert("Unable to find PID Generation routine.", "Closing.");
            Close();
            return;
        }
        if (exefsData[offset] != 0x23) // already patched
        {
            uint val = BitConverter.ToUInt16(exefsData, offset);
            var instruction = InstructionList.Find(z => z.ArgVal == val);
            if (instruction == null)
            {
                WinFormsUtil.Alert(".code.bin was modified externally.", "Existing value not loaded.");
            }
            else
            {
                WinFormsUtil.Alert(".code.bin was already patched for shiny rate.", "Loaded existing value.");
                NUD_Rerolls.Value = instruction.Value;
            }
            modified = true;
        }
        ChangeRerolls(null, null);

        CheckAlwaysShiny();

        origRerolls = (int)NUD_Rerolls.Value;
        origAlwaysShiny = CHK_EverythingShiny.Enabled && CHK_EverythingShiny.Checked;
        int extraW = B_Cancel.Width + 16;
        int shiftY = Math.Max(0, label1.Bottom + 8 - B_Save.Top);
        MaximumSize = Size.Empty;
        ClientSize = new Size(ClientSize.Width + extraW, ClientSize.Height + shiftY);
        if (MinimumSize.Width > 0)
            MinimumSize = new Size(MinimumSize.Width + extraW, MinimumSize.Height + shiftY);
        MaximumSize = new Size(Width, Height);
        session = EditorSession.AttachExisting(
            this,
            B_Save,
            B_Cancel,
            resetButton: null,
            hasChanges: () => (int)NUD_Rerolls.Value != origRerolls || (CHK_EverythingShiny.Enabled && CHK_EverythingShiny.Checked != origAlwaysShiny),
            onSave: () =>
            {
                WriteCodePatch();
                if (CHK_EverythingShiny.Enabled)
                    exefsData[alwaysIndex] = CHK_EverythingShiny.Checked ? (byte)0xEA : (byte)0x0A;
                File.WriteAllBytes(codebin, exefsData);
            },
            onReset: () =>
            {
                NUD_Rerolls.Value = origRerolls;
                if (CHK_EverythingShiny.Enabled)
                    CHK_EverythingShiny.Checked = origAlwaysShiny;
                ChangeRerolls(null, null);
            },
            saveTargetDescription: "Writes updated Shiny Rate patch to ExeFS code.bin.");
    }

    private readonly EditorSession session;
    private readonly int origRerolls;
    private readonly bool origAlwaysShiny;

    private readonly List<Instruction> InstructionList = [];
    private readonly bool modified;
    private readonly string codebin;
    private readonly int offset;
    private readonly byte[] exefsData;

    private class Instruction
    {
        public readonly int Value;
        private readonly byte[] Argument;
        public readonly ushort ArgVal;

        public Instruction(int val, byte[] arg)
        {
            Value = val;
            Argument = arg;
            ArgVal = BitConverter.ToUInt16(Argument, 0);
        }

        public byte[] Bytes
        {
            get
            {
                var bytes = new byte[] { 0, 0, 0xA0, 0xE3 };
                Argument.CopyTo(bytes, 0);
                return bytes;
            }
        }
    }

    private int alwaysIndex;

    private void CheckAlwaysShiny()
    {
        byte[] pattern = [0x00, 0x20, 0x22, 0xE0, 0x02, 0x30, 0x21, 0xE2, 0x03, 0x20, 0x92, 0xE1, 0x1C, 0x00, 0x00];
        int index = alwaysIndex = Util.IndexOfBytes(exefsData, pattern, 0, 0) + pattern.Length;

        if (index < 0)
        {
            CHK_EverythingShiny.Enabled = CHK_EverythingShiny.Visible = false;
            return;
        }

        bool original = exefsData[index] == 0x0A;
        bool always = exefsData[index] == 0xEA;

        if (!original && !always) // oh no
        {
            CHK_EverythingShiny.Enabled = CHK_EverythingShiny.Visible = false;
            return;
        }

        CHK_EverythingShiny.Checked = always;
    }

    private void B_Cancel_Click(object sender, EventArgs e) => session.RequestCancel();

    private void B_Save_Click(object sender, EventArgs e)
    {
        session.RequestSave();
    }

    private void ChangeRerolls(object sender, EventArgs e)
    {
        int count = (int)NUD_Rerolls.Value;
        const int bc = 4096;
        var pct = 1 - Math.Pow((float)(bc - 1) / bc, count);
        L_Overall.Text = $"~{pct:P}";
    }

    private void WriteCodePatch()
    {
        // Overwrite the "load input argument value for reroll count" so that it loads a constant value.
        // 23 00 D4 E5 is then replaced with the instruction MOV R0, $value
        // $value is the amount of PID rerolls to iterate for.

        int rerolls = (int)NUD_Rerolls.Value;
        if (rerolls > ushort.MaxValue)
            rerolls = ushort.MaxValue;
        // lazy precomputed table for MOV0 up to 9000, lol
        var instruction = InstructionList.Find(z => z.Value >= rerolls) ?? InstructionList[^1];
        byte[] data = instruction.Bytes;
        data.CopyTo(exefsData, offset);

        if (instruction.Value != rerolls)
            WinFormsUtil.Alert("Specified reroll count increased to the next highest supported value.", $"{rerolls} -> {instruction.Value}");
    }

    private void B_RestoreOriginal_Click(object sender, EventArgs e)
    {
        if (modified)
        {
            if (WinFormsUtil.Prompt(MessageBoxButtons.YesNo, "Restore original Shiny Rate in ExeFS code.bin?") != DialogResult.Yes)
                return;
            new byte[] { 0x23, 0x00, 0xD4, 0xE5 }.CopyTo(exefsData, offset);
            File.WriteAllBytes(codebin, exefsData);
            session.MarkSavedAndClose();
            return;
        }
        session.RequestCancel();
    }

    private void ChangePercent(object sender, EventArgs e)
    {
        var pct = NUD_Rate.Value;
        const int bc = 4096;

        var inv = (int)Math.Log(1 - ((float)pct / 100), (float)(bc - 1) / bc);
        if (pct == 0)
            pct = 0.00001m; // arbitrary nonzero
        L_RerollCount.Text = $"Count: {inv:0} = 1:{(int)(1 / (pct / 100))}";
    }
}