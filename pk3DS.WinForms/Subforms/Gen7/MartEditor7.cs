using pk3DS.Core;
using pk3DS.Core.Randomizers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace pk3DS.WinForms;

public partial class MartEditor7 : Form
{
    private readonly EditorSession session;
    private readonly byte[] origData;
    private readonly string CROPath = Path.Combine(Main.RomFSPath, "Shop.cro");
    private ExclusionSyncController exclusionSync;
    private HashSet<int> selectedMarts;
    private const string MartSelectionKey = "MartEditor7";

    public MartEditor7()
    {
        if (!File.Exists(CROPath))
        {
            WinFormsUtil.Error("CRO does not exist! Closing.", CROPath);
            Close();
            return;
        }
        InitializeComponent();

        data = File.ReadAllBytes(CROPath);
        offset = Util.IndexOfBytes(data, Signature, 0x5000, 0) + Signature.Length;
        offsetBP = Util.IndexOfBytes(data, BPSignature, 0x5000, 0) + BPSignature.Length;

        itemlist[0] = "";
        SetupDGV();
        CB_Location.Items.AddRange(locations);
        CB_LocationBP.Items.AddRange(locationsBP);
        CB_Location.SelectedIndex = 0;
        CB_LocationBP.SelectedIndex = 0;

        RandSettings.GetFormSettings(this, GB_RandOptions.Controls);
        exclusionSync = ShopPickupUiHelper.CreateShopSync(Main.Config, CHK_BanBad, CHK_BanOP, CHK_BanRegular, B_Exclusions);
        selectedMarts = MartSelectionStore.Load(MartSelectionKey, locations.Length, defaultSpecialStart: 8);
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
                if (entryBP > -1) SetListBP();
                File.WriteAllBytes(CROPath, data);
            },
            onReset: () =>
            {
                EditorSession.RestoreBytes(data, origData);
                GetList();
                GetListBP();
            },
            onDiscard: () => EditorSession.RestoreBytes(data, origData),
            onBeforeClose: () =>
            {
                MartSelectionStore.Save(MartSelectionKey, selectedMarts);
                RandSettings.SetFormSettings(this, GB_RandOptions.Controls);
            },
            saveTargetDescription: "Writes updated Poké Mart and BP shop inventories to Shop.cro.");
    }

    private readonly string[] itemlist = Main.Config.GetText(TextName.ItemNames);
    private readonly byte[] data;

    #region Tables
    private readonly byte[] Signature = // Leadup to the Shop Data, the shop arrays are the 3rd data array in the rodata section.
    [
        0x2D, 0x00, 0x00, 0x00, 0x3B, 0x00, 0x00, 0x00, 0x2F, 0x00, 0x00, 0x00, 0x3D, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0x00, 0x00, 0x00, 0x00,
        0x10, 0x00, 0x00, 0x00, 0x0E, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00,
    ];

    private readonly byte[] BPSignature = // 2 arrays after the regular shops, the BP shops start. Skip over the second one to get BP offset.
    [
        0x09, 0x0B, 0x0D, 0x0F, 0x11, 0x13, 0x14, 0x15, 0x09, 0x04, 0x08, 0x0C, 0x05, 0x04, 0x0B, 0x03,
        0x0A, 0x06, 0x0A, 0x06, 0x04, 0x05, 0x07, 0x01,
    ];

    private readonly byte[] entries =
    [
        9, 11, 13, 15, 17, 19, 20, 21, // Regular Mart
        9, // KoniKoni Incense
        4, // KoniKoni Herb
        8, // Hau'oli Battle
        12, // Route 2
        5, // Heahea
        4, // Royal Avenue
        11, // Route 8
        3, // Paniola
        10, // Malie TMs
        6, // Mount Hokulani
        10, // Seafolk TM
        6, // KoniKoni TM
        4, // KoniKoni Jewelry
        5, // Thrifty 1
        7, // Thrifty 2
        1, // Thrifty 3 (Souvenir)
    ];

    private readonly string[] locations =
    [
        "No Trials", "1 Trial", "2 Trials", "3 Trials", "4 Trials", "5 Trials", "6 Trials", "7 Trials",
        "Konikoni City [Incenses]",
        "Konikoni City [Herbs]",
        "Hau'oli City [X Items]",
        "Route 2 [Misc]",
        "Heahea City [TMs]",
        "Royal Avenue [TMs]",
        "Route 8 [Misc]",
        "Paniola Town [Poké Balls]",
        "Malie City [TMs]",
        "Mount Hokulani [Vitamins]",
        "Seafolk Village [TMs]",
        "Konikoni City [TMs]",
        "Konikoni City [Stones]",
        "Thrifty Megamart, Left [Poké Balls]",
        "Thrifty Megamart, Middle [Misc]",
        "Thrifty Megamart, Right [Strange Souvenir]",
    ];

    private readonly int[] entriesBP =
    [
        8, // Royal 1 (Abil Capsule)
        7, // Royal 2
        18, // Royal 3
        12, // Tree 1
        21, // Tree 2
        16, // Tree 3
    ];

    private readonly string[] locationsBP =
    [
        "Battle Royal Dome [Medicine]",
        "Battle Royal Dome [EV Training]",
        "Battle Royal Dome [Held Items]",
        "Battle Tree [Trade Evolution Items]",
        "Battle Tree [Held Items]",
        "Battle Tree [Mega Stones]",
    ];
    #endregion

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
        if (entryBP > -1) SetListBP();
        return !EditorSession.BytesEqual(data, origData);
    }

    private readonly int offset;
    private int dataoffset;

    private void GetDataOffset(int index)
    {
        dataoffset = offset; // reset
        for (int i = 0; i < index; i++)
            dataoffset += 2 * entries[i];
    }

    private void SetupDGV()
    {
        dgvItem.Items.AddRange(itemlist); // add only the Names
        dgvItemBP.Items.AddRange(itemlist); // add only the Names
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

    /// <summary>
    /// Just TMs & HMs; don't want these to be changed; if changed, they are not available elsewhere ingame.
    /// </summary>
    internal static readonly HashSet<int> BannedItems =
    [
        328, 329, 330, 331, 332, 333, 334, 335, 336, 337, 338, 339, 340, 341, 342, 343, 344, 345, 346, 347, 348,
        349, 350, 351, 352, 353, 354, 355, 356, 357, 358, 359, 360, 361, 362, 363, 364, 365, 366, 367, 368, 369,
        370, 371, 372, 373, 374, 375, 376, 377, 378, 379, 380, 381, 382, 383, 384, 385, 386, 387, 388, 389, 390,
        391, 392, 393, 394, 395, 396, 397, 398, 399, 400, 401, 402, 403, 404, 405, 406, 407, 408, 409, 410, 411,
        412, 413, 414, 415, 416, 417, 418, 419, 420, 421, 422, 423, 424, 425, 426, 427, 618, 619, 620, 690, 691,
        692, 693, 694, 701, 737,
    ];

    /// <summary>
    /// All X Items usable in Generations 6 and 7. Speedrunners utilize these Items a lot, so make sure they are still available.
    /// </summary>
    internal static readonly HashSet<int> XItems = [055, 056, 057, 058, 059, 060, 061, 062];

    private void UpdateSelectMartsButton()
    {
        B_SelectMarts.Text = $"Select Marts ({selectedMarts.Count}/{locations.Length})...";
    }

    private void B_SelectMarts_Click(object sender, EventArgs e)
    {
        using var dlg = new MartSelectionForm(locations, selectedMarts, specialStartIndex: 8);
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
        int updated = ShopPickupEnhancementEngine.ApplyCheapRareCandiesInMemory(
            Main.Config, data, offset, entries, [0, 1, 2, 3, 4, 5, 6, 7]);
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
                if (BannedItems.Contains(currentItem))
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

    private void GetDataOffsetBP(int index)
    {
        dataoffsetBP = offsetBP; // reset
        for (int i = 0; i < index; i++)
            dataoffsetBP += 4 * entriesBP[i];
    }

    private readonly int offsetBP;
    private int dataoffsetBP;
    private int entryBP = -1;

    private void ChangeIndexBP(object sender, EventArgs e)
    {
        if (entryBP > -1) SetListBP();
        entryBP = CB_LocationBP.SelectedIndex;
        GetListBP();
    }

    private void GetListBP()
    {
        dgvbp.Rows.Clear();
        int count = entriesBP[entryBP];
        dgvbp.Rows.Add(count);
        GetDataOffsetBP(entryBP);
        for (int i = 0; i < count; i++)
        {
            dgvbp.Rows[i].Cells[0].Value = i.ToString();
            dgvbp.Rows[i].Cells[1].Value = itemlist[BitConverter.ToUInt16(data, dataoffsetBP + (4 * i))];
            dgvbp.Rows[i].Cells[2].Value = BitConverter.ToUInt16(data, dataoffsetBP + (4 * i) + 2).ToString();
        }
    }

    private void SetListBP()
    {
        int count = dgvbp.Rows.Count;
        for (int i = 0; i < count; i++)
        {
            int item = Array.IndexOf(itemlist, dgvbp.Rows[i].Cells[1].Value);
            Array.Copy(BitConverter.GetBytes((ushort)item), 0, data, dataoffsetBP + (4 * i), 2);
            string p = dgvbp.Rows[i].Cells[2].Value.ToString();
            if (int.TryParse(p, out var price))
                Array.Copy(BitConverter.GetBytes((ushort)price), 0, data, dataoffsetBP + (4 * i) + 2, 2);
        }
    }

    private void B_RandomizeBP_Click(object sender, EventArgs e)
    {
        int[] validItems = [.. ShopPickupEnhancementEngine.BuildItemPool(
            Main.Config, banBadItems: false, banOpShopItems: false, banRegularShopItems: false, exclusionSync.ExcludedItems)];

        int ctr = 0;
        Util.Shuffle(validItems);

        for (int i = 0; i < CB_LocationBP.Items.Count; i++)
        {
            CB_LocationBP.SelectedIndex = i;
            for (int r = 0; r < dgvbp.Rows.Count; r++)
            {
                dgvbp.Rows[r].Cells[1].Value = itemlist[validItems[ctr++]];
                if (ctr < validItems.Length) continue;
                Util.Shuffle(validItems); ctr = 0;
            }
        }
        GetListBP();
    }
}