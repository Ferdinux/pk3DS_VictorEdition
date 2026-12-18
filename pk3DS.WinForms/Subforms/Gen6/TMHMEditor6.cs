using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Linq;
using pk3DS.Core;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public partial class TMHMEditor6 : Form
{
    public TMHMEditor6()
    {
        InitializeComponent();
        if (Main.ExeFSPath == null) { WinFormsUtil.Alert("No exeFS code to load."); Close(); return; }
        codebin = Core.CTR.ExeFS.FindCodeBin(Main.ExeFSPath);
        if (codebin == null) { WinFormsUtil.Alert("No .code.bin detected."); Close(); return; }
        data = File.ReadAllBytes(codebin);
        if (data.Length % 0x200 != 0) { WinFormsUtil.Alert(".code.bin not decompressed. Aborting."); Close(); return; }
        offset = Util.IndexOfBytes(data, Signature, 0x400000, 0) + 8;
        movelist[0] = "";
        SetupDGV();
        GetList();
        RandSettings.GetFormSettings(this, groupBox1.Controls);

        origData = EditorSession.CloneBytes(data);
        origTms = [.. tms];
        origHms = [.. hms];
        session = EditorSession.AttachBar(
            this,
            hasChanges: HasUnsavedChanges,
            onSave: SaveChanges,
            onReset: () =>
            {
                EditorSession.RestoreBytes(data, origData);
                GetList();
            },
            onDiscard: () => EditorSession.RestoreBytes(data, origData),
            onBeforeClose: () => RandSettings.SetFormSettings(this, groupBox1.Controls),
            saveTargetDescription: "Writes updated TM/HM moves to ExeFS code.bin and updates item descriptions/palettes.");
    }

    private readonly EditorSession session;
    private readonly byte[] origData;
    private readonly ushort[] origTms;
    private readonly ushort[] origHms;

    private static readonly byte[] Signature = [0xD4, 0x00, 0xAE, 0x02, 0xAF, 0x02, 0xB0, 0x02];
    private readonly string codebin;
    private readonly string[] movelist = Main.Config.GetText(TextName.MoveNames);
    private readonly int offset = Main.Config.ORAS ? 0x004A67EE : 0x00464796; // Default
    private readonly byte[] data;
    private int dataoffset;

    private void GetDataOffset()
    {
        dataoffset = offset; // reset
    }

    private void SetupDGV()
    {
        dgvTM.Columns.Clear(); dgvHM.Columns.Clear();
        var dgvIndex = new DataGridViewTextBoxColumn();
        {
            dgvIndex.HeaderText = "Index";
            dgvIndex.DisplayIndex = 0;
            dgvIndex.Width = 45;
            dgvIndex.ReadOnly = true;
            dgvIndex.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvIndex.SortMode = DataGridViewColumnSortMode.NotSortable;
        }
        var dgvMove = new DataGridViewComboBoxColumn();
        {
            dgvMove.HeaderText = "Move";
            dgvMove.DisplayIndex = 1;
            dgvMove.Items.AddRange(movelist); // add only the Names

            dgvMove.Width = 133;
            dgvMove.FlatStyle = FlatStyle.Flat;
            dgvIndex.SortMode = DataGridViewColumnSortMode.NotSortable;
        }
        dgvTM.Columns.Add(dgvIndex);
        dgvTM.Columns.Add(dgvMove);
        dgvHM.Columns.Add((DataGridViewColumn)dgvIndex.Clone());
        dgvHM.Columns.Add((DataGridViewColumn)dgvMove.Clone());
    }

    private List<ushort> tms = [];
    private List<ushort> hms = [];

    private void GetList()
    {
        tms = [];
        hms = [];
        dgvTM.Rows.Clear();
        dgvHM.Rows.Clear();

        GetDataOffset();
        for (int i = 0; i < 92; i++) // 1-92 TMs stored sequentially
            tms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));
        for (int i = 92; i < 92 + 5; i++)
            hms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));
        if (Main.Config.ORAS)
        {
            hms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * 97)));
            for (int i = 98; i < 106; i++)
                tms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));
            hms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * 106)));
        }
        else
        {
            for (int i = 97; i < 105; i++)
                tms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));
        }

        ushort[] tmlist = [.. tms];
        ushort[] hmlist = [.. hms];
        for (int i = 0; i < tmlist.Length; i++)
        { dgvTM.Rows.Add(); dgvTM.Rows[i].Cells[0].Value = (i + 1).ToString(); dgvTM.Rows[i].Cells[1].Value = movelist[tmlist[i]]; }
        for (int i = 0; i < hmlist.Length; i++)
        { dgvHM.Rows.Add(); dgvHM.Rows[i].Cells[0].Value = (i + 1).ToString(); dgvHM.Rows[i].Cells[1].Value = movelist[hmlist[i]]; }
    }

    private void ReadGrid(out ushort[] tmlist, out ushort[] hmlist)
    {
        dgvTM.EndEdit();
        dgvHM.EndEdit();
        var tmList = new ushort[dgvTM.Rows.Count];
        for (int i = 0; i < dgvTM.Rows.Count; i++)
            tmList[i] = (ushort)Math.Max(0, Array.IndexOf(movelist, dgvTM.Rows[i].Cells[1].Value));

        var hmList = new ushort[dgvHM.Rows.Count];
        for (int i = 0; i < dgvHM.Rows.Count; i++)
            hmList[i] = (ushort)Math.Max(0, Array.IndexOf(movelist, dgvHM.Rows[i].Cells[1].Value));

        tmlist = tmList;
        hmlist = hmList;
    }

    private bool HasUnsavedChanges()
    {
        if (codebin == null || data == null || data.Length % 0x200 != 0)
            return false;
        ReadGrid(out ushort[] curTms, out ushort[] curHms);
        return !curTms.SequenceEqual(origTms) || !curHms.SequenceEqual(origHms);
    }

    private void SaveChanges()
    {
        if (codebin == null || data == null || data.Length % 0x200 != 0)
            return;

        ReadGrid(out ushort[] tmlist, out ushort[] hmlist);
        tms = [.. tmlist];
        hms = [.. hmlist];

        // Set TM/HM list in buffer
        for (int i = 0; i < 92; i++)
            Array.Copy(BitConverter.GetBytes(tmlist[i]), 0, data, offset + (2 * i), 2);
        for (int i = 92; i < 92 + 5; i++)
            Array.Copy(BitConverter.GetBytes(hmlist[i - 92]), 0, data, offset + (2 * i), 2);
        if (Main.Config.ORAS)
        {
            Array.Copy(BitConverter.GetBytes(hmlist[5]), 0, data, offset + (2 * 97), 2);
            for (int i = 98; i < 106; i++)
                Array.Copy(BitConverter.GetBytes(tmlist[i - 6]), 0, data, offset + (2 * i), 2);
            Array.Copy(BitConverter.GetBytes(hmlist[6]), 0, data, offset + (2 * 106), 2);
        }
        else
        {
            for (int i = 97; i < 105; i++)
                Array.Copy(BitConverter.GetBytes(tmlist[i - 5]), 0, data, offset + (2 * i), 2);
        }

        // Set Move Text Descriptions back into Item Text Files for all ROM languages
        Main.Config.UpdateTMDescriptionsAllLanguages(tmlist, hmlist);
        if (CHK_UpdateTMPalettes.Checked)
            TMPaletteUpdater.UpdateTMPalettes(Main.Config, data, tmlist);
        File.WriteAllBytes(codebin, data);
    }

    private void Form_Closing(object sender, FormClosingEventArgs e)
    {
        // Handled cleanly by EditorSession.
    }

    private void B_RandomTM_Click(object sender, EventArgs e)
    {
        if (CHK_RandomizeHM.Checked && WinFormsUtil.Prompt(MessageBoxButtons.YesNo, "Randomizing HMs can halt story progression!", "Continue anyway?") != DialogResult.Yes) return;

        int[] randomMoves = Enumerable.Range(1, movelist.Length - 1).Select(i => i).ToArray();
        Util.Shuffle(randomMoves);

        int[] hm_xy = [015, 019, 057, 070, 127];
        int[] hm_ao = [.. hm_xy, .. new[] { 249, 291 }];
        int[] field = [148, 249, 290]; // TMs with field effects
        int[] banned = [165, 621]; // Struggle and Hyperspace Fury
        int ctr = 0;

        for (int i = 0; i < dgvTM.Rows.Count; i++)
        {
            // randomize all TMs
            if (CHK_RandomizeField.Checked)
            {
                while (banned.Contains(randomMoves[ctr])) ctr++;
                dgvTM.Rows[i].Cells[1].Value = movelist[randomMoves[ctr++]];
            }

            // randomize all TMs, no Field Moves
            else
            {
                int val = Array.IndexOf(movelist, dgvTM.Rows[i].Cells[1].Value);
                if (hm_xy.Contains(val) || hm_ao.Contains(val) || field.Contains(val)) continue; // skip banned moves
                while (hm_xy.Contains(randomMoves[ctr]) || hm_ao.Contains(randomMoves[ctr]) || field.Contains(randomMoves[ctr]) || banned.Contains(randomMoves[ctr])) ctr++;
                dgvTM.Rows[i].Cells[1].Value = movelist[randomMoves[ctr++]];
            }
        }

        if (CHK_RandomizeHM.Checked)
        {
            for (int j = 0; j < dgvHM.Rows.Count; j++)
            {
                while (banned.Contains(randomMoves[ctr])) ctr++;
                dgvHM.Rows[j].Cells[1].Value = movelist[randomMoves[ctr++]];
            }
        }
    }

    internal static void GetTMHMList(out ushort[] TMs, out ushort[] HMs)
    {
        TMs = [];
        HMs = [];
        if (Main.ExeFSPath == null) return;
        string codePath = Core.CTR.ExeFS.FindCodeBin(Main.ExeFSPath);
        if (codePath == null) return;
        byte[] data = File.ReadAllBytes(codePath);
        int dataoffset = Util.IndexOfBytes(data, Signature, 0x400000, 0) + 8;
        if (data.Length % 0x200 != 0) return;

        List<ushort> tms = [];
        List<ushort> hms = [];

        for (int i = 0; i < 92; i++) // 1-92 TMs stored sequentially
            tms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));
        for (int i = 92; i < 92 + 5; i++)
            hms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));
        if (Main.Config.ORAS)
        {
            hms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * 97)));
            for (int i = 98; i < 106; i++)
                tms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));
            hms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * 106)));
        }
        else
        {
            for (int i = 97; i < 105; i++)
                tms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));
        }

        TMs = [.. tms];
        HMs = [.. hms];
    }
}