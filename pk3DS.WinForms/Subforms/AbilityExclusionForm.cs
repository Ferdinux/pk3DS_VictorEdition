using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using pk3DS.Core;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public sealed class AbilityExclusionForm : Form
{
    private sealed class AbilityEntry(int id, string name)
    {
        public int Id { get; } = id;
        public string Name { get; } = name;
        public override string ToString() => $"{Name} ({Id})";
    }

    private readonly GameConfig config;
    private readonly IReadOnlyList<(int Id, string Name)> validAbilities;
    private readonly HashSet<int> validIds;
    private readonly string[] abilityNames;
    private readonly string presetsDirectory;

    private readonly TextBox TB_Search;
    private readonly ComboBox CB_Filter;
    private readonly Label L_Count;
    private readonly CheckedListBox CLB_Abilities;
    private readonly ToolTip toolTip;

    private bool updatingList;

    public HashSet<int> BannedAbilities { get; }

    public AbilityExclusionForm(
        GameConfig config,
        string[] abilityNames,
        ISet<int> currentBanned,
        string presetsDirectory)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        this.abilityNames = abilityNames ?? throw new ArgumentNullException(nameof(abilityNames));
        this.presetsDirectory = presetsDirectory;

        int maxAbil = Math.Min(config.Info.MaxAbilityID, abilityNames.Length - 1);
        var entries = new List<(int Id, string Name)>(maxAbil);
        for (int i = 1; i <= maxAbil; i++)
        {
            string n = string.IsNullOrWhiteSpace(abilityNames[i]) ? $"Ability {i}" : abilityNames[i];
            entries.Add((i, n));
        }
        validAbilities = entries.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
        validIds = new HashSet<int>(entries.Select(e => e.Id));
        BannedAbilities = new HashSet<int>(((IEnumerable<int>)currentBanned ?? Array.Empty<int>()).Where(validIds.Contains));

        Name = "AbilityExclusionForm";
        Text = $"Banned Abilities ({TrainerTierClassifier.GetGameKey(config)})";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(700, 500);
        Size = new Size(720, 560);
        MaximizeBox = false;
        MinimizeBox = false;

        toolTip = new ToolTip
        {
            AutoPopDelay = 12000,
            InitialDelay = 300,
            ReshowDelay = 150,
            ShowAlways = true,
        };
        Disposed += (_, _) => toolTip.Dispose();

        var lblSearch = new Label
        {
            Text = "Search:",
            AutoSize = true,
            Location = new Point(12, 15),
        };

        TB_Search = new TextBox
        {
            Location = new Point(62, 12),
            Size = new Size(270, 23),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
        };
        TB_Search.TextChanged += (_, _) => PopulateList();

        var lblFilter = new Label
        {
            Text = "Filter:",
            AutoSize = true,
            Location = new Point(344, 15),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };

        CB_Filter = new ComboBox
        {
            Location = new Point(386, 12),
            Size = new Size(140, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        CB_Filter.Items.AddRange(["All Abilities", "Banned Only", "Allowed Only"]);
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

        CLB_Abilities = new CheckedListBox
        {
            Location = new Point(12, 64),
            Size = new Size(514, 412),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            CheckOnClick = true,
            IntegralHeight = false,
        };
        CLB_Abilities.ItemCheck += CLB_Abilities_ItemCheck;

        int btnX = 538;
        int btnW = 154;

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

        var bToggleUseless = new Button
        {
            Text = "Toggle Useless / Form",
            Location = new Point(btnX, 138),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bToggleUseless.Click += (_, _) => ToggleCategory(AbilityFilterCatalog.GetUselessOrFormAbilities(this.config));
        toolTip.SetToolTip(bToggleUseless, "Forecast, Multitype, Flower Gift, Zen Mode, Stance Change (and Shields Down, Schooling, Disguise, Battle Bond, Power Construct, RKS System in Gen 7).");

        var bToggleNegative = new Button
        {
            Text = "Toggle Negative",
            Location = new Point(btnX, 170),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bToggleNegative.Click += (_, _) => ToggleCategory(AbilityFilterCatalog.GetNegativeAbilities(this.config));
        toolTip.SetToolTip(bToggleNegative, "Truant, Stall, Klutz, Slow Start, Defeatist.");

        var bToggleTrapping = new Button
        {
            Text = "Toggle Trapping",
            Location = new Point(btnX, 202),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bToggleTrapping.Click += (_, _) => ToggleCategory(AbilityFilterCatalog.GetTrappingAbilities(this.config));
        toolTip.SetToolTip(bToggleTrapping, "Shadow Tag, Magnet Pull, Arena Trap.");

        var bToggleBad = new Button
        {
            Text = "Toggle Bad / Doubles",
            Location = new Point(btnX, 234),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bToggleBad.Click += (_, _) => ToggleCategory(AbilityFilterCatalog.GetBadOrDoublesAbilities(this.config));
        toolTip.SetToolTip(bToggleBad, "Plus, Minus, Anticipation, Forewarn, Frisk, Honey Gather, Aura Break, Healer, Friend Guard, Telepathy, Symbiosis, Battery, Receiver, Power of Alchemy.");

        var bDefaultPreset = new Button
        {
            Text = "Default Preset",
            Location = new Point(btnX, 276),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bDefaultPreset.Click += (_, _) =>
        {
            BannedAbilities.Clear();
            BannedAbilities.UnionWith(AbilityFilterCatalog.GetDefaultBannedAbilities(this.config));
            PopulateList();
        };
        toolTip.SetToolTip(bDefaultPreset, "Resets the ban list to Wonder Guard + Useless/Form + Negative + Trapping abilities.");

        var bLoadPreset = new Button
        {
            Text = "Load Preset...",
            Location = new Point(btnX, 318),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bLoadPreset.Click += B_LoadPreset_Click;

        var bSavePreset = new Button
        {
            Text = "Save Preset...",
            Location = new Point(btnX, 350),
            Size = new Size(btnW, 27),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        bSavePreset.Click += B_SavePreset_Click;

        var bOk = new Button
        {
            Text = "OK",
            Location = new Point(526, 486),
            Size = new Size(80, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            DialogResult = DialogResult.OK,
        };

        var bCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(612, 486),
            Size = new Size(80, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            DialogResult = DialogResult.Cancel,
        };

        AcceptButton = bOk;
        CancelButton = bCancel;

        Controls.AddRange(
        [
            lblSearch, TB_Search, lblFilter, CB_Filter, L_Count, CLB_Abilities,
            bCheckShown, bUncheckShown,
            bToggleUseless, bToggleNegative, bToggleTrapping, bToggleBad,
            bDefaultPreset, bLoadPreset, bSavePreset,
            bOk, bCancel,
        ]);

        PopulateList();
    }

    private void PopulateList()
    {
        string query = TB_Search.Text.Trim();
        int filterIdx = CB_Filter.SelectedIndex;

        updatingList = true;
        CLB_Abilities.BeginUpdate();
        try
        {
            CLB_Abilities.Items.Clear();
            foreach (var (id, name) in validAbilities)
            {
                bool isBanned = BannedAbilities.Contains(id);
                if (filterIdx == 1 && !isBanned) continue;
                if (filterIdx == 2 && isBanned) continue;

                if (query.Length > 0 &&
                    name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                    !id.ToString().Contains(query, StringComparison.Ordinal))
                {
                    continue;
                }

                CLB_Abilities.Items.Add(new AbilityEntry(id, name), isBanned);
            }
        }
        finally
        {
            CLB_Abilities.EndUpdate();
            updatingList = false;
        }

        UpdateCountLabel();
    }

    private void CLB_Abilities_ItemCheck(object sender, ItemCheckEventArgs e)
    {
        if (updatingList || CLB_Abilities.Items[e.Index] is not AbilityEntry entry)
            return;

        if (e.NewValue == CheckState.Checked)
            BannedAbilities.Add(entry.Id);
        else
            BannedAbilities.Remove(entry.Id);

        UpdateCountLabel();
    }

    private void SetShownChecked(bool check)
    {
        updatingList = true;
        CLB_Abilities.BeginUpdate();
        try
        {
            for (int i = 0; i < CLB_Abilities.Items.Count; i++)
            {
                if (CLB_Abilities.Items[i] is AbilityEntry entry)
                {
                    if (check)
                        BannedAbilities.Add(entry.Id);
                    else
                        BannedAbilities.Remove(entry.Id);
                    CLB_Abilities.SetItemChecked(i, check);
                }
            }
        }
        finally
        {
            CLB_Abilities.EndUpdate();
            updatingList = false;
        }

        UpdateCountLabel();
    }

    private void ToggleCategory(IReadOnlyList<int> categoryIds)
    {
        if (categoryIds.Count == 0)
            return;

        // If all items in category are already banned, unban them; otherwise ban all of them.
        bool allPresent = categoryIds.All(BannedAbilities.Contains);
        if (allPresent)
        {
            foreach (int id in categoryIds)
                BannedAbilities.Remove(id);
        }
        else
        {
            foreach (int id in categoryIds)
            {
                if (validIds.Contains(id))
                    BannedAbilities.Add(id);
            }
        }

        PopulateList();
    }

    private void UpdateCountLabel()
    {
        L_Count.Text = $"Banned: {BannedAbilities.Count} / {validAbilities.Count}";
    }

    private void B_LoadPreset_Click(object sender, EventArgs e)
    {
        if (!string.IsNullOrEmpty(presetsDirectory))
            Directory.CreateDirectory(presetsDirectory);
        using var ofd = new OpenFileDialog
        {
            Title = "Load Banned Abilities Preset",
            Filter = "Text Files|*.txt|All Files|*.*",
            InitialDirectory = presetsDirectory,
        };
        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;

        var loaded = AbilityBanStore.ReadBannedFile(ofd.FileName, config.Info.MaxAbilityID);
        BannedAbilities.Clear();
        BannedAbilities.UnionWith(loaded.Where(validIds.Contains));
        PopulateList();
    }

    private void B_SavePreset_Click(object sender, EventArgs e)
    {
        if (!string.IsNullOrEmpty(presetsDirectory))
            Directory.CreateDirectory(presetsDirectory);
        using var sfd = new SaveFileDialog
        {
            Title = "Save Banned Abilities Preset",
            Filter = "Text Files|*.txt",
            InitialDirectory = presetsDirectory,
            FileName = $"banned_{TrainerTierClassifier.GetGameKey(config)}.txt",
        };
        if (sfd.ShowDialog(this) != DialogResult.OK)
            return;

        AbilityBanStore.WriteBannedFile(sfd.FileName, BannedAbilities, abilityNames);
    }
}
