using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using pk3DS.Core;
using pk3DS.Core.Randomizers;
using pk3DS.Core.Structures;

namespace pk3DS.WinForms;

public static class TotemOverrideStore
{
    private const string Section = "TotemOverrides";
    private const string IncludeInactiveSection = "TotemIncludeInactive";

    private static string GetVersionKey(GameVersion exactVersion) => exactVersion.ToString();

    public static bool LoadIncludeInactive(GameVersion exactVersion)
    {
        string raw = RandSettings.GetRawSetting(IncludeInactiveSection, GetVersionKey(exactVersion));
        return string.Equals(raw, "1", StringComparison.Ordinal) || string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
    }

    public static void SaveIncludeInactive(GameVersion exactVersion, bool includeInactive)
    {
        RandSettings.SetRawSetting(IncludeInactiveSection, GetVersionKey(exactVersion), includeInactive ? "1" : "0");
    }

    public static Dictionary<int, TotemBattleRule> Load(bool isUSUM) =>
        Load(isUSUM ? GameVersion.USUM : GameVersion.SM);

    public static Dictionary<int, TotemBattleRule> Load(GameVersion exactVersion)
    {
        var result = new Dictionary<int, TotemBattleRule>();
        string key = GetVersionKey(exactVersion);
        string raw = RandSettings.GetRawSetting(Section, key);
        if (string.IsNullOrWhiteSpace(raw) && exactVersion is GameVersion.US or GameVersion.UM)
            raw = RandSettings.GetRawSetting(Section, "USUM");
        if (string.IsNullOrWhiteSpace(raw) && exactVersion is GameVersion.SN or GameVersion.MN)
            raw = RandSettings.GetRawSetting(Section, "SM");
        if (string.IsNullOrWhiteSpace(raw))
            return result;

        foreach (string entry in raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] p = entry.Split('|');
            if (p.Length < 17)
                continue;
            if (!int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int idx))
                continue;

            bool useGlobal = ParseBool(p[1], true);
            if (useGlobal)
                continue;

            var rule = new TotemBattleRule
            {
                UseGlobal = false,
                TotemSpecies = new TotemSpeciesRule
                {
                    Randomize = ParseBool(p[2], true),
                    SimilarStrength = ParseBool(p[3], false),
                    EvolutionRule = ParseEnum(p[4], TotemEvolutionRule.AnyStage),
                },
                AllySpecies = new TotemSpeciesRule
                {
                    Randomize = ParseBool(p[5], true),
                    SimilarStrength = ParseBool(p[6], false),
                    EvolutionRule = ParseEnum(p[7], TotemEvolutionRule.AnyStage),
                },
                AuraMode = ParseEnum(p[8], TotemAuraMode.SameStrength),
                TotemItem = new TotemHeldItemRule
                {
                    Mode = ParseEnum(p[9], TrainerHeldItemMode.Sensible),
                    ConsumablesOnly = ParseBool(p[10], true),
                    RandomUsableZCrystals = ParseBool(p[11], false),
                },
                AllyItem = new TotemHeldItemRule
                {
                    Mode = ParseEnum(p[12], TrainerHeldItemMode.Unchanged),
                    ConsumablesOnly = ParseBool(p[13], false),
                    RandomUsableZCrystals = ParseBool(p[14], false),
                },
                ModifyLevels = ParseBool(p[15], false),
                LevelAmplifier = ParseDecimal(p[16], 1.00m, 0.10m, 5.00m),
            };
            result[idx] = rule;
        }
        return result;
    }

    public static void Save(bool isUSUM, IDictionary<int, TotemBattleRule> overrides) =>
        Save(isUSUM ? GameVersion.USUM : GameVersion.SM, overrides);

    public static void Save(GameVersion exactVersion, IDictionary<int, TotemBattleRule> overrides)
    {
        string key = GetVersionKey(exactVersion);
        if (overrides == null || overrides.Count == 0)
        {
            RandSettings.SetRawSetting(Section, key, string.Empty);
            return;
        }

        var parts = new List<string>();
        foreach (var kv in overrides.OrderBy(k => k.Key))
        {
            var r = kv.Value;
            if (r == null || r.UseGlobal)
                continue;

            var ts = r.TotemSpecies ?? new TotemSpeciesRule();
            var als = r.AllySpecies ?? new TotemSpeciesRule();
            var ti = r.TotemItem ?? new TotemHeldItemRule();
            var ai = r.AllyItem ?? new TotemHeldItemRule();

            parts.Add(string.Join("|",
                kv.Key.ToString(CultureInfo.InvariantCulture),
                "0",
                BoolStr(ts.Randomize),
                BoolStr(ts.SimilarStrength),
                ((int)ts.EvolutionRule).ToString(CultureInfo.InvariantCulture),
                BoolStr(als.Randomize),
                BoolStr(als.SimilarStrength),
                ((int)als.EvolutionRule).ToString(CultureInfo.InvariantCulture),
                ((int)r.AuraMode).ToString(CultureInfo.InvariantCulture),
                ((int)ti.Mode).ToString(CultureInfo.InvariantCulture),
                BoolStr(ti.ConsumablesOnly),
                BoolStr(ti.RandomUsableZCrystals),
                ((int)ai.Mode).ToString(CultureInfo.InvariantCulture),
                BoolStr(ai.ConsumablesOnly),
                BoolStr(ai.RandomUsableZCrystals),
                BoolStr(r.ModifyLevels),
                r.LevelAmplifier.ToString("0.00", CultureInfo.InvariantCulture)));
        }

        RandSettings.SetRawSetting(Section, key, string.Join(";", parts));
    }

    private static string BoolStr(bool v) => v ? "1" : "0";

    private static bool ParseBool(string s, bool fallback) => s switch
    {
        "1" => true,
        "0" => false,
        _ => fallback,
    };

    private static TEnum ParseEnum<TEnum>(string s, TEnum fallback) where TEnum : struct, Enum
    {
        if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val) && Enum.IsDefined(typeof(TEnum), val))
            return (TEnum)Enum.ToObject(typeof(TEnum), val);
        return fallback;
    }

    private static decimal ParseDecimal(string s, decimal fallback, decimal min, decimal max)
    {
        if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal val))
            return Math.Clamp(val, min, max);
        return fallback;
    }
}

