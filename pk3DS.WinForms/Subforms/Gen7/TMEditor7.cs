using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Linq;
using pk3DS.Core;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public partial class TMEditor7 : Form
{
    public TMEditor7()
    {
        InitializeComponent();
        if (Main.ExeFSPath == null) { WinFormsUtil.Alert("No exeFS code to load."); Close(); return; }
        codebin = Core.CTR.ExeFS.FindCodeBin(Main.ExeFSPath);
        if (codebin == null) { WinFormsUtil.Alert("No .code.bin detected."); Close(); return; }
        data = File.ReadAllBytes(codebin);
        if (data.Length % 0x200 != 0) { WinFormsUtil.Alert(".code.bin not decompressed. Aborting."); Close(); return; }
        offset = Util.IndexOfBytes(data, Signature, 0x400000, 0) + Signature.Length;
        if (Main.Config.USUM)
            offset += 0x22;
        movelist[0] = "";
        SetupDGV();
        GetList();
        RandSettings.GetFormSettings(this, Controls);

        origData = EditorSession.CloneBytes(data);
        origTms = [.. tms];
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
            onBeforeClose: () => RandSettings.SetFormSettings(this, Controls),
            saveTargetDescription: "Writes updated TM moves to ExeFS code.bin and updates item descriptions/palettes.");
    }

    private readonly EditorSession session;
    private readonly byte[] origData;
    private readonly ushort[] origTms;

    private static readonly byte[] Signature = [0x03, 0x40, 0x03, 0x41, 0x03, 0x42, 0x03, 0x43, 0x03]; // tail end of item::ITEM_CheckBeads
    private readonly string codebin;
    private readonly string[] movelist = Main.Config.GetText(TextName.MoveNames);
    private readonly int offset = 0x0059795A; // Default
    private readonly byte[] data;
    private int dataoffset;

    private void GetDataOffset()
    {
        dataoffset = offset; // reset
    }

    private void SetupDGV()
    {
        dgvTM.Columns.Clear();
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
    }

    private List<ushort> tms = [];

    private void GetList()
    {
        tms = [];
        dgvTM.Rows.Clear();

        GetDataOffset();
        for (int i = 0; i < 100; i++) // TMs stored sequentially
            tms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));

        ushort[] tmlist = [.. tms];
        for (int i = 0; i < tmlist.Length; i++)
        { dgvTM.Rows.Add(); dgvTM.Rows[i].Cells[0].Value = (i + 1).ToString(); dgvTM.Rows[i].Cells[1].Value = movelist[tmlist[i]]; }
    }

    private ushort[] ReadGrid()
    {
        dgvTM.EndEdit();
        var tmList = new ushort[dgvTM.Rows.Count];
        for (int i = 0; i < dgvTM.Rows.Count; i++)
            tmList[i] = (ushort)Math.Max(0, Array.IndexOf(movelist, dgvTM.Rows[i].Cells[1].Value));
        return tmList;
    }

    private bool HasUnsavedChanges()
    {
        if (codebin == null || data == null || data.Length % 0x200 != 0)
            return false;
        return !ReadGrid().SequenceEqual(origTms);
    }

    private void SaveChanges()
    {
        if (codebin == null || data == null || data.Length % 0x200 != 0)
            return;

        ushort[] tmlist = ReadGrid();
        tms = [.. tmlist];

        // Set TM/HM list in buffer
        for (int i = 0; i < 100; i++)
            Array.Copy(BitConverter.GetBytes(tmlist[i]), 0, data, offset + (2 * i), 2);

        // Set Move Text Descriptions back into Item Text Files for all ROM languages
        Main.Config.UpdateTMDescriptionsAllLanguages(tmlist);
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
        int[] randomMoves = Enumerable.Range(1, movelist.Length - 1).Select(i => i).ToArray();
        Util.Shuffle(randomMoves);

        int[] banned = [.. Legal.Z_Moves, .. new[] { 165, 464, 621 }];
        int ctr = 0;

        for (int i = 0; i < dgvTM.Rows.Count; i++)
        {
            int val = Array.IndexOf(movelist, dgvTM.Rows[i].Cells[1].Value);
            if (banned.Contains(val)) continue;
            while (banned.Contains(randomMoves[ctr])) ctr++;

            dgvTM.Rows[i].Cells[1].Value = movelist[randomMoves[ctr++]];
        }
    }

    internal static ushort[] GetTMHMList()
    {
        if (Main.ExeFSPath == null)
            return [];
        string codePath = Core.CTR.ExeFS.FindCodeBin(Main.ExeFSPath);
        if (codePath == null)
            return [];
        byte[] data = File.ReadAllBytes(codePath);
        int dataoffset = Util.IndexOfBytes(data, Signature, 0x400000, 0) + Signature.Length;
        if (data.Length % 0x200 != 0)
            return [];

        if (Main.Config.USUM)
            dataoffset += 0x22;
        List<ushort> tms = [];

        for (int i = 0; i < 100; i++) // TMs stored sequentially
            tms.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));
        return [.. tms];
    }
}