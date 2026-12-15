using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using pk3DS.Core.Tools;

namespace pk3DS.WinForms;

public sealed class LayeredFsExportDialog : Form
{
    private readonly Func<RomFileSnapshot> getSessionSnapshot;
    private readonly string exHeaderPath;
    private List<ModifiedRomFile> detectedFiles = [];

    private ComboBox CB_TitleId = null!;
    private ComboBox CB_Format = null!;
    private RadioButton RB_SessionDiff = null!;
    private RadioButton RB_CleanBaseDiff = null!;
    private TextBox TB_CleanBaseDir = null!;
    private Button B_BrowseCleanBase = null!;
    private ListBox LB_ModifiedFiles = null!;
    private Label L_PreviewSummary = null!;
    private TextBox TB_OutputDir = null!;
    private CheckBox CHK_CleanTarget = null!;
    private Button B_Export = null!;
    private Button B_OpenFolder = null!;
    private Button B_Close = null!;

    public LayeredFsExportDialog(string exHeaderPath, Func<RomFileSnapshot> getSessionSnapshot)
    {
        this.exHeaderPath = exHeaderPath;
        this.getSessionSnapshot = getSessionSnapshot;
        InitializeLayout();
        ScanModifiedFiles();
    }

    private void InitializeLayout()
    {
        Name = nameof(LayeredFsExportDialog);
        Text = "Export to LayeredFS (Citra / Azahar / Luma3DS)";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(580, 485);

        var gbTarget = new GroupBox
        {
            Text = "Target Console / Emulator Format",
            Location = new Point(12, 12),
            Size = new Size(556, 84),
        };

        var lblTid = new Label { Text = "Game Title ID:", Location = new Point(14, 25), AutoSize = true };
        CB_TitleId = new ComboBox
        {
            Location = new Point(116, 21),
            Size = new Size(424, 22),
            DropDownStyle = ComboBoxStyle.DropDown,
        };
        var candidates = LayeredFsExporter.GetCandidateTitleIds(Main.Config);
        foreach (var opt in candidates)
            CB_TitleId.Items.Add($"{opt.TitleId} - {opt.Label}");
        string defaultTid = LayeredFsExporter.DetectDefaultTitleId(Main.Config, Main.RomFSPath, exHeaderPath);
        int matchIdx = candidates.ToList().FindIndex(c => c.TitleId.Equals(defaultTid, StringComparison.OrdinalIgnoreCase));
        if (matchIdx >= 0)
            CB_TitleId.SelectedIndex = matchIdx;
        else
            CB_TitleId.Text = defaultTid;

        var lblFmt = new Label { Text = "Folder Layout:", Location = new Point(14, 53), AutoSize = true };
        CB_Format = new ComboBox
        {
            Location = new Point(116, 49),
            Size = new Size(424, 22),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        CB_Format.Items.AddRange(
        [
            "Citra / Azahar  (<TitleID>\\romfs\\... + <TitleID>\\exefs\\code.bin)",
            "Luma3DS (3DS)   (<TitleID>\\romfs\\... + <TitleID>\\code.bin)",
        ]);
        CB_Format.SelectedIndex = 0;

        gbTarget.Controls.AddRange([lblTid, CB_TitleId, lblFmt, CB_Format]);
        Controls.Add(gbTarget);

        var gbSource = new GroupBox
        {
            Text = "Modified Files Detection",
            Location = new Point(12, 102),
            Size = new Size(556, 98),
        };
        RB_SessionDiff = new RadioButton
        {
            Text = "Current session changes (automatic SHA-256 snapshot from when ROM opened)",
            Location = new Point(14, 22),
            AutoSize = true,
            Checked = true,
        };
        RB_CleanBaseDiff = new RadioButton
        {
            Text = "Compare against a clean Base ROM folder (detects edits from previous sessions too)",
            Location = new Point(14, 44),
            AutoSize = true,
        };
        TB_CleanBaseDir = new TextBox
        {
            Location = new Point(32, 67),
            Size = new Size(340, 22),
            Enabled = false,
            PlaceholderText = "Select clean ROM folder containing ExtractedRomFS & ExtractedExeFS...",
        };
        B_BrowseCleanBase = new Button
        {
            Text = "Browse...",
            Location = new Point(378, 66),
            Size = new Size(76, 24),
            Enabled = false,
            UseVisualStyleBackColor = true,
        };
        var btnScan = new Button
        {
            Text = "Refresh",
            Location = new Point(460, 66),
            Size = new Size(80, 24),
            UseVisualStyleBackColor = true,
        };

        EventHandler sourceChanged = (_, _) =>
        {
            bool useBase = RB_CleanBaseDiff.Checked;
            TB_CleanBaseDir.Enabled = useBase;
            B_BrowseCleanBase.Enabled = useBase;
            if (!useBase || Directory.Exists(TB_CleanBaseDir.Text))
                ScanModifiedFiles();
        };
        RB_SessionDiff.CheckedChanged += sourceChanged;
        RB_CleanBaseDiff.CheckedChanged += sourceChanged;
        B_BrowseCleanBase.Click += (_, _) =>
        {
            using var fbd = new FolderBrowserDialog();
            if (fbd.ShowDialog(this) == DialogResult.OK)
            {
                TB_CleanBaseDir.Text = fbd.SelectedPath;
                ScanModifiedFiles();
            }
        };
        btnScan.Click += (_, _) => ScanModifiedFiles();

        gbSource.Controls.AddRange([RB_SessionDiff, RB_CleanBaseDiff, TB_CleanBaseDir, B_BrowseCleanBase, btnScan]);
        Controls.Add(gbSource);

        var summaryFont = new Font(Font, FontStyle.Bold);
        L_PreviewSummary = new Label
        {
            Location = new Point(12, 208),
            Size = new Size(556, 18),
            Font = summaryFont,
            Text = "Scanning modified files...",
        };
        Disposed += (_, _) => summaryFont.Dispose();
        LB_ModifiedFiles = new ListBox
        {
            Location = new Point(12, 228),
            Size = new Size(556, 132),
            HorizontalScrollbar = true,
        };

        var lblOut = new Label { Text = "Export To:", Location = new Point(12, 372), AutoSize = true };
        TB_OutputDir = new TextBox
        {
            Location = new Point(82, 369),
            Size = new Size(398, 22),
            Text = Path.Combine(Application.StartupPath, "LayeredFS_Export"),
        };
        var btnOutBrowse = new Button
        {
            Text = "Browse...",
            Location = new Point(486, 368),
            Size = new Size(82, 24),
            UseVisualStyleBackColor = true,
        };
        btnOutBrowse.Click += (_, _) =>
        {
            using var fbd = new FolderBrowserDialog { SelectedPath = TB_OutputDir.Text };
            if (fbd.ShowDialog(this) == DialogResult.OK)
                TB_OutputDir.Text = fbd.SelectedPath;
        };

        CHK_CleanTarget = new CheckBox
        {
            Text = "Replace previous files inside the target <TitleID> output folder",
            Location = new Point(14, 402),
            AutoSize = true,
            Checked = true,
        };

        B_Export = new Button
        {
            Text = "Export LayeredFS",
            Location = new Point(12, 440),
            Size = new Size(140, 30),
            UseVisualStyleBackColor = true,
        };
        B_Export.Click += B_Export_Click;

        B_OpenFolder = new Button
        {
            Text = "Open Output Folder",
            Location = new Point(160, 440),
            Size = new Size(135, 30),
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
            Location = new Point(486, 440),
            Size = new Size(82, 30),
            UseVisualStyleBackColor = true,
        };
        B_Close.Click += (_, _) => Close();

        Controls.AddRange(
        [
            L_PreviewSummary, LB_ModifiedFiles,
            lblOut, TB_OutputDir, btnOutBrowse, CHK_CleanTarget,
            B_Export, B_OpenFolder, B_Close,
        ]);
    }

    private void ScanModifiedFiles()
    {
        Cursor = Cursors.WaitCursor;
        try
        {
            string baseDir = RB_CleanBaseDiff.Checked ? TB_CleanBaseDir.Text : null;
            var snapshot = getSessionSnapshot();
            detectedFiles = LayeredFsExporter.FindModifiedFiles(Main.Config, Main.RomFSPath, Main.ExeFSPath, snapshot, baseDir);

            LB_ModifiedFiles.BeginUpdate();
            LB_ModifiedFiles.Items.Clear();
            foreach (var f in detectedFiles)
            {
                string side = f.IsExeFS ? "[ExeFS]" : "[RomFS]";
                double mb = f.SizeBytes / (1024.0 * 1024.0);
                LB_ModifiedFiles.Items.Add($"{side} {f.RelativePath}  ({mb:0.00} MB - {f.ChangeReason})");
            }
            LB_ModifiedFiles.EndUpdate();

            long totalBytes = detectedFiles.Sum(f => f.SizeBytes);
            double totalMb = totalBytes / (1024.0 * 1024.0);
            if (detectedFiles.Count == 0 && snapshot == null && !RB_CleanBaseDiff.Checked)
                L_PreviewSummary.Text = "Baseline snapshot is still finishing... click Refresh in a moment.";
            else
                L_PreviewSummary.Text = $"Modified files detected: {detectedFiles.Count} ({totalMb:0.00} MB total)";

            B_Export.Enabled = detectedFiles.Count > 0;
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private string ExtractTitleId()
    {
        string raw = CB_TitleId.Text.Trim();
        int space = raw.IndexOf(' ');
        if (space > 0)
            raw = raw[..space].Trim();
        return raw;
    }

    private void B_Export_Click(object sender, EventArgs e)
    {
        string titleId = ExtractTitleId();
        if (titleId.Length != 16 || !titleId.All(Uri.IsHexDigit))
        {
            WinFormsUtil.Alert("Enter or select a valid 16-character hexadecimal Title ID (e.g. 000400000011C500).");
            return;
        }

        if (detectedFiles.Count == 0)
        {
            WinFormsUtil.Alert("No modified files detected to export.");
            return;
        }

        var fmt = CB_Format.SelectedIndex == 1 ? LayeredFsFormat.Luma3DS : LayeredFsFormat.CitraAzahar;

        try
        {
            var (folder, count, totalBytes) = LayeredFsExporter.Export(
                detectedFiles,
                TB_OutputDir.Text,
                titleId,
                fmt,
                CHK_CleanTarget.Checked);

            B_OpenFolder.Enabled = true;
            double mb = totalBytes / (1024.0 * 1024.0);
            WinFormsUtil.Alert(
                "LayeredFS export complete!",
                $"Exported {count} file(s) ({mb:0.00} MB) to:\n{folder}");
        }
        catch (Exception ex)
        {
            WinFormsUtil.Error("Failed to export LayeredFS folder.", ex.Message);
        }
    }
}