public sealed class TotemConfigForm : Form
{
    private readonly EncounterStatic7[] encounters;
    private readonly string[] speciesList;
    private readonly string[] itemList;
    private readonly GameVersion exactVersion;
    private readonly bool isUSUM;
    private readonly TotemBattleRule globalRule;
    private readonly HashSet<int> allTotemIndices;

    private readonly Label L_VersionBanner;
    public CheckBox CHK_IncludeInactive { get; }
    private readonly DataGridView DGV_Totems;
    private readonly Label L_SelectedInfo;
    private readonly CheckBox CHK_UseGlobal;
    private readonly Button B_CopyGlobal;

    private readonly GroupBox GB_TotemSpecies;
    private readonly CheckBox CHK_TotemRand;
    private readonly CheckBox CHK_TotemBST;
    private readonly ComboBox CB_TotemEvo;

    private readonly GroupBox GB_AllySpecies;
    private readonly CheckBox CHK_AllyRand;
    private readonly CheckBox CHK_AllyBST;
    private readonly ComboBox CB_AllyEvo;
    private readonly Label L_NoAllies;

    private readonly GroupBox GB_AuraLevel;
    private readonly ComboBox CB_Aura;
    private readonly Label L_NoAura;
    private readonly CheckBox CHK_ModifyLevel;
    private readonly NumericUpDown NUD_LevelAmp;

    private readonly GroupBox GB_TotemItem;
    private readonly ComboBox CB_TotemItemMode;
    private readonly CheckBox CHK_TotemCons;
    private readonly CheckBox CHK_TotemZ;

    private readonly GroupBox GB_AllyItem;
    private readonly ComboBox CB_AllyItemMode;
    private readonly CheckBox CHK_AllyCons;
    private readonly CheckBox CHK_AllyZ;

    private readonly Panel bottomPanel;
    private readonly Button B_ResetAllGlobal;
    private readonly Button B_ApplyCurve;
    private readonly Button B_OK;
    private readonly Button B_Cancel;
    private readonly ToolTip tip = new();
    private readonly Font rowBoldFont;

    private bool updatingEditor;
    private int currentTotemIdx = -1;
    private bool currentHasAllies;
    private bool currentHasAura;

    public Dictionary<int, TotemBattleRule> Overrides { get; }
    public bool IncludeInactiveBattles { get; private set; }

    public TotemConfigForm(
        EncounterStatic7[] encounters,
        string[] speciesList,
        string[] itemList,
        bool isUSUM,
        TotemBattleRule globalRule,
        IDictionary<int, TotemBattleRule> initialOverrides)
        : this(encounters, speciesList, itemList, isUSUM ? GameVersion.USUM : GameVersion.SM, globalRule, initialOverrides, includeInactive: true)
    {
    }

