using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using pk3DS.Core;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public sealed class InGameTradesEditor : Form
{
    private sealed class ComboIntItem(int id, string text)
    {
        public int Id { get; } = id;
        public string Text { get; } = text;
    }

    private readonly EditorSession session;
    private readonly InGameTradeHandler handler;
    private readonly FieldItemHandler fieldItemHandler;
    private readonly List<InGameTradeEntry> entries;
    private readonly List<(ushort Id, string Name)> validNonTMItems = [];
    private readonly HashSet<int> validNonTMIds = [];
    private HashSet<int> excludedItems = [];
    private readonly string[] speciesNames;
    private readonly string[] itemNames;
    private readonly string[] natureNames;

    private string FieldItemPresetsDirectory => Path.Combine(Application.StartupPath, "FieldItemPresets");
    private string LastExcludedPath => Path.Combine(FieldItemPresetsDirectory, $"last_excluded_{fieldItemHandler.GameKey}.txt");

    private readonly Label L_Summary;
    private readonly GroupBox GB_SpeciesMode;
    private readonly RadioButton RB_GivenOnly;
    private readonly RadioButton RB_GivenAndReq;
    private readonly CheckBox CHK_AllowLegendaries;
    private readonly CheckBox CHK_SimilarBST;
    private readonly CheckBox CHK_AllowAltForms;
    private readonly CheckBox CHK_UpdateDialogues;

    private readonly GroupBox GB_Attributes;
    private readonly CheckBox CHK_RandomNicknames;
    private readonly CheckBox CHK_RandomOT;
    private readonly CheckBox CHK_RandomItems;
    private readonly CheckBox CHK_BanBadItems;
    private readonly Button B_ConfigureExcluded;
    private readonly CheckBox CHK_RandomNature;
    private readonly CheckBox CHK_RandomAbility;
    private readonly ComboBox CB_IVMode;

    private readonly DataGridView DGV_Trades;
    private readonly GroupBox GB_Details;

    private readonly ComboBox CB_Requested;
    private readonly ComboBox CB_Given;
    private readonly NumericUpDown NUD_Form;
    private readonly NumericUpDown NUD_Level;
    private readonly ComboBox CB_HeldItem;
    private readonly ComboBox CB_Nature;
    private readonly ComboBox CB_Ability;
    private readonly ComboBox CB_Gender;
    private readonly TextBox TB_Nickname;
    private readonly TextBox TB_OTName;
    private readonly NumericUpDown NUD_OTID;
    private readonly NumericUpDown[] NUD_IVs;
    private readonly Label L_DetailNote;

    private readonly Button B_Randomize;
    private readonly Button B_Reset;
    private readonly Button B_Save;
    private readonly Button B_Cancel;

    private int selectedIndex = -1;
    private bool isUpdatingGrid;
    private bool isUpdatingDetails;
    private readonly (ushort Req, ushort Given, byte Form, byte Level, ushort Item, byte Nature, byte Ability, byte Gender, ushort OTID, string Nick, string OT, int[] IVs)[] initialEntries;

    public InGameTradesEditor()
    {
        Name = "InGameTradesEditor";
        Text = "In-Game Trades Editor & Randomizer";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(920, 660);
        Size = new Size(980, 700);

        speciesNames = Main.Config.GetText(TextName.SpeciesNames);
        itemNames = Main.Config.GetText(TextName.ItemNames);
        natureNames = Main.Config.GetText(TextName.Natures);

        handler = new InGameTradeHandler(Main.Config, Main.ExeFSPath);
        try
        {
            entries = handler.Load();
        }
        catch (Exception ex)
        {
            WinFormsUtil.Error("Could not load In-Game Trades.", ex.Message);
            Dispose();
            return;
        }
        initialEntries = entries.Select(t => (
            t.CurrentRequestedSpecies,
            t.CurrentGivenSpecies,
            t.CurrentForm,
            t.CurrentLevel,
            t.CurrentHeldItem,
            t.CurrentNature,
            t.CurrentAbility,
            t.CurrentGender,
            t.CurrentOTID,
            t.CurrentNickname,
            t.CurrentOTName,
            (int[])t.CurrentIVs.Clone())).ToArray();

        fieldItemHandler = new FieldItemHandler(Main.Config, Main.ExeFSPath);
        if (fieldItemHandler.IsSupported)
        {
            validNonTMItems = fieldItemHandler.GetValidNonTMItems();
            validNonTMIds = new HashSet<int>(validNonTMItems.Select(x => (int)x.Id));
            excludedItems = File.Exists(LastExcludedPath)
                ? FieldItemsExclusionForm.ReadExcludedFile(LastExcludedPath, validNonTMIds)
                : fieldItemHandler.GetDefaultBadItems();
        }

        var summaryFont = new Font(Font, FontStyle.Bold);
        L_Summary = new Label
        {
            AutoSize = true,
            Location = new Point(12, 12),
            Font = summaryFont,
            Text = $"{handler.GameKey} — {entries.Count} In-Game NPC Trades " +
                   (Main.Config.Generation == 6
                       ? "(code.bin + Multi-Language GameText/StoryText)"
                       : "(Static GARC + Multi-Language StoryText)"),
        };
        Disposed += (_, _) => summaryFont.Dispose();

        // Left GroupBox: Species & Mode
        GB_SpeciesMode = new GroupBox
        {
            Text = "Species && Mode",
            Location = new Point(12, 36),
            Size = new Size(468, 154),
        };

        RB_GivenOnly = new RadioButton
        {
            Name = "RB_GivenOnly",
            Text = "Randomize Given Pokémon only",
            AutoSize = true,
            Location = new Point(12, 22),
            Checked = true,
        };
        RB_GivenAndReq = new RadioButton
        {
            Name = "RB_GivenAndReq",
            Text = "Randomize Both (Given && Requested)",
            AutoSize = true,
            Location = new Point(12, 44),
        };
        CHK_AllowLegendaries = new CheckBox
        {
            Name = "CHK_AllowLegendaries",
            Text = "Allow Legendaries",
            AutoSize = true,
            Location = new Point(12, 70),
        };
        CHK_SimilarBST = new CheckBox
        {
            Name = "CHK_SimilarBST",
            Text = "Similar Base Stat Total (BST)",
            AutoSize = true,
            Location = new Point(160, 70),
            Checked = true,
        };
        CHK_AllowAltForms = new CheckBox
        {
            Name = "CHK_AllowAltForms",
            Text = "Allow Alolan / Alt Forms (Gen 7)",
            AutoSize = true,
            Location = new Point(12, 94),
            Checked = handler.SupportsAltForms,
            Enabled = handler.SupportsAltForms,
        };
        CHK_UpdateDialogues = new CheckBox
        {
            Name = "CHK_UpdateDialogues",
            Text = "Update NPC dialogues (all ROM languages)",
            AutoSize = true,
            Location = new Point(12, 118),
            Checked = true,
        };

        GB_SpeciesMode.Controls.AddRange(
        [
            RB_GivenOnly, RB_GivenAndReq,
            CHK_AllowLegendaries, CHK_SimilarBST,
            CHK_AllowAltForms, CHK_UpdateDialogues,
        ]);

        // Right GroupBox: Received Pokémon Attributes
        GB_Attributes = new GroupBox
        {
            Text = "Received Pokémon Attributes",
            Location = new Point(488, 36),
            Size = new Size(464, 154),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
        };

        CHK_RandomNicknames = new CheckBox
        {
            Name = "CHK_RandomNicknames",
            Text = "Randomize Nicknames",
            AutoSize = true,
            Location = new Point(12, 22),
        };
        CHK_RandomOT = new CheckBox
        {
            Name = "CHK_RandomOT",
            Text = "Randomize OT Names && IDs",
            AutoSize = true,
            Location = new Point(216, 22),
        };
        CHK_RandomItems = new CheckBox
        {
            Name = "CHK_RandomItems",
            Text = "Randomize Held Items",
            AutoSize = true,
            Location = new Point(12, 46),
        };
        CHK_BanBadItems = new CheckBox
        {
            Name = "CHK_BanBadItems",
            AutoSize = true,
            Location = new Point(28, 69),
            Checked = true,
        };
        B_ConfigureExcluded = new Button
        {
            Text = "Configure...",
            Location = new Point(364, 65),
            Size = new Size(88, 23),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        B_ConfigureExcluded.Click += B_ConfigureExcluded_Click;
        CHK_RandomItems.CheckedChanged += (_, _) => UpdateHeldItemControls();
        CHK_BanBadItems.CheckedChanged += (_, _) => UpdateHeldItemControls();

        CHK_RandomNature = new CheckBox
        {
            Name = "CHK_RandomNature",
            Text = "Randomize Nature",
            AutoSize = true,
            Location = new Point(12, 95),
        };
        CHK_RandomAbility = new CheckBox
        {
            Name = "CHK_RandomAbility",
            Text = "Randomize Ability",
            AutoSize = true,
            Location = new Point(216, 95),
        };

        var lblIVMode = new Label
        {
            Text = "IVs:",
            AutoSize = true,
            Location = new Point(12, 123),
        };
        CB_IVMode = new ComboBox
        {
            Name = "CB_IVMode",
            Location = new Point(48, 119),
            Size = new Size(250, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        CB_IVMode.Items.AddRange(
        [
            "Unchanged",
            "Random (0-31)",
            "Competitive High (3x31 + 20-31)",
        ]);
        CB_IVMode.SelectedIndex = 0;

        GB_Attributes.Controls.AddRange(
        [
            CHK_RandomNicknames, CHK_RandomOT,
            CHK_RandomItems, CHK_BanBadItems, B_ConfigureExcluded,
            CHK_RandomNature, CHK_RandomAbility,
            lblIVMode, CB_IVMode,
        ]);

        // Overview DataGridView
        DGV_Trades = new DataGridView
        {
            Location = new Point(12, 198),
            Size = new Size(940, 228),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        };

        var colLock = new DataGridViewCheckBoxColumn
        {
            HeaderText = "Lock",
            ToolTipText = "Protect trade from Randomize",
            FillWeight = 6,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };
        var colIdx = new DataGridViewTextBoxColumn
        {
            HeaderText = "#",
            ReadOnly = true,
            FillWeight = 5,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };
        colIdx.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

        var colLoc = new DataGridViewTextBoxColumn { HeaderText = "Location", ReadOnly = true, FillWeight = 17, SortMode = DataGridViewColumnSortMode.NotSortable };
        var colReq = new DataGridViewTextBoxColumn { HeaderText = "Requested", ReadOnly = true, FillWeight = 16, SortMode = DataGridViewColumnSortMode.NotSortable };
        var colGiven = new DataGridViewTextBoxColumn { HeaderText = "Given", ReadOnly = true, FillWeight = 16, SortMode = DataGridViewColumnSortMode.NotSortable };
        var colLv = new DataGridViewTextBoxColumn { HeaderText = "Lv", ReadOnly = true, FillWeight = 5, SortMode = DataGridViewColumnSortMode.NotSortable };
        colLv.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        var colItem = new DataGridViewTextBoxColumn { HeaderText = "Held Item", ReadOnly = true, FillWeight = 15, SortMode = DataGridViewColumnSortMode.NotSortable };
        var colNick = new DataGridViewTextBoxColumn { HeaderText = "Nickname", ReadOnly = true, FillWeight = 10, SortMode = DataGridViewColumnSortMode.NotSortable };
        var colOT = new DataGridViewTextBoxColumn { HeaderText = "OT", ReadOnly = true, FillWeight = 10, SortMode = DataGridViewColumnSortMode.NotSortable };

        DGV_Trades.Columns.AddRange(colLock, colIdx, colLoc, colReq, colGiven, colLv, colItem, colNick, colOT);
        DGV_Trades.CurrentCellDirtyStateChanged += DGV_Trades_CurrentCellDirtyStateChanged;
        DGV_Trades.CellValueChanged += DGV_Trades_CellValueChanged;
        DGV_Trades.SelectionChanged += DGV_Trades_SelectionChanged;

        // Bottom Selected Trade Details Panel
        GB_Details = new GroupBox
        {
            Text = "Selected Trade Details",
            Location = new Point(12, 434),
            Size = new Size(940, 174),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        };

        var requestedItems = BuildSpeciesComboItems(includeAny: true);
        var givenItems = BuildSpeciesComboItems(includeAny: false);
        var heldItemItems = BuildHeldItemComboItems();

        var lblReq = new Label { Text = "Requested:", AutoSize = true, Location = new Point(12, 26) };
        CB_Requested = new ComboBox
        {
            Location = new Point(82, 22),
            Size = new Size(176, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(ComboIntItem.Text),
            ValueMember = nameof(ComboIntItem.Id),
            DataSource = requestedItems,
        };
        CB_Requested.SelectedIndexChanged += DetailFieldChanged;

        var lblGiven = new Label { Text = "Given:", AutoSize = true, Location = new Point(268, 26) };
        CB_Given = new ComboBox
        {
            Location = new Point(312, 22),
            Size = new Size(176, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(ComboIntItem.Text),
            ValueMember = nameof(ComboIntItem.Id),
            DataSource = givenItems,
        };
        CB_Given.SelectedIndexChanged += DetailFieldChanged;

        var lblForm = new Label { Text = "Form:", AutoSize = true, Location = new Point(498, 26) };
        NUD_Form = new NumericUpDown
        {
            Location = new Point(538, 23),
            Size = new Size(46, 23),
            Minimum = 0,
            Maximum = 30,
            Enabled = handler.SupportsAltForms,
        };
        NUD_Form.ValueChanged += DetailFieldChanged;

        var lblLv = new Label { Text = "Lv:", AutoSize = true, Location = new Point(594, 26) };
        NUD_Level = new NumericUpDown
        {
            Location = new Point(620, 23),
            Size = new Size(50, 23),
            Minimum = 1,
            Maximum = 100,
        };
        NUD_Level.ValueChanged += DetailFieldChanged;

        var lblItem = new Label { Text = "Item:", AutoSize = true, Location = new Point(680, 26) };
        CB_HeldItem = new ComboBox
        {
            Location = new Point(718, 22),
            Size = new Size(208, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(ComboIntItem.Text),
            ValueMember = nameof(ComboIntItem.Id),
            DataSource = heldItemItems,
        };
        CB_HeldItem.SelectedIndexChanged += DetailFieldChanged;

        // Row 2
        var lblNat = new Label { Text = "Nature:", AutoSize = true, Location = new Point(12, 58) };
        CB_Nature = new ComboBox
        {
            Location = new Point(62, 54),
            Size = new Size(120, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        int natCount = Math.Min(25, natureNames.Length);
        for (int i = 0; i < natCount; i++)
            CB_Nature.Items.Add(natureNames[i]);
        CB_Nature.SelectedIndexChanged += DetailFieldChanged;

        var lblAbil = new Label { Text = "Ability:", AutoSize = true, Location = new Point(192, 58) };
        CB_Ability = new ComboBox
        {
            Location = new Point(238, 54),
            Size = new Size(112, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        CB_Ability.Items.AddRange(["Ability 1", "Ability 2", "Hidden Ability"]);
        CB_Ability.SelectedIndexChanged += DetailFieldChanged;

        var lblGen = new Label { Text = "Gender:", AutoSize = true, Location = new Point(360, 58) };
        CB_Gender = new ComboBox
        {
            Location = new Point(412, 54),
            Size = new Size(116, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        CB_Gender.Items.AddRange(["Male", "Female", "Genderless / Any"]);
        CB_Gender.SelectedIndexChanged += DetailFieldChanged;

        var lblNick = new Label { Text = "Nick:", AutoSize = true, Location = new Point(536, 58) };
        TB_Nickname = new TextBox
        {
            Location = new Point(572, 55),
            Size = new Size(112, 23),
            MaxLength = 12,
        };
        TB_Nickname.TextChanged += DetailTextChanged;

        var lblOT = new Label { Text = "OT:", AutoSize = true, Location = new Point(692, 58) };
        TB_OTName = new TextBox
        {
            Location = new Point(720, 55),
            Size = new Size(106, 23),
            MaxLength = 12,
        };
        TB_OTName.TextChanged += DetailTextChanged;

        var lblID = new Label { Text = "ID:", AutoSize = true, Location = new Point(834, 58) };
        NUD_OTID = new NumericUpDown
        {
            Location = new Point(858, 55),
            Size = new Size(68, 23),
            Minimum = 0,
            Maximum = 65535,
        };
        NUD_OTID.ValueChanged += DetailFieldChanged;

        // Row 3: 6 IVs (internal order: 0=HP, 1=Atk, 2=Def, 3=Spe, 4=SpA, 5=SpD)
        var lblIVs = new Label { Text = "IVs (-1 = Random):", AutoSize = true, Location = new Point(12, 92) };
        // Display in standard stat order HP, Atk, Def, SpA, SpD, Spe mapped to internal indices [0,1,2,4,5,3]
        (string Label, int InternalIdx)[] ivLayout =
        [
            ("HP", 0),
            ("Atk", 1),
            ("Def", 2),
            ("SpA", 4),
            ("SpD", 5),
            ("Spe", 3),
        ];

        NUD_IVs = new NumericUpDown[6];
        int ivX = 128;
        foreach (var (lblText, internalIdx) in ivLayout)
        {
            var lblStat = new Label { Text = lblText + ":", AutoSize = true, Location = new Point(ivX, 92) };
            var nud = new NumericUpDown
            {
                Location = new Point(ivX + 34, 89),
                Size = new Size(48, 23),
                Minimum = -1,
                Maximum = 31,
            };
            nud.ValueChanged += DetailFieldChanged;
            NUD_IVs[internalIdx] = nud;
            GB_Details.Controls.Add(lblStat);
            GB_Details.Controls.Add(nud);
            ivX += 92;
        }

        L_DetailNote = new Label
        {
            AutoSize = true,
            Location = new Point(12, 130),
            ForeColor = SystemColors.GrayText,
        };

        GB_Details.Controls.AddRange(
        [
            lblReq, CB_Requested,
            lblGiven, CB_Given,
            lblForm, NUD_Form,
            lblLv, NUD_Level,
            lblItem, CB_HeldItem,
            lblNat, CB_Nature,
            lblAbil, CB_Ability,
            lblGen, CB_Gender,
            lblNick, TB_Nickname,
            lblOT, TB_OTName,
            lblID, NUD_OTID,
            lblIVs, L_DetailNote,
        ]);

        B_Randomize = new Button
        {
            Text = "Randomize",
            Location = new Point(12, 618),
            Size = new Size(124, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        B_Randomize.Click += B_Randomize_Click;

        B_Reset = new Button
        {
            Text = "Reset",
            Location = new Point(144, 618),
            Size = new Size(92, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };

        B_Save = new Button
        {
            Text = "Save",
            Location = new Point(786, 618),
            Size = new Size(80, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };

        B_Cancel = new Button
        {
            Text = "Cancel",
            Location = new Point(872, 618),
            Size = new Size(80, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };

        Controls.AddRange(
        [
            L_Summary, GB_SpeciesMode, GB_Attributes, DGV_Trades, GB_Details,
            B_Randomize, B_Reset, B_Save, B_Cancel,
        ]);

        session = EditorSession.AttachExisting(
            this,
            B_Save,
            B_Cancel,
            B_Reset,
            hasChanges: HasUnsavedChanges,
            onSave: SaveChanges,
            onReset: ResetChanges,
            onBeforeClose: () =>
            {
                RandSettings.SetFormSettings(this, GB_SpeciesMode.Controls);
                RandSettings.SetFormSettings(this, GB_Attributes.Controls);
            },
            saveTargetDescription: "Writes updated in-game trades and dialogue text to the ROM.",
            wireSaveCancelClicks: true,
            wireResetClick: true);

        RandSettings.GetFormSettings(this, GB_SpeciesMode.Controls);
        RandSettings.GetFormSettings(this, GB_Attributes.Controls);
        UpdateExclusionLabel();
        UpdateHeldItemControls();
        CHK_AllowAltForms.Enabled = handler.SupportsAltForms;
        if (!handler.SupportsAltForms)
            CHK_AllowAltForms.Checked = false;

        var tip = new ToolTip();
        Disposed += (_, _) => tip.Dispose();
        tip.SetToolTip(CHK_SimilarBST, "Picks replacement species with a Base Stat Total close to the original trade Pokémon.");
        tip.SetToolTip(CHK_AllowAltForms, "Gen 7 only: allows Alolan and alternate forms when randomizing the given Pokémon.");
        tip.SetToolTip(CHK_UpdateDialogues, "Updates NPC trade dialogue strings across all available ROM languages to match the new species names.");
        tip.SetToolTip(CHK_BanBadItems, "Excludes the selected items from randomized trade held items (shares exclusion list with Field Items).");
        tip.SetToolTip(B_ConfigureExcluded, "Opens the interactive list to inspect or customize excluded held items.");
        tip.SetToolTip(CB_IVMode, "Unchanged: keep vanilla IVs. Random: 0-31 per stat. Competitive High: three 31 IVs and remaining stats 20-31.");

        PopulateGrid(selectIndex: 0);
    }

    private List<ComboIntItem> BuildSpeciesComboItems(bool includeAny)
    {
        var items = new List<ComboIntItem>();
        if (includeAny)
            items.Add(new ComboIntItem(0, "(Any Pokémon)"));

        int max = Math.Min(Main.Config.Info.MaxSpeciesID, speciesNames.Length - 1);
        for (int i = 1; i <= max; i++)
        {
            string name = string.IsNullOrWhiteSpace(speciesNames[i]) ? $"Species #{i}" : speciesNames[i];
            items.Add(new ComboIntItem(i, $"{i:D3} - {name}"));
        }
        return items;
    }

    private List<ComboIntItem> BuildHeldItemComboItems()
    {
        var items = new List<ComboIntItem> { new(0, "(None)") };
        int max = Math.Min(Main.Config.Info.MaxItemID, itemNames.Length - 1);
        for (int i = 1; i <= max; i++)
        {
            string name = itemNames[i];
            if (!string.IsNullOrWhiteSpace(name))
                items.Add(new ComboIntItem(i, $"{i:D3} - {name}"));
        }
        return items;
    }

    private string GetSpeciesDisplay(ushort species)
    {
        if (species == 0)
            return "(Any Pokémon)";
        return species < speciesNames.Length && !string.IsNullOrWhiteSpace(speciesNames[species])
            ? speciesNames[species]
            : $"Species #{species}";
    }

    private string GetItemDisplay(ushort item)
    {
        if (item == 0)
            return "(None)";
        return item < itemNames.Length && !string.IsNullOrWhiteSpace(itemNames[item])
            ? itemNames[item]
            : $"Item #{item}";
    }

    private void PopulateGrid(int selectIndex)
    {
        isUpdatingGrid = true;
        DGV_Trades.SuspendLayout();
        try
        {
            DGV_Trades.Rows.Clear();
            foreach (var entry in entries)
            {
                string givenDisplay = entry.SupportsForm && entry.CurrentForm > 0
                    ? $"{GetSpeciesDisplay(entry.CurrentGivenSpecies)} (F{entry.CurrentForm})"
                    : GetSpeciesDisplay(entry.CurrentGivenSpecies);

                int rowIdx = DGV_Trades.Rows.Add(
                    entry.IsLocked,
                    entry.Index + 1,
                    entry.LocationHint,
                    GetSpeciesDisplay(entry.CurrentRequestedSpecies),
                    givenDisplay,
                    entry.CurrentLevel,
                    GetItemDisplay(entry.CurrentHeldItem),
                    entry.CurrentNickname,
                    entry.CurrentOTName);

                var row = DGV_Trades.Rows[rowIdx];
                row.Tag = entry;
                ApplyRowStyle(row, entry);
            }

            if (entries.Count > 0)
            {
                int target = Math.Clamp(selectIndex, 0, entries.Count - 1);
                DGV_Trades.Rows[target].Selected = true;
                selectedIndex = target;
            }
            else
            {
                selectedIndex = -1;
            }
        }
        finally
        {
            DGV_Trades.ResumeLayout();
            isUpdatingGrid = false;
        }

        LoadSelectedDetails();
    }

    private void RefreshSingleRow(int idx)
    {
        if (idx < 0 || idx >= DGV_Trades.Rows.Count)
            return;

        isUpdatingGrid = true;
        try
        {
            var row = DGV_Trades.Rows[idx];
            var entry = entries[idx];
            string givenDisplay = entry.SupportsForm && entry.CurrentForm > 0
                ? $"{GetSpeciesDisplay(entry.CurrentGivenSpecies)} (F{entry.CurrentForm})"
                : GetSpeciesDisplay(entry.CurrentGivenSpecies);

            row.Cells[0].Value = entry.IsLocked;
            row.Cells[3].Value = GetSpeciesDisplay(entry.CurrentRequestedSpecies);
            row.Cells[4].Value = givenDisplay;
            row.Cells[5].Value = entry.CurrentLevel;
            row.Cells[6].Value = GetItemDisplay(entry.CurrentHeldItem);
            row.Cells[7].Value = entry.CurrentNickname;
            row.Cells[8].Value = entry.CurrentOTName;
            ApplyRowStyle(row, entry);
        }
        finally
        {
            isUpdatingGrid = false;
        }
    }

    private static void ApplyRowStyle(DataGridViewRow row, InGameTradeEntry entry)
    {
        row.DefaultCellStyle.BackColor = entry.IsLocked
            ? Color.FromArgb(255, 248, 225)
            : entry.IsModified ? Color.FromArgb(232, 244, 255) : SystemColors.Window;
    }

    private void DGV_Trades_CurrentCellDirtyStateChanged(object sender, EventArgs e)
    {
        if (DGV_Trades.IsCurrentCellDirty && DGV_Trades.CurrentCell is DataGridViewCheckBoxCell)
            DGV_Trades.CommitEdit(DataGridViewDataErrorContexts.Commit);
    }

    private void DGV_Trades_CellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        if (isUpdatingGrid || e.RowIndex < 0 || e.ColumnIndex != 0)
            return;

        if (DGV_Trades.Rows[e.RowIndex].Tag is not InGameTradeEntry entry)
            return;

        entry.IsLocked = DGV_Trades.Rows[e.RowIndex].Cells[0].Value is bool b && b;
        ApplyRowStyle(DGV_Trades.Rows[e.RowIndex], entry);
    }

    private void DGV_Trades_SelectionChanged(object sender, EventArgs e)
    {
        if (isUpdatingGrid || DGV_Trades.SelectedRows.Count == 0)
            return;

        selectedIndex = DGV_Trades.SelectedRows[0].Index;
        LoadSelectedDetails();
    }

    private void LoadSelectedDetails()
    {
        isUpdatingDetails = true;
        try
        {
            if (selectedIndex < 0 || selectedIndex >= entries.Count)
            {
                GB_Details.Enabled = false;
                return;
            }

            GB_Details.Enabled = true;
            var entry = entries[selectedIndex];

            CB_Requested.SelectedValue = (int)entry.CurrentRequestedSpecies;
            CB_Given.SelectedValue = (int)entry.CurrentGivenSpecies;

            UpdateFormMax(entry.CurrentGivenSpecies);
            NUD_Form.Enabled = entry.SupportsForm;
            NUD_Form.Value = Math.Clamp((int)entry.CurrentForm, (int)NUD_Form.Minimum, (int)NUD_Form.Maximum);

            NUD_Level.Value = Math.Clamp((int)entry.CurrentLevel, 1, 100);
            CB_HeldItem.SelectedValue = (int)entry.CurrentHeldItem;

            CB_Nature.SelectedIndex = Math.Clamp((int)entry.CurrentNature, 0, CB_Nature.Items.Count - 1);
            CB_Ability.SelectedIndex = Math.Clamp((int)entry.CurrentAbility, 0, CB_Ability.Items.Count - 1);
            CB_Gender.SelectedIndex = Math.Clamp((int)entry.CurrentGender, 0, CB_Gender.Items.Count - 1);

            TB_Nickname.Text = entry.CurrentNickname;
            TB_OTName.Text = entry.CurrentOTName;
            NUD_OTID.Value = entry.CurrentOTID;

            for (int iv = 0; iv < 6; iv++)
                NUD_IVs[iv].Value = Math.Clamp(entry.CurrentIVs[iv], -1, 31);

            L_DetailNote.Text = $"Trade #{entry.Index + 1} ({entry.LocationHint}): " +
                $"Requested: {GetSpeciesDisplay(entry.OriginalRequestedSpecies)} -> {GetSpeciesDisplay(entry.CurrentRequestedSpecies)} | " +
                $"Given: {GetSpeciesDisplay(entry.OriginalGivenSpecies)} -> {GetSpeciesDisplay(entry.CurrentGivenSpecies)}";
        }
        finally
        {
            isUpdatingDetails = false;
        }
    }

    private void UpdateFormMax(ushort species)
    {
        int maxForm = 0;
        if (handler.SupportsAltForms && species > 0 && species < Main.SpeciesStat.Length)
            maxForm = Math.Max(0, Main.SpeciesStat[species].FormeCount - 1);
        NUD_Form.Maximum = maxForm;
        if (NUD_Form.Value > maxForm)
            NUD_Form.Value = 0;
    }

    private void DetailFieldChanged(object sender, EventArgs e)
    {
        if (isUpdatingDetails || selectedIndex < 0 || selectedIndex >= entries.Count)
            return;

        var entry = entries[selectedIndex];
        if (CB_Requested.SelectedValue is int req)
            entry.CurrentRequestedSpecies = (ushort)req;
        if (CB_Given.SelectedValue is int given)
        {
            if (entry.CurrentGivenSpecies != (ushort)given)
            {
                entry.CurrentGivenSpecies = (ushort)given;
                isUpdatingDetails = true;
                UpdateFormMax(entry.CurrentGivenSpecies);
                isUpdatingDetails = false;
            }
        }

        if (entry.SupportsForm)
            entry.CurrentForm = (byte)NUD_Form.Value;
        entry.CurrentLevel = (byte)NUD_Level.Value;

        if (CB_HeldItem.SelectedValue is int item)
            entry.CurrentHeldItem = (ushort)item;
        if (CB_Nature.SelectedIndex >= 0)
            entry.CurrentNature = (byte)CB_Nature.SelectedIndex;
        if (CB_Ability.SelectedIndex >= 0)
            entry.CurrentAbility = (byte)CB_Ability.SelectedIndex;
        if (CB_Gender.SelectedIndex >= 0)
            entry.CurrentGender = (byte)CB_Gender.SelectedIndex;
        entry.CurrentOTID = (ushort)NUD_OTID.Value;

        for (int iv = 0; iv < 6; iv++)
            entry.CurrentIVs[iv] = (int)NUD_IVs[iv].Value;

        L_DetailNote.Text = $"Trade #{entry.Index + 1} ({entry.LocationHint}): " +
            $"Requested: {GetSpeciesDisplay(entry.OriginalRequestedSpecies)} -> {GetSpeciesDisplay(entry.CurrentRequestedSpecies)} | " +
            $"Given: {GetSpeciesDisplay(entry.OriginalGivenSpecies)} -> {GetSpeciesDisplay(entry.CurrentGivenSpecies)}";

        RefreshSingleRow(selectedIndex);
    }

    private void DetailTextChanged(object sender, EventArgs e)
    {
        if (isUpdatingDetails || selectedIndex < 0 || selectedIndex >= entries.Count)
            return;

        var entry = entries[selectedIndex];
        if (sender == TB_Nickname)
        {
            entry.CurrentNickname = TB_Nickname.Text;
            entry.NicknameWasRandomizedOrEdited = true;
        }
        else if (sender == TB_OTName)
        {
            entry.CurrentOTName = TB_OTName.Text;
            entry.OTWasRandomizedOrEdited = true;
        }

        RefreshSingleRow(selectedIndex);
    }

    private TradeIVMode GetSelectedIVMode()
    {
        return CB_IVMode.SelectedIndex switch
        {
            1 => TradeIVMode.Random0To31,
            2 => TradeIVMode.CompetitiveHigh,
            _ => TradeIVMode.Unchanged,
        };
    }

    private void UpdateExclusionLabel()
    {
        CHK_BanBadItems.Text = $"Exclude Selected Items ({excludedItems.Count})";
    }

    private void UpdateHeldItemControls()
    {
        bool canFilter = fieldItemHandler.IsSupported && validNonTMItems.Count > 0;
        CHK_BanBadItems.Enabled = canFilter && CHK_RandomItems.Checked;
        B_ConfigureExcluded.Enabled = canFilter && CHK_RandomItems.Checked && CHK_BanBadItems.Checked;
    }

    private void B_ConfigureExcluded_Click(object sender, EventArgs e)
    {
        if (!fieldItemHandler.IsSupported || validNonTMItems.Count == 0)
            return;

        using var dlg = new FieldItemsExclusionForm(validNonTMItems, excludedItems, fieldItemHandler.GetDefaultBadItems(), FieldItemPresetsDirectory);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            excludedItems = dlg.ExcludedItems;
            FieldItemsExclusionForm.WriteExcludedFile(LastExcludedPath, excludedItems, validNonTMItems);
            UpdateExclusionLabel();
        }
    }

    private void B_Randomize_Click(object sender, EventArgs e)
    {
        var opts = new InGameTradeRandomizerOptions
        {
            Mode = RB_GivenAndReq.Checked ? TradeRandomizeMode.GivenAndRequested : TradeRandomizeMode.GivenOnly,
            AllowLegendaries = CHK_AllowLegendaries.Checked,
            SimilarBST = CHK_SimilarBST.Checked,
            AllowAltForms = CHK_AllowAltForms.Checked,
            UpdateDialogues = CHK_UpdateDialogues.Checked,
            RandomizeNicknames = CHK_RandomNicknames.Checked,
            RandomizeOTNames = CHK_RandomOT.Checked,
            RandomizeHeldItems = CHK_RandomItems.Checked,
            ExcludeSelectedItems = CHK_BanBadItems.Checked,
            CustomExcludedItems = excludedItems,
            IVMode = GetSelectedIVMode(),
            RandomizeNature = CHK_RandomNature.Checked,
            RandomizeAbility = CHK_RandomAbility.Checked,
        };

        try
        {
            handler.Randomize(entries, opts);
            PopulateGrid(Math.Max(0, selectedIndex));
        }
        catch (Exception ex)
        {
            WinFormsUtil.Error("Failed to randomize In-Game Trades.", ex.Message);
        }
    }

    private bool HasUnsavedChanges()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var o = initialEntries[i];
            if (e.CurrentRequestedSpecies != o.Req || e.CurrentGivenSpecies != o.Given ||
                e.CurrentForm != o.Form || e.CurrentLevel != o.Level ||
                e.CurrentHeldItem != o.Item || e.CurrentNature != o.Nature ||
                e.CurrentAbility != o.Ability || e.CurrentGender != o.Gender ||
                e.CurrentOTID != o.OTID ||
                !string.Equals(e.CurrentNickname, o.Nick, StringComparison.Ordinal) ||
                !string.Equals(e.CurrentOTName, o.OT, StringComparison.Ordinal) ||
                !e.CurrentIVs.SequenceEqual(o.IVs))
            {
                return true;
            }
        }
        return false;
    }

    private void ResetChanges()
    {
        InGameTradeHandler.ResetEntries(entries);
        PopulateGrid(Math.Max(0, selectedIndex));
    }

    private void SaveChanges()
    {
        handler.Save(entries, CHK_UpdateDialogues.Checked);
        if (fieldItemHandler.IsSupported && validNonTMItems.Count > 0)
            FieldItemsExclusionForm.WriteExcludedFile(LastExcludedPath, excludedItems, validNonTMItems);
    }
}
