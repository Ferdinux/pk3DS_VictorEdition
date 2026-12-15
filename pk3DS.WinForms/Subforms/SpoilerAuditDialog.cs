using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using pk3DS.Core.Tools;

namespace pk3DS.WinForms;

public sealed class SpoilerAuditDialog : Form
{
    private readonly RomFileSnapshot sessionSnapshot;

    private CheckBox CHK_WriteTxt = null!;
    private CheckBox CHK_WriteJson = null!;

    private CheckBox CHK_Starters = null!;
    private CheckBox CHK_TMsHMs = null!;
    private CheckBox CHK_MoveTutors = null!;
    private CheckBox CHK_Trades = null!;
    private CheckBox CHK_FieldItems = null!;
    private CheckBox CHK_Marts = null!;
    private CheckBox CHK_StaticGifts = null!;
    private CheckBox CHK_Wild = null!;
    private CheckBox CHK_Trainers = null!;
    private CheckBox CHK_KeyTrainersOnly = null!;
    private CheckBox CHK_SpeciesMoves = null!;

    private TextBox TB_OutputDir = null!;
    private Label L_LastResult = null!;
    private Button B_Generate = null!;
    private Button B_OpenFolder = null!;
    private Button B_Close = null!;

    public SpoilerAuditDialog(RomFileSnapshot sessionSnapshot)
    {
        this.sessionSnapshot = sessionSnapshot;
        InitializeLayout();
    }

    private void InitializeLayout()
    {
        Name = nameof(SpoilerAuditDialog);
        Text = "Spoiler Log & Developer/AI Audit Export";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 415);

        var gbOutputs = new GroupBox
        {
            Text = "Output Files",
            Location = new Point(12, 12),
            Size = new Size(496, 76),
        };
        CHK_WriteTxt = new CheckBox
        {
            Text = "User Spoiler Log (.txt — clean summary for playing)",
            Location = new Point(14, 22),
            AutoSize = true,
            Checked = true,
        };
        CHK_WriteJson = new CheckBox
        {
            Text = "Developer / AI Audit Report (.json — full ROM dump + auto diagnostics)",
            Location = new Point(14, 46),
            AutoSize = true,
            Checked = true,
        };
        gbOutputs.Controls.AddRange([CHK_WriteTxt, CHK_WriteJson]);
        Controls.Add(gbOutputs);

        var gbSections = new GroupBox
        {
            Text = "Sections Included in User Spoiler Log (.txt)",
            Location = new Point(12, 96),
            Size = new Size(496, 178),
        };

        CHK_Starters = new CheckBox { Text = "Starters", Location = new Point(14, 24), AutoSize = true, Checked = true };
        CHK_TMsHMs = new CheckBox { Text = "TMs && HMs", Location = new Point(14, 48), AutoSize = true, Checked = true };
        CHK_MoveTutors = new CheckBox { Text = "Move Tutors", Location = new Point(14, 72), AutoSize = true, Checked = true };
        CHK_Trades = new CheckBox { Text = "In-Game Trades", Location = new Point(14, 96), AutoSize = true, Checked = true };
        CHK_FieldItems = new CheckBox { Text = "Field Items", Location = new Point(14, 120), AutoSize = true, Checked = true };

        CHK_Marts = new CheckBox { Text = "Poké Marts", Location = new Point(252, 24), AutoSize = true, Checked = true };
        CHK_StaticGifts = new CheckBox { Text = "Static && Gifts", Location = new Point(252, 48), AutoSize = true, Checked = true };
        CHK_Wild = new CheckBox { Text = "Wild Encounters", Location = new Point(252, 72), AutoSize = true, Checked = true };
        CHK_Trainers = new CheckBox { Text = "Trainers", Location = new Point(252, 96), AutoSize = true, Checked = true };
        CHK_KeyTrainersOnly = new CheckBox { Text = "Key / Rival Trainers Only", Location = new Point(270, 120), AutoSize = true };
        CHK_SpeciesMoves = new CheckBox { Text = "All Species Base Stats && Moves", Location = new Point(14, 146), AutoSize = true };

        CHK_Trainers.CheckedChanged += (_, _) => CHK_KeyTrainersOnly.Enabled = CHK_Trainers.Checked;
        CHK_WriteTxt.CheckedChanged += (_, _) => gbSections.Enabled = CHK_WriteTxt.Checked;

        gbSections.Controls.AddRange(
        [
            CHK_Starters, CHK_TMsHMs, CHK_MoveTutors, CHK_Trades, CHK_FieldItems,
            CHK_Marts, CHK_StaticGifts, CHK_Wild, CHK_Trainers, CHK_KeyTrainersOnly, CHK_SpeciesMoves,
        ]);
        Controls.Add(gbSections);