    public TotemConfigForm(
        EncounterStatic7[] encounters,
        string[] speciesList,
        string[] itemList,
        GameVersion exactVersion,
        TotemBattleRule globalRule,
        IDictionary<int, TotemBattleRule> initialOverrides,
        bool includeInactive = false)
    {
        this.encounters = encounters ?? throw new ArgumentNullException(nameof(encounters));
        this.speciesList = speciesList ?? [];
        this.itemList = itemList ?? [];
        this.exactVersion = exactVersion;
        isUSUM = StaticTotemEnhancementEngine.IsUsumFamily(exactVersion);
        this.globalRule = (globalRule ?? new TotemBattleRule { UseGlobal = false }).Clone();
        this.globalRule.UseGlobal = false;
        IncludeInactiveBattles = includeInactive;

        allTotemIndices = StaticTotemEnhancementEngine.GetTotemIndices(isUSUM);

        Overrides = new Dictionary<int, TotemBattleRule>();
        if (initialOverrides != null)
        {
            foreach (var kv in initialOverrides)
            {
                if (kv.Value != null && !kv.Value.UseGlobal)
                    Overrides[kv.Key] = kv.Value.Clone();
            }
        }

        Name = nameof(TotemConfigForm);
        string versionLabel = StaticTotemEnhancementEngine.GetExactVersionDisplayName(exactVersion);
        Text = $"Configure Per-Totem Rules ({versionLabel})";
        rowBoldFont = new Font(Font, FontStyle.Bold);
        Disposed += (_, _) =>
        {
            tip.Dispose();
            rowBoldFont.Dispose();
        };
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1160, 660);
        MinimumSize = new Size(1020, 610);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        MinimizeBox = false;

        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            Padding = new Padding(10, 7, 10, 4),
        };

        int allCount = StaticTotemEnhancementEngine.GetOrderedTotemIndices(isUSUM).Count;
        int activeCount = StaticTotemEnhancementEngine.GetActiveTotemIndices(exactVersion).Count;
        int inactiveCount = Math.Max(0, allCount - activeCount);

        L_VersionBanner = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = rowBoldFont,
        };

        CHK_IncludeInactive = new CheckBox
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            Checked = IncludeInactiveBattles,
            Visible = inactiveCount > 0,
            Text = $"Show && randomize inactive / other-version slots ({inactiveCount})",
        };
        CHK_IncludeInactive.CheckedChanged += (_, _) =>
        {
            if (updatingEditor)
                return;
            SetIncludeInactive(CHK_IncludeInactive.Checked);
        };
        topPanel.Controls.Add(L_VersionBanner);
        topPanel.Controls.Add(CHK_IncludeInactive);

        var rightPanel = new Panel
        {
            Dock = DockStyle.Right,
            Width = 380,
            Padding = new Padding(10, 6, 10, 6),
            AutoScroll = true,
        };

        bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            Padding = new Padding(10, 8, 10, 8),
        };

        var leftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            Margin = Padding.Empty,
        };

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            WrapContents = false,
            Margin = Padding.Empty,
        };

        var gridPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 4, 0, 6),
        };

        DGV_Totems = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = SystemColors.Window,
        };
        DGV_Totems.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColId", HeaderText = "ID", FillWeight = 7 });
        DGV_Totems.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColCategory", HeaderText = "Type", FillWeight = 11 });
        DGV_Totems.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColBoss", HeaderText = "Pokémon & Form", FillWeight = 19 });
        DGV_Totems.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColLocation", HeaderText = "Trial / Location", FillWeight = 23 });
        DGV_Totems.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColLv", HeaderText = "Lv", FillWeight = 5 });
        DGV_Totems.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColAura", HeaderText = "Aura", FillWeight = 8 });
        DGV_Totems.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColAllies", HeaderText = "SOS Allies", FillWeight = 15 });
        DGV_Totems.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColStatus", HeaderText = "Rule", FillWeight = 12 });
        DGV_Totems.SelectionChanged += (_, _) => OnSelectionChanged();
        gridPanel.Controls.Add(DGV_Totems);

        int y = 6;
        L_SelectedInfo = new Label
        {
            Location = new Point(10, y),
            Size = new Size(348, 60),
            Font = rowBoldFont,
            Text = "Select a Totem battle",
        };
        y += 62;

        CHK_UseGlobal = new CheckBox
        {
            Location = new Point(10, y),
            Size = new Size(210, 22),
            Text = "Use Global Settings",
            Checked = true,
        };
        CHK_UseGlobal.CheckedChanged += (_, _) => OnUseGlobalChanged();

        B_CopyGlobal = new Button
        {
            Location = new Point(225, y - 2),
            Size = new Size(130, 25),
            Text = "Copy Global",
        };
        B_CopyGlobal.Click += (_, _) => CopyGlobalToCurrent();
        y += 30;

        // Totem Species
        GB_TotemSpecies = new GroupBox
        {
            Location = new Point(10, y),
            Size = new Size(346, 78),
            Text = "Totem / Boss Species",
        };
        CHK_TotemRand = new CheckBox { Location = new Point(10, 20), AutoSize = true, Text = "Randomize" };
        CHK_TotemBST = new CheckBox { Location = new Point(155, 20), AutoSize = true, Text = "Similar BST" };
        var lTotemEvo = new Label { Location = new Point(10, 48), AutoSize = true, Text = "Evo Rule:" };
        CB_TotemEvo = new ComboBox
        {
            Location = new Point(82, 45),
            Size = new Size(250, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        CB_TotemEvo.Items.AddRange(["Any Evolution Stage", "Max Evo for Level", "Fully Evolved Only"]);
        CHK_TotemRand.CheckedChanged += (_, _) => SaveEditorToCurrentRule();
        CHK_TotemBST.CheckedChanged += (_, _) => SaveEditorToCurrentRule();
        CB_TotemEvo.SelectedIndexChanged += (_, _) => SaveEditorToCurrentRule();
        GB_TotemSpecies.Controls.AddRange([CHK_TotemRand, CHK_TotemBST, lTotemEvo, CB_TotemEvo]);
        y += 84;

        // SOS Allies Species
        GB_AllySpecies = new GroupBox
        {
            Location = new Point(10, y),
            Size = new Size(346, 94),
            Text = "SOS Allies Species",
        };
        CHK_AllyRand = new CheckBox { Location = new Point(10, 20), AutoSize = true, Text = "Randomize" };
        CHK_AllyBST = new CheckBox { Location = new Point(155, 20), AutoSize = true, Text = "Similar BST" };
        var lAllyEvo = new Label { Location = new Point(10, 48), AutoSize = true, Text = "Evo Rule:" };
        CB_AllyEvo = new ComboBox
        {
            Location = new Point(82, 45),
            Size = new Size(250, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        CB_AllyEvo.Items.AddRange(["Any Evolution Stage", "Max Evo for Level", "Fully Evolved Only"]);
        L_NoAllies = new Label
        {
            Location = new Point(10, 72),
            Size = new Size(326, 18),
            ForeColor = SystemColors.GrayText,
            Text = "No SOS Allies in this battle.",
            Visible = false,
        };
        CHK_AllyRand.CheckedChanged += (_, _) => SaveEditorToCurrentRule();
        CHK_AllyBST.CheckedChanged += (_, _) => SaveEditorToCurrentRule();
        CB_AllyEvo.SelectedIndexChanged += (_, _) => SaveEditorToCurrentRule();
        GB_AllySpecies.Controls.AddRange([CHK_AllyRand, CHK_AllyBST, lAllyEvo, CB_AllyEvo, L_NoAllies]);
        y += 100;

        // Aura & Level
        GB_AuraLevel = new GroupBox
        {
            Location = new Point(10, y),
            Size = new Size(346, 98),
            Text = "Aura && Level",
        };
        var lAura = new Label { Location = new Point(10, 22), AutoSize = true, Text = "Aura:" };
        CB_Aura = new ComboBox
        {
            Location = new Point(82, 19),
            Size = new Size(250, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        CB_Aura.Items.AddRange(["Unchanged", "Same Strength", "Random Any"]);
        L_NoAura = new Label
        {
            Location = new Point(10, 46),
            Size = new Size(326, 16),
            ForeColor = SystemColors.GrayText,
            Text = "This battle has no original Aura (Aura = None).",
            Visible = false,
        };
        CHK_ModifyLevel = new CheckBox { Location = new Point(10, 68), AutoSize = true, Text = "Scale Level by:" };
        NUD_LevelAmp = new NumericUpDown
        {
            Location = new Point(155, 66),
            Size = new Size(72, 23),
            DecimalPlaces = 2,
            Increment = 0.05m,
            Minimum = 0.10m,
            Maximum = 5.00m,
            Value = 1.00m,
        };
        CB_Aura.SelectedIndexChanged += (_, _) => SaveEditorToCurrentRule();
        CHK_ModifyLevel.CheckedChanged += (_, _) => SaveEditorToCurrentRule();
        NUD_LevelAmp.ValueChanged += (_, _) => SaveEditorToCurrentRule();
        GB_AuraLevel.Controls.AddRange([lAura, CB_Aura, L_NoAura, CHK_ModifyLevel, NUD_LevelAmp]);
        y += 104;

        // Totem Held Item
        GB_TotemItem = new GroupBox
        {
            Location = new Point(10, y),
            Size = new Size(346, 80),
            Text = "Totem Held Item",
        };
        var lTItem = new Label { Location = new Point(10, 22), AutoSize = true, Text = "Mode:" };
        CB_TotemItemMode = new ComboBox
        {
            Location = new Point(82, 19),
            Size = new Size(250, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        CB_TotemItemMode.Items.AddRange(["Unchanged", "Random (All)", "Sensible (Competitive)"]);
        CHK_TotemCons = new CheckBox { Location = new Point(10, 50), AutoSize = true, Text = "Consumables Only" };
        CHK_TotemZ = new CheckBox { Location = new Point(170, 50), AutoSize = true, Text = "Usable Z-Crystals" };
        CB_TotemItemMode.SelectedIndexChanged += (_, _) => SaveEditorToCurrentRule();
        CHK_TotemCons.CheckedChanged += (_, _) => SaveEditorToCurrentRule();
        CHK_TotemZ.CheckedChanged += (_, _) => SaveEditorToCurrentRule();
        GB_TotemItem.Controls.AddRange([lTItem, CB_TotemItemMode, CHK_TotemCons, CHK_TotemZ]);
        y += 86;

        // SOS Allies Held Item
        GB_AllyItem = new GroupBox
        {
            Location = new Point(10, y),
            Size = new Size(346, 80),
            Text = "SOS Allies Held Item",
        };
        var lAItem = new Label { Location = new Point(10, 22), AutoSize = true, Text = "Mode:" };
        CB_AllyItemMode = new ComboBox
        {
            Location = new Point(82, 19),
            Size = new Size(250, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        CB_AllyItemMode.Items.AddRange(["Unchanged", "Random (All)", "Sensible (Competitive)"]);
        CHK_AllyCons = new CheckBox { Location = new Point(10, 50), AutoSize = true, Text = "Consumables Only" };
        CHK_AllyZ = new CheckBox { Location = new Point(170, 50), AutoSize = true, Text = "Usable Z-Crystals" };
        CB_AllyItemMode.SelectedIndexChanged += (_, _) => SaveEditorToCurrentRule();
        CHK_AllyCons.CheckedChanged += (_, _) => SaveEditorToCurrentRule();
        CHK_AllyZ.CheckedChanged += (_, _) => SaveEditorToCurrentRule();
        GB_AllyItem.Controls.AddRange([lAItem, CB_AllyItemMode, CHK_AllyCons, CHK_AllyZ]);

        rightPanel.Controls.AddRange([
            L_SelectedInfo,
            CHK_UseGlobal,
            B_CopyGlobal,
            GB_TotemSpecies,
            GB_AllySpecies,
            GB_AuraLevel,
            GB_TotemItem,
            GB_AllyItem,
        ]);

        // Bottom controls (FlowLayoutPanels guarantee visibility at any DPI / window width)
        B_ResetAllGlobal = new Button
        {
            Size = new Size(140, 28),
            Text = "Reset All to Global",
            Margin = new Padding(0, 0, 8, 0),
        };
        B_ResetAllGlobal.Click += (_, _) => ResetAllToGlobal();

        B_ApplyCurve = new Button
        {
            Size = new Size(195, 28),
            Text = "Apply Early / Mid / Late Curve",
            Margin = Padding.Empty,
        };
        B_ApplyCurve.Click += (_, _) => ApplyProgressiveCurvePreset();

        leftFlow.Controls.AddRange([B_ResetAllGlobal, B_ApplyCurve]);

        B_Cancel = new Button
        {
            Size = new Size(88, 28),
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Margin = new Padding(8, 0, 0, 0),
        };

        B_OK = new Button
        {
            Size = new Size(88, 28),
            Text = "OK",
            DialogResult = DialogResult.OK,
            Margin = Padding.Empty,
        };

        // RightToLeft flow: add Cancel first so Cancel sits at the far right edge and OK sits to its left.
        rightFlow.Controls.AddRange([B_Cancel, B_OK]);

        bottomPanel.Controls.Add(leftFlow);
        bottomPanel.Controls.Add(rightFlow);

        AcceptButton = B_OK;
        CancelButton = B_Cancel;

        // WinForms docks controls from the end of Controls list to index 0:
        // topPanel & bottomPanel dock first (full width), then rightPanel, then gridPanel fills center.
        Controls.Add(gridPanel);
        Controls.Add(rightPanel);
        Controls.Add(bottomPanel);
        Controls.Add(topPanel);

        tip.SetToolTip(CHK_IncludeInactive, "When unchecked (recommended), only the real active Totem/Boss battles of the detected game version are shown and randomized.\nCheck this to manually inspect or unlock unused SM trial slots or opposite-version exclusive slots.");
        tip.SetToolTip(CHK_UseGlobal, "When checked, this Totem battle inherits the Global Totem settings from the main tab.");
        tip.SetToolTip(B_CopyGlobal, "Switches this Totem battle to Custom mode pre-filled with the current Global settings.");
        tip.SetToolTip(B_ResetAllGlobal, "Clears all per-Totem custom overrides so every battle uses the Global settings.");
        tip.SetToolTip(B_ApplyCurve, "Applies a progressive Early/Mid/Late difficulty curve by level: Lv<=18 (Any Stage, Unchanged items) -> Lv19-38 (Max Evo for Level, Consumables) -> Lv>=39 (Fully Evolved, Sensible items + Z-Crystals).");
        tip.SetToolTip(CHK_TotemZ, "In Sensible mode, allows Totems to receive a type-matching Z-Crystal (when they have a damaging STAB move).");
        tip.SetToolTip(CHK_AllyZ, "In Sensible mode, allows SOS Allies to receive a type-matching Z-Crystal (when they have a damaging STAB move).");

        UpdateBanner();
        PopulateGrid();
    }

    public void SetIncludeInactive(bool includeInactive)
    {
        IncludeInactiveBattles = includeInactive;
        if (CHK_IncludeInactive.Checked != includeInactive)
        {
            updatingEditor = true;
            CHK_IncludeInactive.Checked = includeInactive;
            updatingEditor = false;
        }
        UpdateBanner();
        PopulateGrid();
    }

    public void ResetAllToGlobal()
    {
        Overrides.Clear();
        RefreshAllGridRows();
        LoadRuleIntoEditor(currentTotemIdx);
    }

    public void ApplyProgressiveCurvePreset()
    {
        var curve = StaticTotemEnhancementEngine.BuildProgressiveCurveOverrides(
            encounters, exactVersion, IncludeInactiveBattles, globalRule);
        Overrides.Clear();
        foreach (var kv in curve)
            Overrides[kv.Key] = kv.Value;

        RefreshAllGridRows();
        LoadRuleIntoEditor(currentTotemIdx);
    }

    private void UpdateBanner()
    {
        string versionName = StaticTotemEnhancementEngine.GetExactVersionDisplayName(exactVersion);
        var active = StaticTotemEnhancementEngine.GetActiveTotemIndices(exactVersion);
        int trials = active.Count(i => StaticTotemEnhancementEngine.GetTotemBattleMeta(i).Category == TotemBattleCategory.TrialTotem);
        int post = active.Count(i => StaticTotemEnhancementEngine.GetTotemBattleMeta(i).Category == TotemBattleCategory.PostgameRematch);
        int bosses = active.Count(i => StaticTotemEnhancementEngine.GetTotemBattleMeta(i).Category == TotemBattleCategory.StoryBoss);

        var summary = new List<string> { $"{trials} Trials" };
        if (post > 0) summary.Add($"{post} Postgame");
        if (bosses > 0) summary.Add($"{bosses} Story Bosses");

        L_VersionBanner.Text = IncludeInactiveBattles
            ? $"Detected: {versionName} — showing all {StaticTotemEnhancementEngine.GetOrderedTotemIndices(isUSUM).Count} slots ({active.Count} active)"
            : $"Detected: {versionName} — {active.Count} active battles ({string.Join(", ", summary)})";
    }

    private void PopulateGrid()
    {
        int previousSelection = currentTotemIdx;
        int[] displayIndices = StaticTotemEnhancementEngine.GetOrderedTotemIndices(exactVersion, IncludeInactiveBattles)
            .Where(i => i >= 0 && i < encounters.Length)
            .OrderBy(i => StaticTotemEnhancementEngine.IsBattleActiveForVersion(i, exactVersion) ? 0 : 1)
            .ThenBy(i => encounters[i].Level)
            .ThenBy(i => i)
            .ToArray();

        DGV_Totems.Rows.Clear();
        int rowToSelect = 0;
        foreach (int tIdx in displayIndices)
        {
            var enc = encounters[tIdx];
            var meta = StaticTotemEnhancementEngine.GetTotemBattleMeta(tIdx);
            bool active = StaticTotemEnhancementEngine.IsBattleActiveForVersion(tIdx, exactVersion);
            string inactiveReason = StaticTotemEnhancementEngine.GetInactiveReason(tIdx, exactVersion);

            string catText = active ? StaticTotemEnhancementEngine.GetCategoryLabel(meta.Category) : "Inactive";
            string bossText = StaticTotemEnhancementEngine.FormatSpeciesWithForm(enc.Species, enc.Form, speciesList);
            string locText = active ? meta.Location : $"{meta.Location} [{inactiveReason}]";
            string auraText = StaticTotemEnhancementEngine.FormatAuraShort(enc.Aura);
            string alliesDesc = FormatAlliesDescription(tIdx);

            int rowIdx = DGV_Totems.Rows.Add(
                $"#{tIdx:D3}",
                catText,
                bossText,
                locText,
                enc.Level,
                auraText,
                alliesDesc,
                FormatRuleSummary(tIdx));
            DGV_Totems.Rows[rowIdx].Tag = tIdx;
            ApplyRowStyle(DGV_Totems.Rows[rowIdx], tIdx);
            if (tIdx == previousSelection)
                rowToSelect = rowIdx;
        }

        if (DGV_Totems.Rows.Count > 0)
        {
            DGV_Totems.ClearSelection();
            DGV_Totems.Rows[rowToSelect].Selected = true;
            currentTotemIdx = (int)DGV_Totems.Rows[rowToSelect].Tag;
            LoadRuleIntoEditor(currentTotemIdx);
        }
        else
        {
            currentTotemIdx = -1;
        }
    }

    private void RefreshAllGridRows()
    {
        foreach (DataGridViewRow row in DGV_Totems.Rows)
        {
            if (row.Tag is int tIdx)
            {
                row.Cells["ColStatus"].Value = FormatRuleSummary(tIdx);
                ApplyRowStyle(row, tIdx);
            }
        }
    }

    private void RefreshRow(int tIdx)
    {
        foreach (DataGridViewRow row in DGV_Totems.Rows)
        {
            if (row.Tag is int id && id == tIdx)
            {
                row.Cells["ColStatus"].Value = FormatRuleSummary(tIdx);
                ApplyRowStyle(row, tIdx);
                break;
            }
        }
    }

    private void ApplyRowStyle(DataGridViewRow row, int tIdx)
    {
        bool active = StaticTotemEnhancementEngine.IsBattleActiveForVersion(tIdx, exactVersion);
        bool custom = Overrides.TryGetValue(tIdx, out var r) && r != null && !r.UseGlobal;
        var category = StaticTotemEnhancementEngine.GetTotemBattleMeta(tIdx).Category;

        Color backColor;
        Color foreColor;
        if (!active)
        {
            backColor = Color.FromArgb(242, 242, 242);
            foreColor = SystemColors.GrayText;
        }
        else
        {
            backColor = category switch
            {
                TotemBattleCategory.PostgameRematch => Color.FromArgb(255, 248, 228),
                TotemBattleCategory.StoryBoss => Color.FromArgb(238, 241, 255),
                _ => SystemColors.Window,
            };
            foreColor = custom ? Color.DarkBlue : SystemColors.WindowText;
        }

        row.DefaultCellStyle.BackColor = backColor;
        row.DefaultCellStyle.ForeColor = foreColor;
        row.DefaultCellStyle.Font = custom ? rowBoldFont : DGV_Totems.Font;
    }

    private string FormatAlliesDescription(int tIdx)
    {
        var allies = StaticTotemEnhancementEngine.GetDirectBattleAllyIndices(encounters, tIdx, allTotemIndices);
        if (allies.Count == 0)
            return "None";
        return string.Join(", ", allies.Select(a => $"{StaticTotemEnhancementEngine.FormatSpeciesWithForm(encounters[a].Species, encounters[a].Form, speciesList)} (Lv.{encounters[a].Level})"));
    }

    private string FormatRuleSummary(int tIdx)
    {
        if (!Overrides.TryGetValue(tIdx, out var r) || r == null || r.UseGlobal)
            return "Global";

        var sb = new StringBuilder("Custom: ");
        sb.Append(FormatSpeciesShort("T", r.TotemSpecies));
        if (StaticTotemEnhancementEngine.GetDirectBattleAllyIndices(encounters, tIdx, allTotemIndices).Count > 0)
            sb.Append(", ").Append(FormatSpeciesShort("A", r.AllySpecies));
        sb.Append($" | T-Item: {FormatItemShort(r.TotemItem)}");
        return sb.ToString();
    }

    private static string FormatSpeciesShort(string prefix, TotemSpeciesRule rule)
    {
        if (rule == null || !rule.Randomize)
            return $"{prefix}:Keep";
        string evo = rule.EvolutionRule switch
        {
            TotemEvolutionRule.MaxEvoForLevel => "MaxLv",
            TotemEvolutionRule.FullyEvolved => "Final",
            _ => "Any",
        };
        return rule.SimilarStrength ? $"{prefix}:BST+{evo}" : $"{prefix}:{evo}";
    }

    private static string FormatItemShort(TotemHeldItemRule rule)
    {
        if (rule == null || rule.Mode == TrainerHeldItemMode.Unchanged)
            return "Keep";
        string m = rule.Mode == TrainerHeldItemMode.Sensible ? "Sens" : "Rand";
        return rule.ConsumablesOnly ? $"{m}(Cons)" : m;
    }

    private void OnSelectionChanged()
    {
        if (DGV_Totems.SelectedRows.Count == 0 || DGV_Totems.SelectedRows[0].Tag is not int tIdx)
            return;
        currentTotemIdx = tIdx;
        LoadRuleIntoEditor(tIdx);
    }

    private void LoadRuleIntoEditor(int tIdx)
    {
        if (tIdx < 0 || tIdx >= encounters.Length)
            return;

        updatingEditor = true;
        try
        {
            var enc = encounters[tIdx];
            var meta = StaticTotemEnhancementEngine.GetTotemBattleMeta(tIdx);
            bool active = StaticTotemEnhancementEngine.IsBattleActiveForVersion(tIdx, exactVersion);
            string cat = active
                ? StaticTotemEnhancementEngine.GetCategoryLabel(meta.Category)
                : $"Inactive ({StaticTotemEnhancementEngine.GetInactiveReason(tIdx, exactVersion)})";
            string sp = StaticTotemEnhancementEngine.FormatSpeciesWithForm(enc.Species, enc.Form, speciesList);
            string curAura = StaticTotemEnhancementEngine.FormatAuraShort(enc.Aura);
            string curItem = enc.HeldItem > 0 && enc.HeldItem < itemList.Length ? itemList[enc.HeldItem] : "None";
            currentHasAllies = StaticTotemEnhancementEngine.GetDirectBattleAllyIndices(encounters, tIdx, allTotemIndices).Count > 0;
            currentHasAura = enc.Aura > 0;

            L_SelectedInfo.Text =
                $"#{tIdx:D3} {sp} (Lv.{enc.Level}) [{cat}]\n" +
                $"{meta.Location}\n" +
                $"Aura: {curAura} | Item: {curItem} | Allies: {(currentHasAllies ? FormatAlliesDescription(tIdx) : "None")}";

            bool isCustom = Overrides.TryGetValue(tIdx, out var custom) && custom != null && !custom.UseGlobal;
            TotemBattleRule display = isCustom ? custom : globalRule;

            CHK_UseGlobal.Checked = !isCustom;
            CHK_TotemRand.Checked = display.TotemSpecies.Randomize;
            CHK_TotemBST.Checked = display.TotemSpecies.SimilarStrength;
            CB_TotemEvo.SelectedIndex = Math.Clamp((int)display.TotemSpecies.EvolutionRule, 0, CB_TotemEvo.Items.Count - 1);

            CHK_AllyRand.Checked = display.AllySpecies.Randomize;
            CHK_AllyBST.Checked = display.AllySpecies.SimilarStrength;
            CB_AllyEvo.SelectedIndex = Math.Clamp((int)display.AllySpecies.EvolutionRule, 0, CB_AllyEvo.Items.Count - 1);

            CB_Aura.SelectedIndex = Math.Clamp((int)display.AuraMode, 0, CB_Aura.Items.Count - 1);
            CHK_ModifyLevel.Checked = display.ModifyLevels;
            NUD_LevelAmp.Value = Math.Clamp(display.LevelAmplifier, NUD_LevelAmp.Minimum, NUD_LevelAmp.Maximum);

            CB_TotemItemMode.SelectedIndex = Math.Clamp((int)display.TotemItem.Mode, 0, CB_TotemItemMode.Items.Count - 1);
            CHK_TotemCons.Checked = display.TotemItem.ConsumablesOnly;
            CHK_TotemZ.Checked = display.TotemItem.RandomUsableZCrystals;

            CB_AllyItemMode.SelectedIndex = Math.Clamp((int)display.AllyItem.Mode, 0, CB_AllyItemMode.Items.Count - 1);
            CHK_AllyCons.Checked = display.AllyItem.ConsumablesOnly;
            CHK_AllyZ.Checked = display.AllyItem.RandomUsableZCrystals;

            UpdateControlEnabledStates();
        }
        finally
        {
            updatingEditor = false;
        }
    }

    private void OnUseGlobalChanged()
    {
        if (updatingEditor || currentTotemIdx < 0)
            return;

        if (CHK_UseGlobal.Checked)
        {
            Overrides.Remove(currentTotemIdx);
            LoadRuleIntoEditor(currentTotemIdx);
            RefreshRow(currentTotemIdx);
        }
        else
        {
            Overrides[currentTotemIdx] = ReadRuleFromEditor();
            UpdateControlEnabledStates();
            RefreshRow(currentTotemIdx);
        }
    }

    private void CopyGlobalToCurrent()
    {
        if (currentTotemIdx < 0)
            return;
        Overrides[currentTotemIdx] = globalRule.Clone();
        Overrides[currentTotemIdx].UseGlobal = false;
        LoadRuleIntoEditor(currentTotemIdx);
        RefreshRow(currentTotemIdx);
    }

    private void SaveEditorToCurrentRule()
    {
        if (updatingEditor || currentTotemIdx < 0)
            return;

        UpdateControlEnabledStates();
        if (CHK_UseGlobal.Checked)
            return;

        Overrides[currentTotemIdx] = ReadRuleFromEditor();
        RefreshRow(currentTotemIdx);
    }

    private TotemBattleRule ReadRuleFromEditor() => new()
    {
        UseGlobal = false,
        TotemSpecies = new TotemSpeciesRule
        {
            Randomize = CHK_TotemRand.Checked,
            SimilarStrength = CHK_TotemBST.Checked,
            EvolutionRule = (TotemEvolutionRule)Math.Max(0, CB_TotemEvo.SelectedIndex),
        },
        AllySpecies = new TotemSpeciesRule
        {
            Randomize = CHK_AllyRand.Checked,
            SimilarStrength = CHK_AllyBST.Checked,
            EvolutionRule = (TotemEvolutionRule)Math.Max(0, CB_AllyEvo.SelectedIndex),
        },
        AuraMode = (TotemAuraMode)Math.Max(0, CB_Aura.SelectedIndex),
        ModifyLevels = CHK_ModifyLevel.Checked,
        LevelAmplifier = NUD_LevelAmp.Value,
        TotemItem = new TotemHeldItemRule
        {
            Mode = (TrainerHeldItemMode)Math.Max(0, CB_TotemItemMode.SelectedIndex),
            ConsumablesOnly = CHK_TotemCons.Checked,
            RandomUsableZCrystals = CHK_TotemZ.Checked,
        },
        AllyItem = new TotemHeldItemRule
        {
            Mode = (TrainerHeldItemMode)Math.Max(0, CB_AllyItemMode.SelectedIndex),
            ConsumablesOnly = CHK_AllyCons.Checked,
            RandomUsableZCrystals = CHK_AllyZ.Checked,
        },
    };

    private void UpdateControlEnabledStates()
    {
        bool custom = !CHK_UseGlobal.Checked;
        B_CopyGlobal.Enabled = !custom;

        GB_TotemSpecies.Enabled = custom;
        CHK_TotemBST.Enabled = custom && CHK_TotemRand.Checked;
        CB_TotemEvo.Enabled = custom && CHK_TotemRand.Checked;

        L_NoAllies.Visible = !currentHasAllies;
        GB_AllySpecies.Enabled = custom && currentHasAllies;
        CHK_AllyBST.Enabled = custom && currentHasAllies && CHK_AllyRand.Checked;
        CB_AllyEvo.Enabled = custom && currentHasAllies && CHK_AllyRand.Checked;

        L_NoAura.Visible = !currentHasAura;
        GB_AuraLevel.Enabled = custom;
        CB_Aura.Enabled = custom && currentHasAura;
        NUD_LevelAmp.Enabled = custom && CHK_ModifyLevel.Checked;

        GB_TotemItem.Enabled = custom;
        int tMode = CB_TotemItemMode.SelectedIndex;
        CHK_TotemCons.Enabled = custom && tMode != (int)TrainerHeldItemMode.Unchanged;
        CHK_TotemZ.Enabled = custom && tMode == (int)TrainerHeldItemMode.Sensible;

        GB_AllyItem.Enabled = custom && currentHasAllies;
        int aMode = CB_AllyItemMode.SelectedIndex;
        CHK_AllyCons.Enabled = custom && currentHasAllies && aMode != (int)TrainerHeldItemMode.Unchanged;
        CHK_AllyZ.Enabled = custom && currentHasAllies && aMode == (int)TrainerHeldItemMode.Sensible;
    }
}
