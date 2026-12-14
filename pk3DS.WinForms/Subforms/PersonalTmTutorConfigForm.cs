using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace pk3DS.WinForms;

public sealed class PersonalTmTutorConfig
{
    public const int DefaultClassicTMHMPercent = 35;
    public const int DefaultClassicMoveTutorPercent = 30;
    public const int DefaultSmartSameTypePercent = 90;
    public const int DefaultSmartNormalTypePercent = 50;
    public const int DefaultSmartOtherTypePercent = 25;
    public const int DefaultFollowEvoNewTypePercent = 90;
    public const int DefaultFollowEvoOtherPercent = 10;

    private const string SettingsSection = "PersonalTmTutorConfig";

    public int ClassicTMHMPercent { get; set; } = DefaultClassicTMHMPercent;
    public int ClassicMoveTutorPercent { get; set; } = DefaultClassicMoveTutorPercent;
    public int SmartSameTypePercent { get; set; } = DefaultSmartSameTypePercent;
    public int SmartNormalTypePercent { get; set; } = DefaultSmartNormalTypePercent;
    public int SmartOtherTypePercent { get; set; } = DefaultSmartOtherTypePercent;
    public int FollowEvoNewTypePercent { get; set; } = DefaultFollowEvoNewTypePercent;
    public int FollowEvoOtherPercent { get; set; } = DefaultFollowEvoOtherPercent;

    public void ResetDefaults()
    {
        ClassicTMHMPercent = DefaultClassicTMHMPercent;
        ClassicMoveTutorPercent = DefaultClassicMoveTutorPercent;
        SmartSameTypePercent = DefaultSmartSameTypePercent;
        SmartNormalTypePercent = DefaultSmartNormalTypePercent;
        SmartOtherTypePercent = DefaultSmartOtherTypePercent;
        FollowEvoNewTypePercent = DefaultFollowEvoNewTypePercent;
        FollowEvoOtherPercent = DefaultFollowEvoOtherPercent;
    }

    public PersonalTmTutorConfig Clone() => new()
    {
        ClassicTMHMPercent = ClassicTMHMPercent,
        ClassicMoveTutorPercent = ClassicMoveTutorPercent,
        SmartSameTypePercent = SmartSameTypePercent,
        SmartNormalTypePercent = SmartNormalTypePercent,
        SmartOtherTypePercent = SmartOtherTypePercent,
        FollowEvoNewTypePercent = FollowEvoNewTypePercent,
        FollowEvoOtherPercent = FollowEvoOtherPercent,
    };

    public static PersonalTmTutorConfig LoadFromRandSettings()
    {
        var cfg = new PersonalTmTutorConfig();
        cfg.ClassicTMHMPercent = ReadInt(nameof(ClassicTMHMPercent), DefaultClassicTMHMPercent);
        cfg.ClassicMoveTutorPercent = ReadInt(nameof(ClassicMoveTutorPercent), DefaultClassicMoveTutorPercent);
        cfg.SmartSameTypePercent = ReadInt(nameof(SmartSameTypePercent), DefaultSmartSameTypePercent);
        cfg.SmartNormalTypePercent = ReadInt(nameof(SmartNormalTypePercent), DefaultSmartNormalTypePercent);
        cfg.SmartOtherTypePercent = ReadInt(nameof(SmartOtherTypePercent), DefaultSmartOtherTypePercent);
        cfg.FollowEvoNewTypePercent = ReadInt(nameof(FollowEvoNewTypePercent), DefaultFollowEvoNewTypePercent);
        cfg.FollowEvoOtherPercent = ReadInt(nameof(FollowEvoOtherPercent), DefaultFollowEvoOtherPercent);
        return cfg;
    }

    public void SaveToRandSettings()
    {
        WriteInt(nameof(ClassicTMHMPercent), ClassicTMHMPercent);
        WriteInt(nameof(ClassicMoveTutorPercent), ClassicMoveTutorPercent);
        WriteInt(nameof(SmartSameTypePercent), SmartSameTypePercent);
        WriteInt(nameof(SmartNormalTypePercent), SmartNormalTypePercent);
        WriteInt(nameof(SmartOtherTypePercent), SmartOtherTypePercent);
        WriteInt(nameof(FollowEvoNewTypePercent), FollowEvoNewTypePercent);
        WriteInt(nameof(FollowEvoOtherPercent), FollowEvoOtherPercent);
    }

