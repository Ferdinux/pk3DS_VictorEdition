using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public sealed class MoveTutorsExclusionForm : Form
{
    private sealed class MoveEntry(MoveTutorMoveInfo info)
    {
        public ushort Id { get; } = info.Id;
        public string Name { get; } = info.Name;
        public string Display { get; } = FormatDisplay(info);

        public override string ToString() => Display;

        private static string FormatDisplay(MoveTutorMoveInfo m)
        {
            string cat = m.Category switch
            {
                0 => "Status",
                1 => "Phys",
                2 => "Spec",
                _ => $"Cat {m.Category}",
            };
            string pow = m.Power > 0 ? m.Power.ToString() : "-";
            return $"{m.Id:D3} - {m.Name} [{m.TypeName} | {cat} | Pow {pow}]";
        }
    }

    private readonly IReadOnlyList<MoveTutorMoveInfo> validMoves;
    private readonly HashSet<int> validMoveIds;
    private readonly ISet<int> defaultBrokenMoves;
    private readonly IReadOnlyDictionary<string, HashSet<int>> quickToggleGroups;
    private readonly string presetsDirectory;

    private readonly TextBox TB_Search;
    private readonly ComboBox CB_Filter;
    private readonly Label L_Count;
    private readonly CheckedListBox CLB_Moves;
    private readonly Button B_QuickToggles;
    private readonly Button B_Presets;
    private ContextMenuStrip activeMenu;

    private bool updatingList;

    public HashSet<int> ExcludedMoves { get; }

    public MoveTutorsExclusionForm(
        IReadOnlyList<MoveTutorMoveInfo> validMoves,
        ISet<int> currentExcluded,
        ISet<int> defaultBrokenMoves,
        IReadOnlyDictionary<string, HashSet<int>> quickToggleGroups,
        string presetsDirectory)
    {
        this.validMoves = validMoves ?? throw new ArgumentNullException(nameof(validMoves));
        this.defaultBrokenMoves = defaultBrokenMoves ?? throw new ArgumentNullException(nameof(defaultBrokenMoves));
        this.quickToggleGroups = quickToggleGroups ?? throw new ArgumentNullException(nameof(quickToggleGroups));
        this.presetsDirectory = presetsDirectory;

        validMoveIds = [.. validMoves.Select(m => (int)m.Id)];
        ExcludedMoves = [.. ((IEnumerable<int>)currentExcluded ?? Array.Empty<int>()).Where(validMoveIds.Contains)];

        Name = "MoveTutorsExclusionForm";
        Text = "Excluded Move Tutor Moves";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(680, 460);
        Size = new Size(720, 560);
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
            Location = new Point(62, 12),
            Size = new Size(290, 23),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
        };
        TB_Search.TextChanged += (_, _) => PopulateList();

        var lblFilter = new Label
        {
            Text = "Filter:",
            AutoSize = true,
            Location = new Point(364, 15),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };

        CB_Filter = new ComboBox
        {
            Location = new Point(406, 12),
            Size = new Size(140, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        CB_Filter.Items.AddRange(["All", "Excluded Only", "Allowed Only"]);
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

        CLB_Moves = new CheckedListBox
        {
            Location = new Point(12, 64),
            Size = new Size(680, 404),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            CheckOnClick = true,
            IntegralHeight = false,
        };
        CLB_Moves.ItemCheck += CLB_Moves_ItemCheck;

        var bDefault = new Button
        {
            Text = "Default (Broken Moves)",
            Location = new Point(12, 478),
            Size = new Size(140, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        bDefault.Click += (_, _) =>
        {
            ExcludedMoves.Clear();
            foreach (int id in this.defaultBrokenMoves)
            {
                if (validMoveIds.Contains(id))
                    ExcludedMoves.Add(id);
            }
            PopulateList();
        };

        var bUncheckAll = new Button
        {
            Text = "Uncheck All",
            Location = new Point(156, 478),
            Size = new Size(82, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        bUncheckAll.Click += (_, _) =>
        {
            ExcludedMoves.Clear();
            PopulateList();
        };

        var bCheckAll = new Button
        {
            Text = "Check All",
            Location = new Point(242, 478),
            Size = new Size(72, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        bCheckAll.Click += (_, _) =>
        {
            foreach (int id in validMoveIds)
                ExcludedMoves.Add(id);
            PopulateList();
        };

        B_QuickToggles = new Button
        {
            Text = "Quick Toggles \u25BE",
            Location = new Point(318, 478),
            Size = new Size(104, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        B_QuickToggles.Click += B_QuickToggles_Click;

        B_Presets = new Button
        {
            Text = "Presets \u25BE",
            Location = new Point(426, 478),
            Size = new Size(78, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        B_Presets.Click += B_Presets_Click;

        var bOK = new Button
        {
            Text = "OK",
            Location = new Point(544, 478),
            Size = new Size(72, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };
        bOK.Click += (_, _) =>
        {
            if (ExcludedMoves.Count >= validMoves.Count)
            {
                WinFormsUtil.Alert("You excluded every move! Leave enough moves unchecked to fill the tutors.");
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        };

        var bCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(620, 478),
            Size = new Size(72, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };
        bCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        Controls.AddRange(
        [
            lblSearch, TB_Search, lblFilter, CB_Filter, L_Count, CLB_Moves,
            bDefault, bUncheckAll, bCheckAll, B_QuickToggles, B_Presets, bOK, bCancel,
        ]);

        PopulateList();
        Disposed += (_, _) => activeMenu?.Dispose();
    }

    private void PopulateList()
    {
        updatingList = true;
        CLB_Moves.BeginUpdate();
        try
        {
            CLB_Moves.Items.Clear();
            string query = TB_Search.Text.Trim();
            int filterIdx = CB_Filter.SelectedIndex;

            foreach (var move in validMoves)
            {
                bool isExcluded = ExcludedMoves.Contains(move.Id);
                if (filterIdx == 1 && !isExcluded)
                    continue;
                if (filterIdx == 2 && isExcluded)
                    continue;

                if (query.Length > 0 &&
                    !move.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) &&
                    !move.TypeName.Contains(query, StringComparison.CurrentCultureIgnoreCase) &&
                    !move.Id.ToString().Contains(query, StringComparison.Ordinal))
                {
                    continue;
                }

                CLB_Moves.Items.Add(new MoveEntry(move), isExcluded);
            }
        }
        finally
        {
            CLB_Moves.EndUpdate();
            updatingList = false;
        }

        UpdateCountLabel();
    }

    private void CLB_Moves_ItemCheck(object sender, ItemCheckEventArgs e)
    {
        if (updatingList)
            return;
        if (CLB_Moves.Items[e.Index] is not MoveEntry entry)
            return;

        if (e.NewValue == CheckState.Checked)
            ExcludedMoves.Add(entry.Id);
        else
            ExcludedMoves.Remove(entry.Id);

        UpdateCountLabel();
    }

    private void UpdateCountLabel()
    {
        int total = validMoves.Count;
        int excluded = ExcludedMoves.Count;
        int allowed = total - excluded;
        L_Count.Text = $"Excluded: {excluded} / {total} moves ({allowed} allowed; checked = will NOT appear in Move Tutors)";
        L_Count.ForeColor = allowed == 0 ? Color.Firebrick : SystemColors.ControlText;
    }

    private void B_QuickToggles_Click(object sender, EventArgs e)
    {
        activeMenu?.Dispose();
        var menu = new ContextMenuStrip();
        activeMenu = menu;
        foreach (var (label, rawIds) in quickToggleGroups)
        {
            int[] groupIds = rawIds.Where(validMoveIds.Contains).Distinct().ToArray();
            if (groupIds.Length == 0)
                continue;

            bool allExcluded = groupIds.All(ExcludedMoves.Contains);
            var item = new ToolStripMenuItem($"{label} ({groupIds.Length})")
            {
                Checked = allExcluded,
            };
            item.Click += (_, _) =>
            {
                if (allExcluded)
                {
                    foreach (int id in groupIds)
                        ExcludedMoves.Remove(id);
                }
                else
                {
                    foreach (int id in groupIds)
                        ExcludedMoves.Add(id);
                }
                PopulateList();
            };
            menu.Items.Add(item);
        }

        menu.Show(B_QuickToggles, new Point(0, B_QuickToggles.Height));
    }

    private void B_Presets_Click(object sender, EventArgs e)
    {
        activeMenu?.Dispose();
        var menu = new ContextMenuStrip();
        activeMenu = menu;

        var saveItem = new ToolStripMenuItem("Save Preset As...");
        saveItem.Click += (_, _) => SavePreset();

        var loadItem = new ToolStripMenuItem("Load Preset...");
        loadItem.Click += (_, _) => LoadPreset();

        menu.Items.Add(saveItem);
        menu.Items.Add(loadItem);
        menu.Show(B_Presets, new Point(0, B_Presets.Height));
    }

    private void SavePreset()
    {
        if (!string.IsNullOrEmpty(presetsDirectory))
            Directory.CreateDirectory(presetsDirectory);
        using var sfd = new SaveFileDialog
        {
            Title = "Save Excluded Move Tutor Moves Preset",
            InitialDirectory = presetsDirectory,
            Filter = "Preset files (*.txt)|*.txt|All files (*.*)|*.*",
            DefaultExt = "txt",
            FileName = "TutorExclusions.txt",
        };
        if (sfd.ShowDialog(this) != DialogResult.OK)
            return;

        WriteExcludedFile(sfd.FileName, ExcludedMoves, validMoves);
        WinFormsUtil.Alert("Preset saved!");
    }

    private void LoadPreset()
    {
        if (!string.IsNullOrEmpty(presetsDirectory))
            Directory.CreateDirectory(presetsDirectory);
        using var ofd = new OpenFileDialog
        {
            Title = "Load Excluded Move Tutor Moves Preset",
            InitialDirectory = presetsDirectory,
            Filter = "Preset files (*.txt)|*.txt|All files (*.*)|*.*",
        };
        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;

        var loaded = ReadExcludedFile(ofd.FileName, validMoveIds);
        ExcludedMoves.Clear();
        foreach (int id in loaded)
            ExcludedMoves.Add(id);
        PopulateList();
    }

    public static void WriteExcludedFile(string path, ISet<int> excluded, IReadOnlyList<MoveTutorMoveInfo> validMoves)
    {
        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var nameLookup = validMoves.ToDictionary(m => (int)m.Id, m => m.Name);
        var lines = new List<string> { "# pk3DS Move Tutors Excluded Preset" };
        foreach (int id in excluded.OrderBy(x => x))
        {
            string name = nameLookup.TryGetValue(id, out string n) ? n : string.Empty;
            lines.Add(string.IsNullOrEmpty(name) ? id.ToString() : $"{id} # {name}");
        }
        File.WriteAllLines(path, lines, Encoding.UTF8);
    }

    public static HashSet<int> ReadExcludedFile(string path, ISet<int> validIds)
    {
        var result = new HashSet<int>();
        if (!File.Exists(path))
            return result;

        foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith("//", StringComparison.Ordinal))
                continue;

            int slashCut = line.IndexOf("//", StringComparison.Ordinal);
            if (slashCut >= 0)
                line = line[..slashCut].Trim();
            int cut = line.IndexOf('#');
            if (cut >= 0)
                line = line[..cut].Trim();

            string token = line.Split([' ', '\t', ','], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (int.TryParse(token, out int id) && validIds.Contains(id))
                result.Add(id);
        }
        return result;
    }
}
