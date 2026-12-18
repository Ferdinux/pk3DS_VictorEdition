using pk3DS.Core;
using pk3DS.Core.Randomizers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace pk3DS.WinForms;

public partial class MartEditor6 : Form
{
    public MartEditor6()
    {
        InitializeComponent();
        if (Main.ExeFSPath == null) { WinFormsUtil.Alert("No exeFS code to load."); Close(); return; }
        codebin = Core.CTR.ExeFS.FindCodeBin(Main.ExeFSPath);
        if (codebin == null) { WinFormsUtil.Alert("No .code.bin detected."); Close(); return; }
        data = File.ReadAllBytes(codebin);
        if (data.Length % 0x200 != 0) { WinFormsUtil.Alert(".code.bin not decompressed. Aborting."); Close(); return; }
        offset = GetDataOffset(data);
        itemlist[0] = "";
        SetupDGV();
        CB_Location.Items.AddRange(locations);
        CB_Location.SelectedIndex = 0;

        RandSettings.GetFormSettings(this, GB_RandOptions.Controls);
        exclusionSync = ShopPickupUiHelper.CreateShopSync(Main.Config, CHK_BanBad, CHK_BanOP, CHK_BanRegular, B_Exclusions);
        selectedMarts = MartSelectionStore.Load(MartSelectionKey, locations.Length, defaultSpecialStart: 10);
        UpdateSelectMartsButton();
        ShopPickupUiHelper.AttachMartToolTips(
            new ToolTip(),
            B_SelectMarts, CHK_BanBad, CHK_BanOP, CHK_BanRegular,
            CHK_GuaranteeEvo, CHK_GuaranteeX, B_Exclusions, B_CheapCandies);

        origData = EditorSession.CloneBytes(data);
        session = EditorSession.AttachExisting(
            this,
            B_Save,
            B_Cancel,
            resetButton: null,
            hasChanges: HasUnsavedChanges,
            onSave: () =>
            {
                if (entry > -1) SetList();
                File.WriteAllBytes(codebin, data);
            },
            onReset: () =>
            {
                EditorSession.RestoreBytes(data, origData);
                GetList();
            },
            onDiscard: () => EditorSession.RestoreBytes(data, origData),
            onBeforeClose: () =>
            {
                MartSelectionStore.Save(MartSelectionKey, selectedMarts);
                RandSettings.SetFormSettings(this, GB_RandOptions.Controls);
            },
            saveTargetDescription: "Writes updated Poké Mart inventories to ExeFS code.bin.");
    }

    private readonly EditorSession session;
    private readonly byte[] origData;

    private static int GetDataOffset(byte[] data)
    {
        byte[] vanilla =
        [
            0x00, 0x72, 0x6F, 0x6D, 0x3A, 0x2F, 0x44, 0x6C, 0x6C, 0x53, 0x74, 0x61, 0x72, 0x74, 0x4D, 0x65,
            0x6E, 0x75, 0x2E, 0x63, 0x72, 0x6F, 0x00,
        ];
        int offset = Util.IndexOfBytes(data, vanilla, 0x400000, 0);
        if (offset >= 0)
            return offset + vanilla.Length;

        byte[] patched =
        [
            0x00, 0x72, 0x6F, 0x6D, 0x32, 0x3A, 0x2F, 0x44, 0x6C, 0x6C, 0x53, 0x74, 0x61, 0x72, 0x74, 0x4D,
            0x65, 0x6E, 0x75, 0x2E, 0x63, 0x72, 0x6F, 0x00, 0xFF,
        ];
        offset = Util.IndexOfBytes(data, patched, 0x400000, 0);

        if (offset >= 0)
            return offset + patched.Length;

        return -1;
    }

    private readonly string codebin;
    private readonly string[] itemlist = Main.Config.GetText(TextName.ItemNames);
    private readonly byte[] data;
    private ExclusionSyncController exclusionSync;
    private HashSet<int> selectedMarts;
    private string MartSelectionKey => Main.Config.ORAS ? "MartEditor6_ORAS" : "MartEditor6_XY";

    private readonly byte[] entries = Main.Config.ORAS
        ?
        [
            3, 10, 14, 17, 18, 19, 19, 19, 19, // General
            1,
            9, 6, 4, 3, 8,
            8, 3, 3, 4,
            3, 6, 8,
            7, 4,
        ]
        :
        [
            2, 11, 14, 17, 18, 19, 19, 19, 19, // General
            1, // Unused
            4, 10, 3, 9, 1, 1, // Misc
            3, 3, // Balls
            5, 5, // TMs
            6, // Vitamins
            7, // Balls
            5, // TMs
            5, // TMs
            8, // Battle
            3, // Balls
        ];

    private readonly int offset;
    private int dataoffset;

    private readonly string[] locations = Main.Config.ORAS
        ?
        [
            "No Gym Badges [After Pokédex]", "1 Gym Badge", "2 Gym Badges", "3 Gym Badges", "4 Gym Badges", "5 Gym Badges", "6 Gym Badges", "7 Gym Badges", "8 Gym Badges",
            "No Gym Badges [Before Pokédex]",
            "Slateport Market [Incenses]", "Slateport Market [Vitamins]", "Slateport Market [TMs]", "Rustboro City [Poké Balls]", "Slateport City [X Items]",
            "Mauville City [TMs]", "Verdanturf Town [Poké Balls]", "Fallarbor Town [Poké Balls]", "Lavaridge Town [Herbs]",
            "Lilycove Dept Store, 2F Left [Run Away Items]", "Lilycove Dept Store, 3F Left [Vitamins]", "Lilycove Dept Store, 3F Right [X Items]",
            "Lilycove Dept Store, 4F Left [Offensive TMs]", "Lilycove Dept Store, 4F Right [Defensive TMs]",
        ]
        :
        [
            "No Gym Badges", "1 Gym Badge", "2 Gym Badges", "3 Gym Badges", "4 Gym Badges", "5 Gym Badges", "6 Gym Badges", "7 Gym Badges", "8 Gym Badges",
            "Unused",
            "Lumiose City [Herboriste]", "Lumiose City [Poké Ball Boutique]", "Lumiose City [Stone Emporium]", "Coumarine City [Incenses]", "Aquacorde Town [Poké Ball]", "Aquacorde Town [Potion]",
            "Lumiose City North Boulevard [Poké Balls]", "Cyllage City [Poké Balls]",
            "Shalour City [TMs]", "Lumiose City South Boulevard [TMs]",
            "Laverre City [Vitamins]",
            "Snowbelle City [Poké Balls]",
            "Kiloude City [TMs]",
            "Anistar City [TMs]",
            "Santalune City [X Items]",
            "Coumarine City [Poké Balls]",
        ];

