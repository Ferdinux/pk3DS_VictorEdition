using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public sealed class FieldItemsExclusionForm : Form
{
    private sealed class ItemEntry(ushort id, string name)
    {
        public ushort Id { get; } = id;
        public string Name { get; } = name;
        public override string ToString() => $"{Name} ({Id})";
    }

    private readonly IReadOnlyList<(ushort Id, string Name)> validItems;
    private readonly HashSet<int> validItemIds;
    private readonly ISet<int> defaultBadItems;
    private readonly IReadOnlyList<(string Label, int[] ItemIds)> quickToggleGroups;
    private readonly string presetsDirectory;

    private readonly TextBox TB_Search;
    private readonly ComboBox CB_Filter;
    private readonly Label L_Count;
    private readonly CheckedListBox CLB_Items;
    private readonly Button B_QuickToggles;
    private readonly Button B_Presets;
    private ContextMenuStrip activeMenu;

    private bool updatingList;

    public HashSet<int> ExcludedItems { get; }

    public FieldItemsExclusionForm(
        IReadOnlyList<(ushort Id, string Name)> validItems,
        ISet<int> currentExcluded,
        ISet<int> defaultBadItems,
        string presetsDirectory,
        string formTitle = "Excluded Field Items",
        IReadOnlyList<(string Label, int[] ItemIds)> quickToggleGroups = null)
    {
        this.validItems = validItems ?? throw new ArgumentNullException(nameof(validItems));
        this.defaultBadItems = defaultBadItems ?? throw new ArgumentNullException(nameof(defaultBadItems));
        this.presetsDirectory = presetsDirectory;
        this.quickToggleGroups = quickToggleGroups ?? FieldItemHandler.GetQuickToggleGroups();

        validItemIds = new HashSet<int>(validItems.Select(x => (int)x.Id));
        ExcludedItems = new HashSet<int>(((IEnumerable<int>)currentExcluded ?? Array.Empty<int>()).Where(validItemIds.Contains));

        Name = "FieldItemsExclusionForm";
        Text = string.IsNullOrWhiteSpace(formTitle) ? "Excluded Field Items" : formTitle;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(660, 460);
        Size = new Size(680, 540);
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
            Size = new Size(250, 23),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
        };
        TB_Search.TextChanged += (_, _) => PopulateList();

        var lblFilter = new Label
        {
            Text = "Filter:",
            AutoSize = true,
            Location = new Point(324, 15),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };

        CB_Filter = new ComboBox
        {
            Location = new Point(366, 12),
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

        CLB_Items = new CheckedListBox
        {
            Location = new Point(12, 64),
            Size = new Size(640, 384),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            CheckOnClick = true,
            IntegralHeight = false,
        };
        CLB_Items.ItemCheck += CLB_Items_ItemCheck;

        var bDefault = new Button
        {
            Text = "Default (Bad Items)",
            Location = new Point(12, 458),
            Size = new Size(122, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        bDefault.Click += (_, _) =>
        {
            ExcludedItems.Clear();
            foreach (int id in this.defaultBadItems)
            {
                if (validItemIds.Contains(id))
                    ExcludedItems.Add(id);
            }
            PopulateList();
        };

        var bUncheckAll = new Button
        {
            Text = "Uncheck All",
            Location = new Point(138, 458),
            Size = new Size(82, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        bUncheckAll.Click += (_, _) =>
        {
            ExcludedItems.Clear();
            PopulateList();
        };

        var bCheckAll = new Button
        {
            Text = "Check All",
            Location = new Point(224, 458),
            Size = new Size(72, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        bCheckAll.Click += (_, _) =>
        {
            foreach (int id in validItemIds)
                ExcludedItems.Add(id);
            PopulateList();
        };

        B_QuickToggles = new Button
        {
            Text = "Quick Toggles \u25BE",
            Location = new Point(300, 458),
            Size = new Size(104, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        B_QuickToggles.Click += B_QuickToggles_Click;

        B_Presets = new Button
        {
            Text = "Presets \u25BE",
            Location = new Point(408, 458),
            Size = new Size(78, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        B_Presets.Click += B_Presets_Click;

        var bOK = new Button
        {
            Text = "OK",
            Location = new Point(504, 458),
            Size = new Size(72, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };
        bOK.Click += (_, _) =>
        {
            if (ExcludedItems.Count >= validItems.Count)
            {
                WinFormsUtil.Alert("You excluded every item! Leave at least one item unchecked.");
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        };

        var bCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(580, 458),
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
            lblSearch, TB_Search, lblFilter, CB_Filter, L_Count, CLB_Items,
            bDefault, bUncheckAll, bCheckAll, B_QuickToggles, B_Presets, bOK, bCancel,
        ]);

        PopulateList();
        Disposed += (_, _) => activeMenu?.Dispose();
    }

    private void PopulateList()
    {
        updatingList = true;
        CLB_Items.BeginUpdate();
        try
        {
            CLB_Items.Items.Clear();
            string query = TB_Search.Text.Trim();
            int filterIdx = CB_Filter.SelectedIndex;

            foreach (var (id, name) in validItems)
            {
                bool isExcluded = ExcludedItems.Contains(id);
                if (filterIdx == 1 && !isExcluded)
                    continue;
                if (filterIdx == 2 && isExcluded)
                    continue;

                if (query.Length > 0 &&
                    !name.Contains(query, StringComparison.CurrentCultureIgnoreCase) &&
                    !id.ToString().Contains(query, StringComparison.Ordinal))
                {
                    continue;
                }

                CLB_Items.Items.Add(new ItemEntry(id, name), isExcluded);
            }
        }
        finally
        {
            CLB_Items.EndUpdate();
            updatingList = false;
        }

        UpdateCountLabel();
    }

    private void CLB_Items_ItemCheck(object sender, ItemCheckEventArgs e)
    {
        if (updatingList)
            return;
        if (CLB_Items.Items[e.Index] is not ItemEntry entry)
            return;

        if (e.NewValue == CheckState.Checked)
            ExcludedItems.Add(entry.Id);
        else
            ExcludedItems.Remove(entry.Id);

        UpdateCountLabel();
    }

    private void UpdateCountLabel()
    {
        int total = validItems.Count;
        int excluded = ExcludedItems.Count;
        int allowed = total - excluded;
        L_Count.Text = $"Excluded: {excluded} / {total} ({allowed} allowed)";
        L_Count.ForeColor = allowed == 0 ? Color.Firebrick : SystemColors.ControlText;
    }

    private void B_QuickToggles_Click(object sender, EventArgs e)
    {
        activeMenu?.Dispose();
        var menu = new ContextMenuStrip();
        activeMenu = menu;
        foreach (var (label, rawIds) in quickToggleGroups)
        {
            int[] groupIds = rawIds.Where(validItemIds.Contains).Distinct().ToArray();
            if (groupIds.Length == 0)
                continue;

            bool allExcluded = groupIds.All(ExcludedItems.Contains);
            var item = new ToolStripMenuItem(label)
            {
                Checked = allExcluded,
            };
            item.Click += (_, _) =>
            {
                if (allExcluded)
                {
                    foreach (int id in groupIds)
                        ExcludedItems.Remove(id);
                }
                else
                {
                    foreach (int id in groupIds)
                        ExcludedItems.Add(id);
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

        var saveItem = new ToolStripMenuItem("Save Preset...");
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
            Title = "Save Excluded Items Preset",
            InitialDirectory = presetsDirectory,
            Filter = "Preset files (*.txt)|*.txt|All files (*.*)|*.*",
            DefaultExt = "txt",
            FileName = "Hardlocke.txt",
        };
        if (sfd.ShowDialog(this) != DialogResult.OK)
            return;

        WriteExcludedFile(sfd.FileName, ExcludedItems, validItems);
        WinFormsUtil.Alert("Preset saved!");
    }

    private void LoadPreset()
    {
        if (!string.IsNullOrEmpty(presetsDirectory))
            Directory.CreateDirectory(presetsDirectory);
        using var ofd = new OpenFileDialog
        {
            Title = "Load Excluded Items Preset",
            InitialDirectory = presetsDirectory,
            Filter = "Preset files (*.txt)|*.txt|All files (*.*)|*.*",
        };
        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;

        var loaded = ReadExcludedFile(ofd.FileName, validItemIds);
        ExcludedItems.Clear();
        foreach (int id in loaded)
            ExcludedItems.Add(id);
        PopulateList();
    }

    public static void WriteExcludedFile(string path, ISet<int> excluded, IReadOnlyList<(ushort Id, string Name)> validItems)
    {
        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var nameLookup = validItems.ToDictionary(x => (int)x.Id, x => x.Name);
        var lines = new List<string> { "# pk3DS Field Items Excluded Preset" };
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
