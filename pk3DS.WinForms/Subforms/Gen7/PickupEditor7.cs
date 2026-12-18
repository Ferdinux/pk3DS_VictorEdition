using pk3DS.Core;
using pk3DS.Core.Randomizers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace pk3DS.WinForms;

public partial class PickupEditor7 : Form
{
    private ExclusionSyncController exclusionSync;

    public PickupEditor7(LazyGARCFile pickup)
    {
        InitializeComponent();
        g_pickup = pickup;
        var itemlist = Main.Config.GetText(TextName.ItemNames);
        itemlist[0] = "";
        items = itemlist.Select((v, i) => $"{v} - {i:000}").ToArray();
        SetupFLP();

        byte[] data = pickup.Files[0];
        origData = EditorSession.CloneBytes(data);
        GetList(data);

        RandSettings.GetFormSettings(this, PNL_RandOptions.Controls);
        exclusionSync = ShopPickupUiHelper.CreatePickupSync(Main.Config, CHK_BanBad, CHK_BanOP, B_Exclusions);
        ShopPickupUiHelper.AttachPickupToolTips(new ToolTip(), CHK_BanBad, CHK_BanOP, B_Exclusions);

        session = EditorSession.AttachExisting(
            this,
            B_Save,
            B_Cancel,
            resetButton: null,
            hasChanges: HasUnsavedChanges,
            onSave: () =>
            {
                byte[] result = TryBuildBytes(showAlert: true)
                    ?? throw new InvalidOperationException("Pickup drop rate columns must each sum to 100.");
                g_pickup[0] = result;
                g_pickup.Save();
            },
            onReset: () =>
            {
                dgvCommon.EndEdit();
                GetList(origData);
            },
            onBeforeClose: () => RandSettings.SetFormSettings(this, PNL_RandOptions.Controls),
            saveTargetDescription: "Writes updated Pickup tables to the ROM GARC.");
    }

    private readonly EditorSession session;
    private readonly byte[] origData;

    private readonly LazyGARCFile g_pickup;
    private readonly string[] items;

    private const int Columns = 10;

    private void SetupFLP()
    {
        dgvCommon.Columns.Clear();
        // Add DataGrid
        var dgv = dgvCommon;
        {
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.AllowUserToResizeRows = false;
            dgv.AllowUserToResizeColumns = false;
            dgv.RowHeadersVisible = false;
            //dgv.ColumnHeadersVisible = false,
            dgv.MultiSelect = false;
            dgv.ShowEditingIcon = false;
            dgv.EditMode = DataGridViewEditMode.EditOnEnter;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgv.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.None;
        }

        int c = 0;
        var dgvItemVal = new DataGridViewComboBoxColumn
        {
            HeaderText = "Item",
            DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing,
            DisplayIndex = c++,
            Width = 135,
            FlatStyle = FlatStyle.Flat,
        };
        dgv.Columns.Add(dgvItemVal);

        for (int i = 0; i < Columns; i++)
        {
            string rate = $"{(i * 10) + 1}-{(i + 1) * 10}";
            var dgvIndex = new DataGridViewTextBoxColumn();
            {
                dgvIndex.HeaderText = rate;
                dgvIndex.DisplayIndex = c++;
                dgvIndex.Width = 45;
                dgvIndex.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                dgvIndex.MaxInputLength = 2;
            }
            dgv.Columns.Add(dgvIndex);
        }

        var combo = dgv.Columns[0] as DataGridViewComboBoxColumn;
        combo.Items.AddRange(items); // add only the Item Names

        // disable sorting
        dgv.Columns.Cast<DataGridViewColumn>().ToList().ForEach(f => f.SortMode = DataGridViewColumnSortMode.NotSortable);
        dgv.CancelEdit();
    }

    private void GetList(byte[] data)
    {
        dgvCommon.Rows.Clear();
        // Fill Data
        int rows = BitConverter.ToUInt16(data, 0) - 1; // nice editor gamefreak
        dgvCommon.Rows.Add(rows);
        for (int i = 0; i < rows; i++)
        {
            int offset = 4 + (i * (Columns + 2));
            int item = BitConverter.ToUInt16(data, offset);

            var r = dgvCommon.Rows[i];
            r.Cells[0].Value = items[item];
            for (int j = 0; j < Columns; j++)
            {
                int rate = data[offset + 2 + j];
                r.Cells[1 + j].Value = rate.ToString();
            }
        }
    }

    private byte[] TryBuildBytes(bool showAlert)
    {
        dgvCommon.EndEdit();
        int rows = dgvCommon.RowCount;
        int[][] rates = new int[rows][];
        for (int i = 0; i < rates.Length; i++)
            rates[i] = new int[Columns];
        for (int i = 0; i < Columns; i++)
        {
            // get column sum
            int sum = 0;
            for (int r = 0; r < rows; r++)
            {
                var cell = dgvCommon.Rows[r].Cells[i + 1];
                if (!int.TryParse(cell.Value?.ToString(), out var val))
                {
                    cell.Value = 0.ToString();
                    continue;
                }
                if (val is > 100 or < 0)
                {
                    val = 0;
                    cell.Value = 0.ToString();
                }
                rates[r][i] = val;
                sum += val;
            }
            if (sum == 100) // good
                continue;

            if (showAlert)
                WinFormsUtil.Alert($"Sum of Column {i + 1} needs to equal 100.", $"Got {sum}.");
            return null;
        }

        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write(rates.Length + 1); // nice editor gamefreak
        for (int i = 0; i < rows; i++)
        {
            var r = dgvCommon.Rows[i];
            string item = r.Cells[0].Value?.ToString() ?? items[0];
            int itemindex = Math.Max(0, Array.IndexOf(items, item));
            bw.Write((ushort)itemindex);

            foreach (var b in rates[i])
                bw.Write((byte)b);
        }
        return ms.ToArray();
    }

    private bool HasUnsavedChanges()
    {
        byte[] current = TryBuildBytes(showAlert: false);
        return current == null || !EditorSession.BytesEqual(current, origData);
    }

    private void B_Save_Click(object sender, EventArgs e)
    {
        if (TryBuildBytes(showAlert: true) == null)
            return;
        session.RequestSave();
    }

    private void B_Cancel_Click(object sender, EventArgs e)
    {
        session.RequestCancel();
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
        for (int r = 0; r < dgvCommon.RowCount; r++)
        {
            dgvCommon.Rows[r].Cells[0].Value = items[validItems[ctr++]];
            if (ctr < validItems.Length) continue;
            Util.Shuffle(validItems); ctr = 0;
        }
    }

    private void B_AddRow_Click(object sender, EventArgs e)
    {
        int row = dgvCommon.RowCount;
        dgvCommon.Rows.Add();
        dgvCommon.Rows[row].Cells[0].Value = items[0];
        for (int i = 1; i < dgvCommon.ColumnCount; i++)
            dgvCommon.Rows[row].Cells[i].Value = 0.ToString();
    }

    private void B_DeleteRow_Click(object sender, EventArgs e)
    {
        if (dgvCommon.RowCount > 0)
            dgvCommon.Rows.RemoveAt(dgvCommon.RowCount - 1);
    }
}