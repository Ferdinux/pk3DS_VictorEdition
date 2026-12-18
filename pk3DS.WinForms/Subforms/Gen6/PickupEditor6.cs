using pk3DS.Core;
using pk3DS.Core.Randomizers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace pk3DS.WinForms;

public partial class PickupEditor6 : Form
{
    private ExclusionSyncController exclusionSync;

    public PickupEditor6()
    {
        InitializeComponent();
        if (Main.ExeFSPath == null) { WinFormsUtil.Alert("No exeFS code to load."); Close(); return; }
        codebin = Core.CTR.ExeFS.FindCodeBin(Main.ExeFSPath);
        if (codebin == null) { WinFormsUtil.Alert("No .code.bin detected."); Close(); return; }
        data = File.ReadAllBytes(codebin);
        if (data.Length % 0x200 != 0) { WinFormsUtil.Alert(".code.bin not decompressed. Aborting."); Close(); return; }
        offset = Util.IndexOfBytes(data, [0x1E, 0x28, 0x32, 0x3C, 0x46, 0x50, 0x5A, 0x5E, 0x62, 0x05, 0x0A, 0x0F, 0x14, 0x19, 0x1E, 0x23, 0x28, 0x2D, 0x32,
        ], 0x400000, 0) - 0x3A;
        itemlist[0] = "";
        SetupDGV();
        GetList();

        RandSettings.GetFormSettings(this, PNL_RandOptions.Controls);
        exclusionSync = ShopPickupUiHelper.CreatePickupSync(Main.Config, CHK_BanBad, CHK_BanOP, B_Exclusions);
        ShopPickupUiHelper.AttachPickupToolTips(new ToolTip(), CHK_BanBad, CHK_BanOP, B_Exclusions);

        origData = EditorSession.CloneBytes(data);
        session = EditorSession.AttachExisting(
            this,
            B_Save,
            B_Cancel,
            resetButton: null,
            hasChanges: HasUnsavedChanges,
            onSave: () =>
            {
                SetList();
                File.WriteAllBytes(codebin, data);
            },
            onReset: () =>
            {
                EditorSession.RestoreBytes(data, origData);
                GetList();
            },
            onDiscard: () => EditorSession.RestoreBytes(data, origData),
            onBeforeClose: () => RandSettings.SetFormSettings(this, PNL_RandOptions.Controls),
            saveTargetDescription: "Writes updated Pickup tables to ExeFS code.bin.");
    }

    private readonly EditorSession session;
    private readonly byte[] origData;

    private readonly string codebin;
    private readonly string[] itemlist = Main.Config.GetText(TextName.ItemNames);
    private readonly int offset = Main.Config.ORAS ? 0x004872FC : 0x004455A8;
    private readonly byte[] data;
    private int dataoffset;

    private void GetDataOffset()
    {
        dataoffset = offset; // reset
    }

    private void SetupDGV()
    {
        dgvCommon.Columns.Clear();
        dgvRare.Columns.Clear();
        var dgvIndex = new DataGridViewTextBoxColumn();
        {
            dgvIndex.HeaderText = "Index";
            dgvIndex.DisplayIndex = 0;
            dgvIndex.Width = 45;
            dgvIndex.ReadOnly = true;
            dgvIndex.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }
        var dgvMove = new DataGridViewComboBoxColumn();
        {
            dgvMove.HeaderText = "Item";
            dgvMove.DisplayIndex = 1;
            dgvMove.Items.AddRange(itemlist); // add only the Names

            dgvMove.Width = 133;
            dgvMove.FlatStyle = FlatStyle.Flat;
        }
        dgvCommon.Columns.Add(dgvIndex);
        dgvCommon.Columns.Add(dgvMove);
        dgvRare.Columns.Add((DataGridViewColumn)dgvIndex.Clone());
        dgvRare.Columns.Add((DataGridViewColumn)dgvMove.Clone());
    }

    private List<ushort> common = [];
    private List<ushort> rare = [];

    private void GetList()
    {
        common = [];
        rare = [];
        dgvCommon.Rows.Clear();
        dgvRare.Rows.Clear();

        GetDataOffset();
        for (int i = 0; i < 0x12; i++) // 0x12 Common
            common.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));
        for (int i = 0x12; i < 0x12 + 0xB; i++) // 0xB Rare
            rare.Add(BitConverter.ToUInt16(data, dataoffset + (2 * i)));

        ushort[] clist = [.. common];
        ushort[] rlist = [.. rare];
        for (int i = 0; i < clist.Length; i++)
        { dgvCommon.Rows.Add(); dgvCommon.Rows[i].Cells[0].Value = i.ToString(); dgvCommon.Rows[i].Cells[1].Value = itemlist[clist[i]]; }
        for (int i = 0; i < rlist.Length; i++)
        { dgvRare.Rows.Add(); dgvRare.Rows[i].Cells[0].Value = i.ToString(); dgvRare.Rows[i].Cells[1].Value = itemlist[rlist[i]]; }
    }

    private void SetList()
    {
        common = [];
        rare = [];
        for (int i = 0; i < 0x12; i++) // 0x12 Common
            common.Add((ushort)Array.IndexOf(itemlist, dgvCommon.Rows[i].Cells[1].Value));

        for (int i = 0x12; i < 0x12 + 0xB; i++) // 0xB Rare
            rare.Add((ushort)Array.IndexOf(itemlist, dgvRare.Rows[i - 0x12].Cells[1].Value));

        ushort[] clist = [.. common];
        ushort[] rlist = [.. rare];

        for (int i = 0; i < 0x12; i++)
            Array.Copy(BitConverter.GetBytes(clist[i]), 0, data, offset + (2 * i), 2);
        for (int i = 0x12; i < 0x12 + 0xB; i++)
            Array.Copy(BitConverter.GetBytes(rlist[i - 0x12]), 0, data, offset + (2 * i), 2);
    }

    private void B_Save_Click(object sender, EventArgs e)
    {
        session.RequestSave();
    }

    private void B_Cancel_Click(object sender, EventArgs e)
    {
        session.RequestCancel();
    }

    private bool HasUnsavedChanges()
    {
        SetList();
        return !EditorSession.BytesEqual(data, origData);
    }

    private void B_Exclusions_Click(object sender, EventArgs e)
    {
        exclusionSync.OpenDialog(this);
    }

    private void B_Randomize_Click(object sender, EventArgs e)
    {
        int[] validItems = [.. ShopPickupEnhancementEngine.BuildItemPool(
            Main.Config, banBadItems: false, banOpShopItems: false, banRegularShopItems: false, exclusionSync.ExcludedItems)];

        int ctr = 0;
        Util.Shuffle(validItems);
        for (int r = 0; r < dgvCommon.Rows.Count; r++)
        {
            dgvCommon.Rows[r].Cells[1].Value = itemlist[validItems[ctr++]];
            if (ctr < validItems.Length) continue;
            Util.Shuffle(validItems); ctr = 0;
        }
        for (int r = 0; r < dgvRare.Rows.Count; r++)
        {
            dgvRare.Rows[r].Cells[1].Value = itemlist[validItems[ctr++]];
            if (ctr < validItems.Length) continue;
            Util.Shuffle(validItems); ctr = 0;
        }
    }
}