        var lblOut = new Label
        {
            Text = "Output Folder:",
            Location = new Point(12, 286),
            AutoSize = true,
        };
        TB_OutputDir = new TextBox
        {
            Location = new Point(102, 283),
            Size = new Size(320, 22),
            Text = Path.Combine(Application.StartupPath, "Export_Logs"),
        };
        var btnBrowse = new Button
        {
            Text = "Browse...",
            Location = new Point(428, 282),
            Size = new Size(80, 24),
            UseVisualStyleBackColor = true,
        };
        btnBrowse.Click += (_, _) =>
        {
            using var fbd = new FolderBrowserDialog { SelectedPath = TB_OutputDir.Text };
            if (fbd.ShowDialog(this) == DialogResult.OK)
                TB_OutputDir.Text = fbd.SelectedPath;
        };

        L_LastResult = new Label
        {
            Location = new Point(12, 316),
            Size = new Size(496, 46),
            ForeColor = SystemColors.ControlText,
        };

        B_Generate = new Button
        {
            Text = "Generate Reports",
            Location = new Point(12, 374),
            Size = new Size(135, 28),
            UseVisualStyleBackColor = true,
        };
        B_Generate.Click += B_Generate_Click;

        B_OpenFolder = new Button
        {
            Text = "Open Folder",
            Location = new Point(155, 374),
            Size = new Size(100, 28),
            UseVisualStyleBackColor = true,
            Enabled = Directory.Exists(TB_OutputDir.Text),
        };
        B_OpenFolder.Click += (_, _) =>
        {
            if (Directory.Exists(TB_OutputDir.Text))
                Process.Start(new ProcessStartInfo { FileName = TB_OutputDir.Text, UseShellExecute = true });
        };

        B_Close = new Button
        {
            Text = "Close",
            Location = new Point(428, 374),
            Size = new Size(80, 28),
            UseVisualStyleBackColor = true,
        };
        B_Close.Click += (_, _) => Close();

        Controls.AddRange([lblOut, TB_OutputDir, btnBrowse, L_LastResult, B_Generate, B_OpenFolder, B_Close]);
    }

    private void B_Generate_Click(object sender, EventArgs e)
    {
        if (!CHK_WriteTxt.Checked && !CHK_WriteJson.Checked)
        {
            WinFormsUtil.Alert("Select at least one output format (.txt or .json).");
            return;
        }

        var opts = new SpoilerExportOptions
        {
            WriteUserSpoilerTxt = CHK_WriteTxt.Checked,
            WriteDevAuditJson = CHK_WriteJson.Checked,
            IncludeStarters = CHK_Starters.Checked,
            IncludeTMsHMs = CHK_TMsHMs.Checked,
            IncludeMoveTutors = CHK_MoveTutors.Checked,
            IncludeTrades = CHK_Trades.Checked,
            IncludeFieldItems = CHK_FieldItems.Checked,
            IncludeMarts = CHK_Marts.Checked,
            IncludeStaticGifts = CHK_StaticGifts.Checked,
            IncludeWildEncounters = CHK_Wild.Checked,
            IncludeTrainers = CHK_Trainers.Checked,
            KeyTrainersOnly = CHK_KeyTrainersOnly.Checked,
            IncludeSpeciesAndMoves = CHK_SpeciesMoves.Checked,
        };

        Cursor = Cursors.WaitCursor;
        B_Generate.Enabled = false;
        try
        {
            string backupDir = Path.Combine(Application.StartupPath, "PatchBackups");
            var res = RomAuditExporter.Export(
                Main.Config,
                Main.RomFSPath,
                Main.ExeFSPath,
                TB_OutputDir.Text,
                opts,
                backupDir,
                sessionSnapshot);

            B_OpenFolder.Enabled = true;
            L_LastResult.Text = $"Generated! Diagnostics: {res.ErrorCount} errors, {res.WarningCount} warnings."
                + (res.UserSpoilerTxtPath != null ? $"\r\nTXT: {Path.GetFileName(res.UserSpoilerTxtPath)}" : "")
                + (res.DevAuditJsonPath != null ? $"   JSON: {Path.GetFileName(res.DevAuditJsonPath)}" : "");

            WinFormsUtil.Alert(
                "Reports generated successfully!",
                $"Errors: {res.ErrorCount} | Warnings: {res.WarningCount}\nSaved to: {TB_OutputDir.Text}");
        }
        catch (Exception ex)
        {
            WinFormsUtil.Error("Failed to generate reports.", ex.Message);
        }
        finally
        {
            Cursor = Cursors.Default;
            B_Generate.Enabled = true;
        }
    }
}
