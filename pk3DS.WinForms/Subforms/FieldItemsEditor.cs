using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using pk3DS.Core;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public sealed class FieldItemsEditor : Form
{
    private readonly EditorSession session;
    private readonly FieldItemHandler handler;
    private readonly List<FieldItemSlot> slots;
    private readonly string[] itemNames;
    private readonly List<(ushort Id, string Name)> validNonTMItems;
    private readonly HashSet<int> validNonTMIds;
    private HashSet<int> excludedItems;

    private readonly Label L_Summary;
    private readonly Label L_Warning;
    private readonly RadioButton RB_Shuffle;
    private readonly RadioButton RB_Random;
    private readonly RadioButton RB_RandomEven;
    private readonly CheckBox CHK_BanBadItems;
    private readonly CheckBox CHK_UniqueMegaStones;
    private readonly CheckBox CHK_LeaveTMsUnchanged;
    private readonly Button B_ConfigureExcluded;
    private readonly DataGridView DGV_Preview;
    private readonly Button B_Randomize;
    private readonly Button B_Save;
    private readonly Button B_Cancel;

    private string PresetsDirectory => Path.Combine(Application.StartupPath, "FieldItemPresets");
    private string LastExcludedPath => Path.Combine(PresetsDirectory, $"last_excluded_{handler.GameKey}.txt");

    public FieldItemsEditor()
    {
        Name = "FieldItemsEditor";
        Text = "Field Items Randomizer";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(700, 480);
        Size = new Size(760, 540);

        itemNames = Main.Config.GetText(TextName.ItemNames);
        handler = new FieldItemHandler(Main.Config, Main.ExeFSPath);
        slots = handler.Load();
        validNonTMItems = handler.GetValidNonTMItems();
        validNonTMIds = new HashSet<int>(validNonTMItems.Select(x => (int)x.Id));

        excludedItems = File.Exists(LastExcludedPath)
            ? FieldItemsExclusionForm.ReadExcludedFile(LastExcludedPath, validNonTMIds)
            : handler.GetDefaultBadItems();

        var summaryFont = new Font(Font, FontStyle.Bold);
        L_Summary = new Label
        {
            AutoSize = true,
            Location = new Point(12, 12),
            Font = summaryFont,
        };
        Disposed += (_, _) => summaryFont.Dispose();

        L_Warning = new Label
        {
            AutoSize = true,
            Location = new Point(12, 34),
            ForeColor = Color.DarkOrange,
        };

        var gbMode = new GroupBox
        {
            Text = "Randomization Mode",
            Location = new Point(12, 58),
            Size = new Size(335, 98),
        };

        RB_Shuffle = new RadioButton
        {
            Name = "RB_Shuffle",
            Text = "Shuffle (keep existing items, swap locations)",
            AutoSize = true,
            Location = new Point(12, 20),
        };
        RB_Random = new RadioButton
        {
            Name = "RB_Random",
            Text = "Random (pure random from pool)",
            AutoSize = true,
            Location = new Point(12, 42),
        };
        RB_RandomEven = new RadioButton
        {
            Name = "RB_RandomEven",
            Text = "Random - Even Distribution (recommended)",
            AutoSize = true,
            Location = new Point(12, 64),
            Checked = true,
        };
        gbMode.Controls.AddRange([RB_Shuffle, RB_Random, RB_RandomEven]);

        var gbOptions = new GroupBox
        {
            Text = "Options",
            Location = new Point(355, 58),
            Size = new Size(377, 98),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
        };

        CHK_LeaveTMsUnchanged = new CheckBox
        {
            Name = "CHK_LeaveTMsUnchanged",
            Text = "Keep Field TMs Unchanged",
            AutoSize = true,
            Location = new Point(12, 20),
            Checked = true,
        };
        CHK_BanBadItems = new CheckBox
        {
            Name = "CHK_BanBadItems",
            AutoSize = true,
            Location = new Point(12, 44),
            Checked = true,
        };
        B_ConfigureExcluded = new Button
        {
            Text = "Configure...",
            Location = new Point(276, 40),
            Size = new Size(90, 23),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        B_ConfigureExcluded.Click += B_ConfigureExcluded_Click;

        CHK_UniqueMegaStones = new CheckBox
        {
            Name = "CHK_UniqueMegaStones",
            Text = "Unique Mega Stones (no duplicate Mega Stones)",
            AutoSize = true,
            Location = new Point(12, 68),
            Checked = true,
            Visible = Main.Config.Generation == 6,
        };
        gbOptions.Controls.AddRange([CHK_LeaveTMsUnchanged, CHK_BanBadItems, B_ConfigureExcluded, CHK_UniqueMegaStones]);

        DGV_Preview = new DataGridView
        {
            Location = new Point(12, 164),
            Size = new Size(720, 288),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        };

        DGV_Preview.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "#", FillWeight = 12, ReadOnly = true });
        DGV_Preview.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Type", FillWeight = 26, ReadOnly = true });
        DGV_Preview.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Original Item", FillWeight = 31, ReadOnly = true });
        DGV_Preview.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "New Item", FillWeight = 31, ReadOnly = true });

        B_Randomize = new Button
        {
            Text = "Randomize",
            Location = new Point(12, 462),
            Size = new Size(120, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        B_Randomize.Click += B_Randomize_Click;

        B_Save = new Button
        {
            Text = "Save",
            Location = new Point(566, 462),
            Size = new Size(80, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };

        B_Cancel = new Button
        {
            Text = "Cancel",
            Location = new Point(652, 462),
            Size = new Size(80, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };

        Controls.AddRange([L_Summary, L_Warning, gbMode, gbOptions, DGV_Preview, B_Randomize, B_Save, B_Cancel]);

        session = EditorSession.AttachExisting(
            this,
            B_Save,
            B_Cancel,
            resetButton: null,
            hasChanges: HasUnsavedChanges,
            onSave: SaveChanges,
            onReset: ResetChanges,
            onBeforeClose: () => RandSettings.SetFormSettings(this, Controls),
            saveTargetDescription: "Writes all randomized field item changes to the ROM.",
            wireSaveCancelClicks: true);

        RandSettings.GetFormSettings(this, Controls);
        RB_Shuffle.CheckedChanged += (_, _) => UpdateOptionEnabledStates();
        RB_Random.CheckedChanged += (_, _) => UpdateOptionEnabledStates();
        RB_RandomEven.CheckedChanged += (_, _) => UpdateOptionEnabledStates();
        CHK_BanBadItems.CheckedChanged += (_, _) => UpdateOptionEnabledStates();

        var tip = new ToolTip();
        Disposed += (_, _) => tip.Dispose();
        tip.SetToolTip(CHK_LeaveTMsUnchanged, "Keeps all field TM pickups in their original locations without shuffling or randomizing them.");
        tip.SetToolTip(CHK_BanBadItems, "Excludes the selected items from the random pool (applies to Random and Random - Even Distribution modes).");
        tip.SetToolTip(B_ConfigureExcluded, "Opens the interactive list to inspect or customize excluded items and load/save presets.");
        tip.SetToolTip(CHK_UniqueMegaStones, "Ensures each Mega Stone can only be placed once across field items (Gen 6 only).");

        UpdateOptionEnabledStates();
        UpdateExclusionLabel();
        UpdateSummary();
        PopulateGrid();
    }

    private void UpdateOptionEnabledStates()
    {
        bool isRandom = !RB_Shuffle.Checked;
        CHK_BanBadItems.Enabled = isRandom;
        B_ConfigureExcluded.Enabled = isRandom && CHK_BanBadItems.Checked;
        CHK_UniqueMegaStones.Enabled = isRandom && Main.Config.Generation == 6;
    }

    private void UpdateExclusionLabel()
    {
        CHK_BanBadItems.Text = $"Exclude Selected Items ({excludedItems.Count})";
    }

    private void UpdateSummary()
    {
        int totalMod = slots.Count(s => s.IsModifiable);
        int tmCount = slots.Count(s => s.IsModifiable && s.IsTM);
        int nonTmCount = totalMod - tmCount;
        int fixedCount = slots.Count - totalMod;

        L_Summary.Text = $"Modifiable slots: {totalMod} ({tmCount} TMs, {nonTmCount} items) | Protected key/unused slots: {fixedCount}";

        if (!string.IsNullOrEmpty(handler.CodeBinStatusMessage))
        {
            L_Warning.Text = $"Note: {handler.CodeBinStatusMessage}";
            L_Warning.Visible = true;
        }
        else
        {
            L_Warning.Visible = false;
        }
    }

    private void PopulateGrid()
    {
        DGV_Preview.SuspendLayout();
        DGV_Preview.Rows.Clear();
        foreach (var slot in slots)
        {
            string origName = GetItemDisplayName(slot.OriginalItemId);
            string newName;
            if (!slot.IsModifiable)
                newName = $"{origName} (Protected)";
            else if (slot.IsTM && slot.CurrentItemId == slot.OriginalItemId && CHK_LeaveTMsUnchanged.Checked)
                newName = $"{origName} (Unchanged)";
            else
                newName = GetItemDisplayName(slot.CurrentItemId);

            int rowIdx = DGV_Preview.Rows.Add(slot.Index + 1, slot.Category, origName, newName);
            if (!slot.IsModifiable || (slot.IsTM && slot.CurrentItemId == slot.OriginalItemId && CHK_LeaveTMsUnchanged.Checked))
                DGV_Preview.Rows[rowIdx].DefaultCellStyle.ForeColor = Color.Gray;
        }
        DGV_Preview.ResumeLayout();
    }

    private string GetItemDisplayName(ushort id)
    {
        if (id < itemNames.Length && !string.IsNullOrWhiteSpace(itemNames[id]))
            return $"{itemNames[id]} ({id})";
        return $"Item #{id}";
    }

    private FieldItemMode GetSelectedMode()
    {
        if (RB_Shuffle.Checked)
            return FieldItemMode.Shuffle;
        if (RB_Random.Checked)
            return FieldItemMode.Random;
        return FieldItemMode.RandomEven;
    }

    private void B_ConfigureExcluded_Click(object sender, EventArgs e)
    {
        using var dlg = new FieldItemsExclusionForm(validNonTMItems, excludedItems, handler.GetDefaultBadItems(), PresetsDirectory);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            excludedItems = dlg.ExcludedItems;
            FieldItemsExclusionForm.WriteExcludedFile(LastExcludedPath, excludedItems, validNonTMItems);
            UpdateExclusionLabel();
        }
    }

    private void B_Randomize_Click(object sender, EventArgs e)
    {
        try
        {
            handler.Randomize(
                slots,
                GetSelectedMode(),
                CHK_BanBadItems.Checked,
                CHK_UniqueMegaStones.Checked,
                CHK_LeaveTMsUnchanged.Checked,
                excludedItems);
            PopulateGrid();
        }
        catch (InvalidOperationException ex)
        {
            WinFormsUtil.Alert(ex.Message);
        }
    }

    private bool HasUnsavedChanges() =>
        slots.Any(s => s.CurrentItemId != s.OriginalItemId);

    private void ResetChanges()
    {
        foreach (var slot in slots)
            slot.CurrentItemId = slot.OriginalItemId;
        PopulateGrid();
    }

    private void SaveChanges()
    {
        handler.Save(slots);
        FieldItemsExclusionForm.WriteExcludedFile(LastExcludedPath, excludedItems, validNonTMItems);
    }
}
