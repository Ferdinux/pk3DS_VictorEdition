using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public sealed class PatchesAndTweaksEditor : Form
{
    private readonly BinaryPatchManager patchManager;
    private readonly Dictionary<BinaryPatchKind, CheckBox> patchCheckBoxes = [];
    private readonly Dictionary<BinaryPatchKind, Label> patchStatusLabels = [];
    private readonly Dictionary<BinaryPatchKind, bool> initialPatchStates = [];
    private readonly ToolTip toolTip = new() { AutoPopDelay = 12000, InitialDelay = 250 };

    private GroupBox gbEconomy = null!;
    private GroupBox gbUpdaters = null!;
    private CheckBox CHK_BalanceShops = null!;
    private CheckBox CHK_CheapRareCandies = null!;
    private ComboBox CB_TargetGen = null!;
    private CheckBox CHK_UpdateStats = null!;
    private CheckBox CHK_UpdateMoves = null!;
    private CheckBox CHK_KeepRecoveryPP = null!;
    private Button B_Apply = null!;
    private Button B_Close = null!;

    private readonly List<int> targetGenValues = [];

    public PatchesAndTweaksEditor()
    {
        string backupDir = Path.Combine(Application.StartupPath, "PatchBackups");
        patchManager = new BinaryPatchManager(Main.Config, Main.RomFSPath, Main.ExeFSPath, backupDir);

        InitializeLayout();
        RefreshPatchStatuses();
        RandSettings.GetFormSettings(this, gbEconomy.Controls);
        RandSettings.GetFormSettings(this, gbUpdaters.Controls);
    }

    private void InitializeLayout()
    {
        Name = "PatchesAndTweaksEditor";
        Text = $"Patches & Tweaks ({patchManager.GameKey})";
        FormClosing += (_, _) =>
        {
            RandSettings.SetFormSettings(this, gbEconomy.Controls);
            RandSettings.SetFormSettings(this, gbUpdaters.Controls);
        };
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 473);

        // Section 1: 3DS Binary Patches
        var gbPatches = new GroupBox
        {
            Text = "3DS Binary Patches (Apply / Revert)",
            Location = new Point(12, 12),
            Size = new Size(536, 170),
        };

        var statuses = patchManager.GetStatuses();
        int y = 24;
        foreach (var status in statuses)
        {
            string labelText = status.Name + (status.TouchesCRO ? " [CRO]" : string.Empty);
            var chk = new CheckBox
            {
                Text = labelText,
                Location = new Point(14, y),
                Size = new Size(340, 20),
                AutoEllipsis = true,
            };
            toolTip.SetToolTip(chk, status.Description);

            var lblStatus = new Label
            {
                Location = new Point(360, y + 2),
                Size = new Size(162, 18),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font(Font, FontStyle.Bold),
            };
            toolTip.SetToolTip(lblStatus, status.Detail);

            patchCheckBoxes[status.Kind] = chk;
            patchStatusLabels[status.Kind] = lblStatus;
            gbPatches.Controls.Add(chk);
            gbPatches.Controls.Add(lblStatus);
            y += 27;
        }
        Controls.Add(gbPatches);

        // Section 2: Shop Economy
        gbEconomy = new GroupBox
        {
            Text = "Shop Economy",
            Location = new Point(12, 190),
            Size = new Size(536, 86),
        };

        CHK_BalanceShops = new CheckBox
        {
            Name = "CHK_BalanceShops",
            Text = "Apply Balanced Shop Prices (Poké Balls, Healing, Held/Vitamins)",
            Location = new Point(14, 26),
            AutoSize = true,
        };

        string rareCandyLabel = Main.Config.Generation == 7
            ? "Add Cheap Rare Candies (10 ₽) to main Poké Marts [CRO]"
            : "Add Cheap Rare Candies (10 ₽) to main Poké Marts";
        CHK_CheapRareCandies = new CheckBox
        {
            Name = "CHK_CheapRareCandies",
            Text = rareCandyLabel,
            Location = new Point(14, 54),
            AutoSize = true,
        };

        gbEconomy.Controls.Add(CHK_BalanceShops);
        gbEconomy.Controls.Add(CHK_CheapRareCandies);
        Controls.Add(gbEconomy);

        // Section 3: Modern Generation Updaters
        gbUpdaters = new GroupBox
        {
            Text = "Modern Generation Updaters",
            Location = new Point(12, 284),
            Size = new Size(536, 134),
        };

        var lblGen = new Label
        {
            Text = "Update Up To Generation:",
            Location = new Point(14, 26),
            AutoSize = true,
        };
        CB_TargetGen = new ComboBox
        {
            Name = "CB_TargetGen",
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(168, 22),
            Size = new Size(200, 21),
        };
        if (Main.Config.Generation == 6)
        {
            CB_TargetGen.Items.Add("Gen 7 (SM / USUM)");
            targetGenValues.Add(7);
        }
        CB_TargetGen.Items.Add("Gen 8 (SwSh / BDSP)");
        targetGenValues.Add(8);
        CB_TargetGen.Items.Add("Gen 9 (Scarlet / Violet)");
        targetGenValues.Add(9);
        CB_TargetGen.SelectedIndex = CB_TargetGen.Items.Count - 1;

        CHK_UpdateStats = new CheckBox
        {
            Name = "CHK_UpdateStats",
            Text = "Update Pokémon Base Stats",
            Location = new Point(14, 54),
            AutoSize = true,
        };
        CHK_UpdateMoves = new CheckBox
        {
            Name = "CHK_UpdateMoves",
            Text = "Update Move Data (Power, Accuracy, PP, Category)",
            Location = new Point(14, 80),
            AutoSize = true,
        };
        CHK_KeepRecoveryPP = new CheckBox
        {
            Name = "CHK_KeepRecoveryPP",
            Text = "Keep original Recovery move PP (Roost, Recover, Slack Off, etc.)",
            Location = new Point(32, 104),
            AutoSize = true,
            Checked = true,
            Enabled = false,
        };
        CHK_UpdateMoves.CheckedChanged += (_, _) => CHK_KeepRecoveryPP.Enabled = CHK_UpdateMoves.Checked;

        gbUpdaters.Controls.Add(lblGen);
        gbUpdaters.Controls.Add(CB_TargetGen);
        gbUpdaters.Controls.Add(CHK_UpdateStats);
        gbUpdaters.Controls.Add(CHK_UpdateMoves);
        gbUpdaters.Controls.Add(CHK_KeepRecoveryPP);
        Controls.Add(gbUpdaters);

        // Action buttons
        B_Apply = new Button
        {
            Text = "Apply Selected",
            Location = new Point(372, 432),
            Size = new Size(100, 26),
        };
        B_Apply.Click += B_Apply_Click;

        B_Close = new Button
        {
            Text = "Close",
            Location = new Point(478, 432),
            Size = new Size(70, 26),
        };
        B_Close.Click += (_, _) => Close();

        Controls.Add(B_Apply);
        Controls.Add(B_Close);
    }

    private void RefreshPatchStatuses()
    {
        initialPatchStates.Clear();
        foreach (var status in patchManager.GetStatuses())
        {
            initialPatchStates[status.Kind] = status.IsApplied;

            if (patchCheckBoxes.TryGetValue(status.Kind, out var chk))
            {
                chk.Enabled = status.IsSupported;
                chk.Checked = status.IsApplied;
            }

            if (patchStatusLabels.TryGetValue(status.Kind, out var lbl))
            {
                if (!status.IsSupported)
                {
                    lbl.Text = "[Unavailable]";
                    lbl.ForeColor = Color.Firebrick;
                }
                else if (status.IsApplied)
                {
                    lbl.Text = "[Applied]";
                    lbl.ForeColor = Color.DarkGreen;
                }
                else
                {
                    lbl.Text = "[Not Applied]";
                    lbl.ForeColor = Color.DimGray;
                }
                toolTip.SetToolTip(lbl, status.Detail);
            }
        }
    }

    private void B_Apply_Click(object sender, EventArgs e)
    {
        var desiredStates = new Dictionary<BinaryPatchKind, bool>();
        var changedPatchKinds = new List<BinaryPatchKind>();

        foreach (var (kind, chk) in patchCheckBoxes)
        {
            if (!chk.Enabled)
                continue;
            desiredStates[kind] = chk.Checked;
            if (initialPatchStates.TryGetValue(kind, out bool wasApplied) && wasApplied != chk.Checked)
                changedPatchKinds.Add(kind);
        }

        bool touchesCroPatch = changedPatchKinds.Count > 0 && patchManager.AnyPatchTouchesCRO(changedPatchKinds);
        bool touchesCroShop = CHK_CheapRareCandies.Checked && Main.Config.Generation == 7;

        if (touchesCroPatch || touchesCroShop)
        {
            var res = WinFormsUtil.Prompt(
                MessageBoxButtons.YesNo,
                "CRO File Modification Warning",
                "One or more selected options will modify .cro files inside RomFS (e.g., DllBattle.cro / Battle.cro / Shop.cro).\n\nIf you play via LayeredFS or Citra/Azahar, ensure your setup supports modified CROs or keep a backup.\n\nDo you want to apply these changes?");
            if (res != DialogResult.Yes)
                return;
        }

        var log = new List<string>();

        if (changedPatchKinds.Count > 0)
        {
            var (applied, reverted) = patchManager.ApplyDesiredStates(desiredStates);
            if (applied > 0)
                log.Add($"Binary patches applied: {applied}");
            if (reverted > 0)
                log.Add($"Binary patches reverted: {reverted}");
        }

        if (CHK_BalanceShops.Checked)
        {
            int updatedPrices = ShopEconomyPatcher.BalanceShopPrices(Main.Config);
            log.Add($"Balanced Shop Prices: {updatedPrices} item prices updated.");
        }

        if (CHK_CheapRareCandies.Checked)
        {
            int martsUpdated = ShopEconomyPatcher.ApplyCheapRareCandies(Main.Config, Main.RomFSPath, Main.ExeFSPath, addToMainShops: true);
            log.Add($"Cheap Rare Candies (10 ₽): updated {martsUpdated} main Poké Marts.");
        }

        int targetGen = targetGenValues[CB_TargetGen.SelectedIndex];
        if (CHK_UpdateStats.Checked)
        {
            int statsUpdated = ModernGenUpdater.UpdateBaseStats(Main.Config, targetGen);
            log.Add($"Gen {targetGen} Base Stats Update: {statsUpdated} species/formes modified.");
        }

        if (CHK_UpdateMoves.Checked)
        {
            int movesUpdated = ModernGenUpdater.UpdateMoves(Main.Config, targetGen, CHK_KeepRecoveryPP.Checked);
            log.Add($"Gen {targetGen} Move Data Update: {movesUpdated} moves modified.");
        }

        RefreshPatchStatuses();
        RandSettings.SetFormSettings(this, gbEconomy.Controls);
        RandSettings.SetFormSettings(this, gbUpdaters.Controls);

        if (log.Count == 0)
        {
            WinFormsUtil.Alert("No changes selected or needed.");
            return;
        }

        WinFormsUtil.Alert("Patches & Tweaks applied successfully:", string.Join(Environment.NewLine, log));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            toolTip.Dispose();
        base.Dispose(disposing);
    }
}