    private void GetDataOffset(int index)
    {
        dataoffset = offset; // reset
        for (int i = 0; i < index; i++)
            dataoffset += 2 * entries[i];
    }

    private void SetupDGV()
    {
        var dgvIndex = new DataGridViewTextBoxColumn();
        {
            dgvIndex.HeaderText = "Index";
            dgvIndex.DisplayIndex = 0;
            dgvIndex.Width = 45;
            dgvIndex.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }
        var dgvItem = new DataGridViewComboBoxColumn();
        {
            dgvItem.HeaderText = "Item";
            dgvItem.DisplayIndex = 1;
            dgvItem.Items.AddRange(itemlist); // add only the Names

            dgvItem.Width = 135;
            dgvItem.FlatStyle = FlatStyle.Flat;
        }
        dgv.Columns.Add(dgvIndex);
        dgv.Columns.Add(dgvItem);
    }

    private int entry = -1;

    private void ChangeIndex(object sender, EventArgs e)
    {
        if (entry > -1) SetList();
        entry = CB_Location.SelectedIndex;
        GetList();
    }

    private void GetList()
    {
        dgv.Rows.Clear();
        int count = entries[entry];
        dgv.Rows.Add(count);
        GetDataOffset(entry);
        for (int i = 0; i < count; i++)
        {
            dgv.Rows[i].Cells[0].Value = i.ToString();
            dgv.Rows[i].Cells[1].Value = itemlist[BitConverter.ToUInt16(data, dataoffset + (2 * i))];
        }
    }

    private void SetList()
    {
        int count = dgv.Rows.Count;
        for (int i = 0; i < count; i++)
            Array.Copy(BitConverter.GetBytes((ushort)Array.IndexOf(itemlist, dgv.Rows[i].Cells[1].Value)), 0, data, dataoffset + (2 * i), 2);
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
        if (entry > -1) SetList();
        return !EditorSession.BytesEqual(data, origData);
    }

    private void UpdateSelectMartsButton()
    {
        B_SelectMarts.Text = $"Select Marts ({selectedMarts.Count}/{locations.Length})...";
    }

    private void B_SelectMarts_Click(object sender, EventArgs e)
    {
        using var dlg = new MartSelectionForm(locations, selectedMarts, specialStartIndex: 10);
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        selectedMarts = dlg.SelectedMartIndices;
        MartSelectionStore.Save(MartSelectionKey, selectedMarts);
        UpdateSelectMartsButton();
    }

    private void B_Exclusions_Click(object sender, EventArgs e)
    {
        exclusionSync.OpenDialog(this);
    }

    private void B_CheapCandies_Click(object sender, EventArgs e)
    {
        if (entry > -1) SetList();
        int[] targets = Main.Config.ORAS
            ? [0, 1, 2, 3, 4, 5, 6, 7, 8]
            : [1, 2, 3, 4, 5, 6, 7, 8, 24];

        int updated = ShopPickupEnhancementEngine.ApplyCheapRareCandiesInMemory(Main.Config, data, offset, entries, targets);
        GetList();
        WinFormsUtil.Alert($"Rare Candy price set to 10 Pokédollars and placed in {updated} main Poké Mart(s).", "Press Save to keep your changes.");
    }

    private void B_Randomize_Click(object sender, EventArgs e)
    {
        if (selectedMarts.Count == 0)
        {
            WinFormsUtil.Alert("No Poké Marts selected.", "Click 'Select Marts...' to choose at least one mart to randomize.");
            return;
        }

        if (entry > -1) SetList();

        var pool = ShopPickupEnhancementEngine.BuildItemPool(
            Main.Config, banBadItems: false, banOpShopItems: false, banRegularShopItems: false, exclusionSync.ExcludedItems);

        var modifiable = new List<(int Shop, int Slot)>();
        for (int i = 0; i < CB_Location.Items.Count; i++)
        {
            if (!selectedMarts.Contains(i))
                continue;
            GetDataOffset(i);
            for (int r = 0; r < entries[i]; r++)
            {
                int currentItem = BitConverter.ToUInt16(data, dataoffset + (2 * r));
                if (MartEditor7.BannedItems.Contains(currentItem))
                    continue;
                modifiable.Add((i, r));
            }
        }

        int[] generated = ShopPickupEnhancementEngine.GenerateShopItems(
            modifiable.Count, pool, CHK_GuaranteeEvo.Checked, CHK_GuaranteeX.Checked, Main.Config);

        for (int k = 0; k < modifiable.Count; k++)
        {
            var (shop, slot) = modifiable[k];
            GetDataOffset(shop);
            Array.Copy(BitConverter.GetBytes((ushort)generated[k]), 0, data, dataoffset + (2 * slot), 2);
        }

        GetList();
    }
}
