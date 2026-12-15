using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using pk3DS.Core;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public sealed class ProtectedTrainersForm : Form
{
    private sealed record TrainerItem(int Id, string DisplayName, TrainerTier Tier)
    {
        public override string ToString() => $"#{Id:D3} - {DisplayName} [{Tier}]";
    }

    private readonly GameConfig config;
    private readonly List<TrainerItem> allTrainers;
    private readonly byte[][] currentTrData;
    private readonly byte[][] currentTrPoke;
    private readonly string presetsDirectory;

    private readonly TextBox TB_Search;
    private readonly ComboBox CB_Filter;
    private readonly Label L_Count;
    private readonly CheckedListBox CLB_Trainers;

    private readonly CheckBox CHK_ProtSpecies;
    private readonly CheckBox CHK_ProtMoves;
    private readonly CheckBox CHK_ProtItems;
    private readonly CheckBox CHK_ProtLevels;
    private readonly CheckBox CHK_ProtTeamSize;
    private readonly CheckBox CHK_ProtOther;

    private bool updatingList;

    public HashSet<int> ProtectedIds { get; }
    public TrainerProtectionOptions ProtectionOptions { get; }

    public ProtectedTrainersForm(
        GameConfig config,
        IReadOnlyList<(int Id, string DisplayName, TrainerTier Tier)> trainers,
        ISet<int> currentProtected,
        TrainerProtectionOptions protectionOpts,
        byte[][] currentTrData,
        byte[][] currentTrPoke,
        string presetsDirectory)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        this.currentTrData = currentTrData ?? throw new ArgumentNullException(nameof(currentTrData));
        this.currentTrPoke = currentTrPoke ?? throw new ArgumentNullException(nameof(currentTrPoke));
        this.presetsDirectory = presetsDirectory;

        allTrainers = (trainers ?? throw new ArgumentNullException(nameof(trainers)))
            .Select(t => new TrainerItem(t.Id, t.DisplayName, t.Tier))
            .ToList();
        var validIds = new HashSet<int>(allTrainers.Select(t => t.Id));
        ProtectedIds = new HashSet<int>(((IEnumerable<int>)currentProtected ?? Array.Empty<int>()).Where(validIds.Contains));
        ProtectionOptions = (protectionOpts ?? new TrainerProtectionOptions()).Clone();

        Name = "ProtectedTrainersForm";
        Text = $"Protected Trainers ({TrainerTierClassifier.GetGameKey(config)})";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(760, 580);
        Size = new Size(780, 620);
        MaximizeBox = false;
        MinimizeBox = false;

        var lblSearch = new Label
        {
            Text = "Search:",
            AutoSize = true,
            Location = new Point(12, 15),
        };

        TB_Search = new TextBox
        {
            Location = new Point(64, 12),
            Size = new Size(340, 23),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
        };
        TB_Search.TextChanged += (_, _) => PopulateList();

        var lblFilter = new Label
        {
            Text = "Filter:",
            AutoSize = true,
            Location = new Point(416, 15),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };

        CB_Filter = new ComboBox
        {
            Location = new Point(458, 12),
            Size = new Size(162, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        CB_Filter.Items.AddRange(["All Trainers", "Bosses Only", "Important Only", "Regular Only", "Protected Only"]);
        CB_Filter.SelectedIndex = 0;
        CB_Filter.SelectedIndexChanged += (_, _) => PopulateList();

        var countFont = new Font(Font, FontStyle.Bold);
        L_Count = new Label
        {
            AutoSize = true,
            Location = new Point(12, 42),
            Font = countFont,
        };
        Disposed += (_, _) => countFont.Dispose();

        CLB_Trainers = new CheckedListBox
        {
            Location = new Point(12, 64),
            Size = new Size(572, 356),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            CheckOnClick = true,
            IntegralHeight = false,
        };
        CLB_Trainers.ItemCheck += CLB_Trainers_ItemCheck;

        // Right toolbar buttons
        int btnX = 594;
        int btnW = 158;
        var bCheckShown = new Button
        {
            Text = "Check All (Shown)",
            Location = new Point(btnX, 64),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bCheckShown.Click += (_, _) => SetShownChecked(true);

        var bUncheckShown = new Button
        {
            Text = "Uncheck All (Shown)",
            Location = new Point(btnX, 96),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bUncheckShown.Click += (_, _) => SetShownChecked(false);

        var bLockBosses = new Button
        {
            Text = "Lock Bosses",
            Location = new Point(btnX, 138),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bLockBosses.Click += (_, _) => LockByTiers(TrainerTier.Boss);

        var bLockImportant = new Button
        {
            Text = "Lock Important",
            Location = new Point(btnX, 170),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bLockImportant.Click += (_, _) => LockByTiers(TrainerTier.Important);

        var bDetectBase = new Button
        {
            Text = "Detect Edited vs Base...",
            Location = new Point(btnX, 214),
            Size = new Size(btnW, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bDetectBase.Click += B_DetectBase_Click;

        var bLoadPreset = new Button
        {
            Text = "Load List Preset...",
            Location = new Point(btnX, 258),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bLoadPreset.Click += B_LoadPreset_Click;

        var bSavePreset = new Button
        {
            Text = "Save List Preset...",
            Location = new Point(btnX, 290),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bSavePreset.Click += B_SavePreset_Click;

        // Bottom GroupBox: What to Protect on Locked Trainers
        var gbWhat = new GroupBox
        {
            Text = "What to Protect on Locked Trainers (unchecked fields will still randomize)",
            Location = new Point(12, 428),
            Size = new Size(740, 102),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        };

        CHK_ProtSpecies = new CheckBox
        {
            Text = "Species && Forms",
            AutoSize = true,
            Location = new Point(14, 24),
            Checked = ProtectionOptions.ProtectSpecies,
        };
        CHK_ProtMoves = new CheckBox
        {
            Text = "Movesets",
            AutoSize = true,
            Location = new Point(195, 24),
            Checked = ProtectionOptions.ProtectMoves,
        };
        CHK_ProtItems = new CheckBox
        {
            Text = "Held Items",
            AutoSize = true,
            Location = new Point(365, 24),
            Checked = ProtectionOptions.ProtectItems,
        };
        CHK_ProtLevels = new CheckBox
        {
            Text = "Levels",
            AutoSize = true,
            Location = new Point(14, 52),
            Checked = ProtectionOptions.ProtectLevels,
        };
        CHK_ProtTeamSize = new CheckBox
        {
            Text = "Team Size",
            AutoSize = true,
            Location = new Point(195, 52),
            Checked = ProtectionOptions.ProtectTeamSize,
        };
        CHK_ProtOther = new CheckBox
        {
            Text = "Abilities / IVs / AI / Class / Prize",
            AutoSize = true,
            Location = new Point(365, 52),
            Checked = ProtectionOptions.ProtectOther,
        };

        var bProtectAllFields = new Button
        {
            Text = "All (100%)",
            Location = new Point(628, 34),
            Size = new Size(98, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bProtectAllFields.Click += (_, _) =>
        {
            CHK_ProtSpecies.Checked = CHK_ProtMoves.Checked = CHK_ProtItems.Checked =
                CHK_ProtLevels.Checked = CHK_ProtTeamSize.Checked = CHK_ProtOther.Checked = true;
        };

        gbWhat.Controls.AddRange(
        [
            CHK_ProtSpecies, CHK_ProtMoves, CHK_ProtItems,
            CHK_ProtLevels, CHK_ProtTeamSize, CHK_ProtOther,
            bProtectAllFields,
        ]);

        var bOk = new Button
        {
            Text = "OK",
            Location = new Point(584, 540),
            Size = new Size(80, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            DialogResult = DialogResult.OK,
        };
        bOk.Click += (_, _) =>
        {
            ProtectionOptions.ProtectSpecies = CHK_ProtSpecies.Checked;
            ProtectionOptions.ProtectMoves = CHK_ProtMoves.Checked;
            ProtectionOptions.ProtectItems = CHK_ProtItems.Checked;
            ProtectionOptions.ProtectLevels = CHK_ProtLevels.Checked;
            ProtectionOptions.ProtectTeamSize = CHK_ProtTeamSize.Checked;
            ProtectionOptions.ProtectOther = CHK_ProtOther.Checked;
        };

        var bCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(672, 540),
            Size = new Size(80, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            DialogResult = DialogResult.Cancel,
        };

        AcceptButton = bOk;
        CancelButton = bCancel;

        Controls.AddRange(
        [
            lblSearch, TB_Search, lblFilter, CB_Filter, L_Count, CLB_Trainers,
            bCheckShown, bUncheckShown,
            bLockBosses, bLockImportant,
            bDetectBase, bLoadPreset, bSavePreset,
            gbWhat, bOk, bCancel,
        ]);

        PopulateList();
    }

    private void PopulateList()
    {
        string query = TB_Search.Text.Trim();
        int filterIdx = CB_Filter.SelectedIndex;

        updatingList = true;
        CLB_Trainers.BeginUpdate();
        try
        {
            CLB_Trainers.Items.Clear();
            foreach (var item in allTrainers)
            {
                bool matchesFilter = filterIdx switch
                {
                    1 => item.Tier == TrainerTier.Boss,
                    2 => item.Tier == TrainerTier.Important,
                    3 => item.Tier == TrainerTier.Regular,
                    4 => ProtectedIds.Contains(item.Id),
                    _ => true,
                };
                if (!matchesFilter)
                    continue;

                if (!string.IsNullOrEmpty(query) &&
                    !item.ToString().Contains(query, StringComparison.OrdinalIgnoreCase))
                    continue;

                CLB_Trainers.Items.Add(item, ProtectedIds.Contains(item.Id));
            }
        }
        finally
        {
            CLB_Trainers.EndUpdate();
            updatingList = false;
        }

        UpdateCountLabel();
    }

    private void CLB_Trainers_ItemCheck(object sender, ItemCheckEventArgs e)
    {
        if (updatingList || CLB_Trainers.Items[e.Index] is not TrainerItem item)
            return;

        if (e.NewValue == CheckState.Checked)
            ProtectedIds.Add(item.Id);
        else
            ProtectedIds.Remove(item.Id);

        if (IsHandleCreated)
            BeginInvoke(UpdateCountLabel);
        else
            UpdateCountLabel();
    }

    private void UpdateCountLabel()
    {
        int bosses = allTrainers.Count(t => t.Tier == TrainerTier.Boss && ProtectedIds.Contains(t.Id));
        int important = allTrainers.Count(t => t.Tier == TrainerTier.Important && ProtectedIds.Contains(t.Id));
        L_Count.Text = $"Protected: {ProtectedIds.Count} / {allTrainers.Count}  (Bosses: {bosses}, Important: {important})";
    }

    private void SetShownChecked(bool check)
    {
        for (int i = 0; i < CLB_Trainers.Items.Count; i++)
        {
            if (CLB_Trainers.Items[i] is not TrainerItem item)
                continue;
            if (check)
                ProtectedIds.Add(item.Id);
            else
                ProtectedIds.Remove(item.Id);
        }
        PopulateList();
    }

    private void LockByTiers(params TrainerTier[] tiers)
    {
        var tierSet = new HashSet<TrainerTier>(tiers);
        foreach (var item in allTrainers)
        {
            if (tierSet.Contains(item.Tier))
                ProtectedIds.Add(item.Id);
        }
        PopulateList();
    }

    private void B_DetectBase_Click(object sender, EventArgs e)
    {
        using var fbd = new FolderBrowserDialog
        {
            Description = "Select your clean Base ROM folder (or its ExtractedRomFS / romfs folder) to compare against.",
            UseDescriptionForTitle = true,
        };
        if (fbd.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var modified = TrainerProtectionStore.DetectModifiedTrainersFromBaseRom(
                config, currentTrData, currentTrPoke, fbd.SelectedPath);

            int added = 0;
            foreach (int id in modified)
            {
                if (ProtectedIds.Add(id))
                    added++;
            }

            PopulateList();
            WinFormsUtil.Alert(
                $"Detected {modified.Count} modified trainer(s) compared to Base ROM ({added} newly locked).",
                modified.Count == 0
                    ? "All trainers currently match the selected Base ROM."
                    : "All edited trainers are now marked as Protected.");
        }
        catch (Exception ex)
        {
            WinFormsUtil.Error("Could not compare against Base ROM.", ex.Message);
        }
    }

    private void B_LoadPreset_Click(object sender, EventArgs e)
    {
        if (!string.IsNullOrEmpty(presetsDirectory))
            Directory.CreateDirectory(presetsDirectory);

        using var ofd = new OpenFileDialog
        {
            InitialDirectory = presetsDirectory,
            Filter = "Text Files|*.txt|All Files|*.*",
            Title = "Load Protected Trainers List",
        };
        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;

        int maxId = allTrainers.Count > 0 ? allTrainers.Max(t => t.Id) : 2000;
        var loaded = TrainerProtectionStore.ReadProtectedFile(ofd.FileName, maxId);
        ProtectedIds.Clear();
        foreach (int id in loaded)
            ProtectedIds.Add(id);

        PopulateList();
    }

    private void B_SavePreset_Click(object sender, EventArgs e)
    {
        if (!string.IsNullOrEmpty(presetsDirectory))
            Directory.CreateDirectory(presetsDirectory);

        using var sfd = new SaveFileDialog
        {
            InitialDirectory = presetsDirectory,
            Filter = "Text Files|*.txt",
            FileName = $"protected_{TrainerTierClassifier.GetGameKey(config)}.txt",
            Title = "Save Protected Trainers List",
        };
        if (sfd.ShowDialog(this) != DialogResult.OK)
            return;

        var labelMap = new string[(allTrainers.Count > 0 ? allTrainers.Max(t => t.Id) : 0) + 1];
        foreach (var item in allTrainers)
            labelMap[item.Id] = $"{item.DisplayName} [{item.Tier}]";

        TrainerProtectionStore.WriteProtectedFile(sfd.FileName, ProtectedIds, labelMap);
        WinFormsUtil.Alert("Protected trainers list saved.");
    }
}