    private static int ReadInt(string key, int fallback)
    {
        string raw = RandSettings.GetRawSetting(SettingsSection, key);
        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            return Math.Clamp(parsed, 0, 100);
        return fallback;
    }

    private static void WriteInt(string key, int value) =>
        RandSettings.SetRawSetting(SettingsSection, key, Math.Clamp(value, 0, 100).ToString(CultureInfo.InvariantCulture));
}

public sealed class PersonalTmTutorConfigForm : Form
{
    private readonly ToolTip toolTip;

    public NumericUpDown NUD_ClassicTMHM { get; }
    public NumericUpDown NUD_ClassicTutor { get; }
    public NumericUpDown NUD_SmartSameType { get; }
    public NumericUpDown NUD_SmartNormalType { get; }
    public NumericUpDown NUD_SmartOtherType { get; }
    public NumericUpDown NUD_FollowEvoNewType { get; }
    public NumericUpDown NUD_FollowEvoOther { get; }
    public Button B_RestoreDefaults { get; }

    public PersonalTmTutorConfig ResultConfig { get; private set; }

    public PersonalTmTutorConfigForm(PersonalTmTutorConfig current, bool smartTypeCompatEnabled, bool followEvosEnabled)
    {
        ArgumentNullException.ThrowIfNull(current);
        ResultConfig = current.Clone();

        Name = nameof(PersonalTmTutorConfigForm);
        Text = "Configure TM / HM && Tutor Compatibility Rates";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(458, 396);

        toolTip = new ToolTip
        {
            AutoPopDelay = 12000,
            InitialDelay = 250,
            ReshowDelay = 120,
            ShowAlways = true,
        };
        Disposed += (_, _) => toolTip.Dispose();

        // 1. Classic Group
        var gbClassic = new GroupBox
        {
            Name = "GB_ClassicRates",
            Text = "Classic Randomization (used when Smart Type Compat is OFF)",
            Location = new Point(12, 10),
            Size = new Size(434, 96),
        };
        var lClassicTm = CreateLabel("L_ClassicTMHM", "TM / HM Base Learn Chance (%):", new Point(12, 24));
        NUD_ClassicTMHM = CreatePercentNud("NUD_ClassicTMHM", new Point(342, 21), current.ClassicTMHMPercent);
        var lClassicTutor = CreateLabel("L_ClassicTutor", "Move Tutor Base Learn Chance (%):", new Point(12, 50));
        NUD_ClassicTutor = CreatePercentNud("NUD_ClassicTutor", new Point(342, 47), current.ClassicMoveTutorPercent);
        var lClassicNote = new Label
        {
            Name = "L_ClassicNote",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Location = new Point(12, 74),
            Text = smartTypeCompatEnabled
                ? "Disabled: Smart Type Compat replaces Classic percentages completely."
                : "Active: applies directly when Smart Type Compat is unchecked.",
        };
        lClassicTm.Enabled = NUD_ClassicTMHM.Enabled = !smartTypeCompatEnabled;
        lClassicTutor.Enabled = NUD_ClassicTutor.Enabled = !smartTypeCompatEnabled;
        gbClassic.Controls.AddRange([lClassicTm, NUD_ClassicTMHM, lClassicTutor, NUD_ClassicTutor, lClassicNote]);

        // 2. Smart Type Compat Group
        var gbSmart = new GroupBox
        {
            Name = "GB_SmartRates",
            Text = "Smart Type Compat (replaces Classic percentages completely)",
            Location = new Point(12, 114),
            Size = new Size(434, 122),
        };
        var lSmartSame = CreateLabel("L_SmartSameType", "Same Type as Pokémon (STAB) (%):", new Point(12, 24));
        NUD_SmartSameType = CreatePercentNud("NUD_SmartSameType", new Point(342, 21), current.SmartSameTypePercent);
        var lSmartNormal = CreateLabel("L_SmartNormalType", "Normal-Type Moves (%):", new Point(12, 50));
        NUD_SmartNormalType = CreatePercentNud("NUD_SmartNormalType", new Point(342, 47), current.SmartNormalTypePercent);
        var lSmartOther = CreateLabel("L_SmartOtherType", "Other Non-Matching Types (%):", new Point(12, 76));
        NUD_SmartOtherType = CreatePercentNud("NUD_SmartOtherType", new Point(342, 73), current.SmartOtherTypePercent);
        var lSmartNote = new Label
        {
            Name = "L_SmartNote",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Location = new Point(12, 100),
            Text = smartTypeCompatEnabled
                ? "Active: replaces Classic TM/HM and Tutor chances by move type."
                : "Disabled: check 'Smart Type Compat' to use type-based percentages.",
        };
        lSmartSame.Enabled = NUD_SmartSameType.Enabled = smartTypeCompatEnabled;
        lSmartNormal.Enabled = NUD_SmartNormalType.Enabled = smartTypeCompatEnabled;
        lSmartOther.Enabled = NUD_SmartOtherType.Enabled = smartTypeCompatEnabled;
        gbSmart.Controls.AddRange([lSmartSame, NUD_SmartSameType, lSmartNormal, NUD_SmartNormalType, lSmartOther, NUD_SmartOtherType, lSmartNote]);

        // 3. Follow Evos Group
        var gbFollow = new GroupBox
        {
            Name = "GB_FollowEvoRates",
            Text = "TMs/Tutors Follow Evos (100% inherited from pre-evo)",
            Location = new Point(12, 244),
            Size = new Size(434, 102),
        };
        var lFollowNew = CreateLabel("L_FollowEvoNewType", "New Type Gained on Evolution (%):", new Point(12, 24));
        NUD_FollowEvoNewType = CreatePercentNud("NUD_FollowEvoNewType", new Point(342, 21), current.FollowEvoNewTypePercent);
        var lFollowOther = CreateLabel("L_FollowEvoOther", "Other New Moves on Evolution (%):", new Point(12, 50));
        NUD_FollowEvoOther = CreatePercentNud("NUD_FollowEvoOther", new Point(342, 47), current.FollowEvoOtherPercent);
        var lFollowNote = new Label
        {
            Name = "L_FollowNote",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Location = new Point(12, 76),
            Text = !followEvosEnabled
                ? "Disabled: check 'TMs/Tutors Follow Evos' to enable inheritance && bonus rolls."
                : (!smartTypeCompatEnabled
                    ? "Note: 'New Type Gained' requires Smart Type Compat; 'Other New Moves' is active."
                    : "Active: inherits 100% from pre-evo and replaces base roll for unlearned moves."),
        };

        bool allowNewType = followEvosEnabled && smartTypeCompatEnabled;
        lFollowNew.Enabled = NUD_FollowEvoNewType.Enabled = allowNewType;
        lFollowOther.Enabled = NUD_FollowEvoOther.Enabled = followEvosEnabled;
        gbFollow.Controls.AddRange([lFollowNew, NUD_FollowEvoNewType, lFollowOther, NUD_FollowEvoOther, lFollowNote]);

        // Bottom Buttons
        B_RestoreDefaults = new Button
        {
            Name = "B_RestoreDefaults",
            Text = "Restore Defaults",
            Location = new Point(12, 358),
            Size = new Size(124, 26),
            UseVisualStyleBackColor = true,
        };
        B_RestoreDefaults.Click += (_, _) =>
        {
            NUD_ClassicTMHM.Value = PersonalTmTutorConfig.DefaultClassicTMHMPercent;
            NUD_ClassicTutor.Value = PersonalTmTutorConfig.DefaultClassicMoveTutorPercent;
            NUD_SmartSameType.Value = PersonalTmTutorConfig.DefaultSmartSameTypePercent;
            NUD_SmartNormalType.Value = PersonalTmTutorConfig.DefaultSmartNormalTypePercent;
            NUD_SmartOtherType.Value = PersonalTmTutorConfig.DefaultSmartOtherTypePercent;
            NUD_FollowEvoNewType.Value = PersonalTmTutorConfig.DefaultFollowEvoNewTypePercent;
            NUD_FollowEvoOther.Value = PersonalTmTutorConfig.DefaultFollowEvoOtherPercent;
        };

        var bOk = new Button
        {
            Name = "B_OK",
            Text = "OK",
            Location = new Point(286, 358),
            Size = new Size(76, 26),
            UseVisualStyleBackColor = true,
            DialogResult = DialogResult.OK,
        };
        bOk.Click += (_, _) =>
        {
            ResultConfig = new PersonalTmTutorConfig
            {
                ClassicTMHMPercent = (int)NUD_ClassicTMHM.Value,
                ClassicMoveTutorPercent = (int)NUD_ClassicTutor.Value,
                SmartSameTypePercent = (int)NUD_SmartSameType.Value,
                SmartNormalTypePercent = (int)NUD_SmartNormalType.Value,
                SmartOtherTypePercent = (int)NUD_SmartOtherType.Value,
                FollowEvoNewTypePercent = (int)NUD_FollowEvoNewType.Value,
                FollowEvoOtherPercent = (int)NUD_FollowEvoOther.Value,
            };
        };

        var bCancel = new Button
        {
            Name = "B_Cancel",
            Text = "Cancel",
            Location = new Point(370, 358),
            Size = new Size(76, 26),
            UseVisualStyleBackColor = true,
            DialogResult = DialogResult.Cancel,
        };

        AcceptButton = bOk;
        CancelButton = bCancel;

        Controls.AddRange([gbClassic, gbSmart, gbFollow, B_RestoreDefaults, bOk, bCancel]);

        // ToolTips
        toolTip.SetToolTip(NUD_ClassicTMHM, "Base percentage chance to learn each TM/HM when Smart Type Compat is OFF (default: 35%).");
        toolTip.SetToolTip(NUD_ClassicTutor, "Base percentage chance to learn each Battle Resort / Beach Tutor move when Smart Type Compat is OFF (default: 30%).");
        toolTip.SetToolTip(NUD_SmartSameType, "Learn chance when move matches either of the Pokémon's types. Replaces Classic % when Smart Type Compat is ON (default: 90%).");
        toolTip.SetToolTip(NUD_SmartNormalType, "Learn chance for Normal-type moves on non-Normal Pokémon when Smart Type Compat is ON (default: 50%).");
        toolTip.SetToolTip(NUD_SmartOtherType, "Learn chance for non-STAB, non-Normal moves when Smart Type Compat is ON (default: 25%).");

        string newTypeTip = allowNewType
            ? "Learn chance for unlearned moves whose type was newly gained upon evolving (default: 90%). Requires Smart Type Compat."
            : "Requires 'Smart Type Compat' (and 'TMs/Tutors Follow Evos') to detect types newly gained upon evolving.";
        toolTip.SetToolTip(lFollowNew, newTypeTip);
        toolTip.SetToolTip(NUD_FollowEvoNewType, newTypeTip);

        string otherEvoTip = "Learn chance for other unlearned TMs/Tutors upon evolving (default: 10%). Works with or without Smart Type Compat and replaces the evolution's original base roll instead of stacking another full roll per stage (0% = pre-evo + level-up moves only).";
        toolTip.SetToolTip(lFollowOther, otherEvoTip);
        toolTip.SetToolTip(NUD_FollowEvoOther, otherEvoTip);
        toolTip.SetToolTip(B_RestoreDefaults, "Resets all 7 TM/HM && Tutor compatibility percentages to default values (35/30, 90/50/25, 90/10).");
    }

    private static Label CreateLabel(string name, string text, Point location) => new()
    {
        Name = name,
        Text = text,
        AutoSize = true,
        Location = location,
    };

    private static NumericUpDown CreatePercentNud(string name, Point location, int value) => new()
    {
        Name = name,
        Location = location,
        Size = new Size(76, 20),
        Minimum = 0,
        Maximum = 100,
        Value = Math.Clamp(value, 0, 100),
    };
}
