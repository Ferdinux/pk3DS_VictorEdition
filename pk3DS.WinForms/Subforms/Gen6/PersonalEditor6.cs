using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Windows.Forms;
using pk3DS.Core.Structures.PersonalInfo;
using pk3DS.Core;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public partial class PersonalEditor6 : Form
{
    public PersonalEditor6(byte[][] infiles)
    {
        InitializeComponent();
        helditem_boxes = [CB_HeldItem1, CB_HeldItem2, CB_HeldItem3];
        ability_boxes = [CB_Ability1, CB_Ability2, CB_Ability3];
        typing_boxes = [CB_Type1, CB_Type2];
        eggGroup_boxes = [CB_EggGroup1, CB_EggGroup2];
        byte_boxes = [TB_BaseHP, TB_BaseATK, TB_BaseDEF, TB_BaseSPA, TB_BaseSPD, TB_BaseSPE, TB_Gender, TB_HatchCycles, TB_Friendship, TB_CatchRate,
        ];
        ev_boxes = [TB_HPEVs, TB_ATKEVs, TB_DEFEVs, TB_SPEEVs, TB_SPAEVs, TB_SPDEVs];
        rstat_boxes = [CHK_rHP, CHK_rATK, CHK_rDEF, CHK_rSPA, CHK_rSPD, CHK_rSPE];
        files = infiles;

        abilities = Main.Config.GetText(TextName.AbilityNames);
        moves = Main.Config.GetText(TextName.MoveNames);
        items = Main.Config.GetText(TextName.ItemNames);
        species = Main.Config.GetText(TextName.SpeciesNames);
        types = Main.Config.GetText(TextName.Types);
        species[0] = "---";
        abilities[0] = items[0] = moves[0] = "";
        string[][] AltForms = Main.Config.Personal.GetFormList(species, Main.Config.MaxSpeciesID);
        species = Main.Config.Personal.GetPersonalEntryList(AltForms, species, Main.Config.MaxSpeciesID, out baseForms, out formVal);
        TMHMEditor6.GetTMHMList(out TMs, out HMs);

        Setup(); //Turn string resources into arrays
        CB_Species.SelectedIndex = 1;
        LoadBannedAbilities();
        tmTutorConfig = PersonalTmTutorConfig.LoadFromRandSettings();
        RandSettings.GetFormSettings(this, TP_Randomizer.Controls);
        SyncBannedAbilitiesFromWonderGuardCheckbox(persist: false);
        CHK_WGuard.CheckedChanged += CHK_WGuard_CheckedChanged;
        CHK_Type.CheckedChanged += (_, _) => SyncRandomizerDependentStates();
        CHK_EggGroup.CheckedChanged += (_, _) => SyncRandomizerDependentStates();
        CHK_EXP.CheckedChanged += (_, _) => SyncRandomizerDependentStates();
        CHK_CatchRateMod.CheckedChanged += (_, _) => SyncRandomizerDependentStates();
        CHK_Stats_CheckedChanged(null, null);
        CHK_Ability_CheckedChanged(null, null);
        CHK_TMCompat_CheckedChanged(null, null);
        SyncRandomizerDependentStates();
        ApplyRandomizerEnhancementDivider();
        UpdateBannedAbilitiesButton();
        InitEnhancementToolTips();

        origFiles = EditorSession.CloneFiles(files);
        session = EditorSession.AttachBar(
            this,
            hasChanges: HasUnsavedChanges,
            onSave: () =>
            {
                if (entry > -1) SaveEntry();
            },
            onReset: ResetData,
            onDiscard: () =>
            {
                EditorSession.RestoreFiles(files, origFiles);
                Main.Config.InitializePersonal();
            },
            onBeforeClose: () =>
            {
                tmTutorConfig.SaveToRandSettings();
                RandSettings.SetFormSettings(this, TP_Randomizer.Controls);
            },
            saveTargetDescription: "Writes updated Pokémon stats, types, abilities, items, and compatibility to the ROM.");
    }

    private readonly EditorSession session;
    private readonly byte[][] origFiles;

    private bool HasUnsavedChanges()
    {
        if (entry > -1) SaveEntry();
        return !EditorSession.FilesEqual(files, origFiles);
    }

    private void ResetData()
    {
        EditorSession.RestoreFiles(files, origFiles);
        Main.Config.InitializePersonal();
        if (entry > -1)
            ReadEntry();
    }

    private HashSet<int> bannedAbilities = [];
    private bool syncingWonderGuard;
    private PersonalTmTutorConfig tmTutorConfig = new();
    private ToolTip enhancementToolTip;

    private string AbilityPresetsDirectory => Path.Combine(Application.StartupPath, "AbilityPresets");
    private string LastBannedAbilitiesPath => AbilityBanStore.GetDefaultPath(AbilityPresetsDirectory, Main.Config);

    private void LoadBannedAbilities()
    {
        if (File.Exists(LastBannedAbilitiesPath))
            bannedAbilities = AbilityBanStore.ReadBannedFile(LastBannedAbilitiesPath, Main.Config.Info.MaxAbilityID);
        else
            bannedAbilities = AbilityFilterCatalog.GetDefaultBannedAbilities(Main.Config);
    }

    private void UpdateBannedAbilitiesButton()
    {
        B_BannedAbilities.Text = $"Banned Abilities ({bannedAbilities.Count})...";
    }

    private void SyncBannedAbilitiesFromWonderGuardCheckbox(bool persist)
    {
        if (syncingWonderGuard)
            return;

        bool changed = CHK_WGuard.Checked
            ? bannedAbilities.Remove(AbilityFilterCatalog.WonderGuardId)
            : bannedAbilities.Add(AbilityFilterCatalog.WonderGuardId);
        UpdateBannedAbilitiesButton();
        if (persist && changed)
            AbilityBanStore.WriteBannedFile(LastBannedAbilitiesPath, bannedAbilities, abilities);
    }

    private void CHK_WGuard_CheckedChanged(object sender, EventArgs e) => SyncBannedAbilitiesFromWonderGuardCheckbox(persist: true);

    private void B_BannedAbilities_Click(object sender, EventArgs e)
    {
        using var dlg = new AbilityExclusionForm(Main.Config, abilities, bannedAbilities, AbilityPresetsDirectory);
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        bannedAbilities = new HashSet<int>(dlg.BannedAbilities);
        syncingWonderGuard = true;
        try
        {
            CHK_WGuard.Checked = !bannedAbilities.Contains(AbilityFilterCatalog.WonderGuardId);
        }
        finally
        {
            syncingWonderGuard = false;
        }
        AbilityBanStore.WriteBannedFile(LastBannedAbilitiesPath, bannedAbilities, abilities);
        UpdateBannedAbilitiesButton();
    }

    private void B_TMCompatConfig_Click(object sender, EventArgs e)
    {
        using var dlg = new PersonalTmTutorConfigForm(tmTutorConfig, CHK_SmartTMType.Checked, CHK_SmartTMFollowEvos.Checked, hasMoveTutors: Main.Config.ORAS);
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        tmTutorConfig = dlg.ResultConfig;
        tmTutorConfig.SaveToRandSettings();
    }

    private void InitEnhancementToolTips()
    {
        enhancementToolTip = new ToolTip
        {
            AutoPopDelay = 12000,
            InitialDelay = 300,
            ReshowDelay = 150,
            ShowAlways = true,
        };
        Disposed += (_, _) => enhancementToolTip.Dispose();

        enhancementToolTip.SetToolTip(CHK_WGuard, "Allows Wonder Guard to be rolled on random species. Linked to Banned Abilities: unchecking bans Wonder Guard there, and checking allows it.");
        enhancementToolTip.SetToolTip(CHK_KeepShedinjaWG, "Preserves Wonder Guard on Shedinja even when Abilities are randomized.");
        enhancementToolTip.SetToolTip(CHK_EnsureTwoAbils, "Guarantees two distinct normal abilities (Ability 1 != Ability 2) whenever enough unbanned abilities exist.");
        enhancementToolTip.SetToolTip(CHK_AbilsFollowEvos, "Copies randomized abilities from pre-evolutions up their evolution chain.");
        enhancementToolTip.SetToolTip(B_BannedAbilities, "Open filter/exclusion list to ban Useless/Form, Negative, Trapping, Bad, or custom abilities. Wonder Guard stays synced with the Wonder Guard checkbox.");
        enhancementToolTip.SetToolTip(CHK_SmartTMType, "Completely replaces Classic TM/HM & Tutor base rates with your configured Same-Type / Normal / Other percentages (default: 90% / 50% / 25%).");
        enhancementToolTip.SetToolTip(CHK_SmartTMLevelUp, "Always grants TM/Tutor compatibility for moves the Pokémon already learns by level-up.");
        enhancementToolTip.SetToolTip(CHK_SmartTMFollowEvos, "Evolved Pokémon inherit 100% of pre-evo TMs/Tutors and replace the base roll on unlearned moves with your configured New Type (needs Smart Type Compat, default 90%) & Other New Moves (default 10%) chances instead of stacking.");
        enhancementToolTip.SetToolTip(B_TMCompatConfig, "Configure learning chances for Classic TM/HM & Tutors, Smart Type Compat, and Follow Evos rates.");

        const string tipStatDev = "Maximum percentage deviation allowed above or below each original base stat (e.g., 25% lets a 100 stat roll between 75 and 124).";
        const string tipSingleType = "Chance (%) a Pokémon gets a single type (monotype) when randomizing Types. Otherwise a second, distinct type is rolled.";
        const string tipSingleEgg = "Chance (%) a Pokémon gets a single egg group when randomizing Egg Groups. Otherwise a second, distinct egg group is rolled.";
        const string tipExp = "Multiplies every Pokémon's base EXP yield by this percentage.";
        const string tipCatchMod = "Sets every Pokémon's catch rate to this fixed value (3 = hardest, 255 = easiest).";

        enhancementToolTip.SetToolTip(L_StatDev, tipStatDev);
        enhancementToolTip.SetToolTip(NUD_StatDev, tipStatDev);
        enhancementToolTip.SetToolTip(CHK_Shuffle, "Randomly shuffles a Pokémon's 6 existing base stats (works independently of Randomize Stats).");
        enhancementToolTip.SetToolTip(CHK_Type, "Randomizes each Pokémon's primary and secondary types.");
        enhancementToolTip.SetToolTip(L_SingleType, tipSingleType);
        enhancementToolTip.SetToolTip(NUD_TypePercent, tipSingleType);
        enhancementToolTip.SetToolTip(CHK_EggGroup, "Randomizes each Pokémon's primary and secondary egg groups.");
        enhancementToolTip.SetToolTip(L_Same, tipSingleEgg);
        enhancementToolTip.SetToolTip(NUD_Egg, tipSingleEgg);
        enhancementToolTip.SetToolTip(CHK_EXP, tipExp);
        enhancementToolTip.SetToolTip(L_FinalXP, tipExp);
        enhancementToolTip.SetToolTip(NUD_EXP, tipExp);
        enhancementToolTip.SetToolTip(CHK_CatchRateMod, tipCatchMod);
        enhancementToolTip.SetToolTip(L_CatchRateMod, tipCatchMod);
        enhancementToolTip.SetToolTip(NUD_CatchRateMod, tipCatchMod);
    }

    private void SyncRandomizerDependentStates()
    {
        L_SingleType.Enabled = NUD_TypePercent.Enabled = CHK_Type.Checked;
        L_Same.Enabled = NUD_Egg.Enabled = CHK_EggGroup.Checked;
        L_FinalXP.Enabled = NUD_EXP.Enabled = CHK_EXP.Checked;
        L_CatchRateMod.Enabled = NUD_CatchRateMod.Enabled = CHK_CatchRateMod.Checked;
    }

    private void ApplyRandomizerEnhancementDivider()
    {
        NUD_StatDev.Left = Math.Max(NUD_StatDev.Left, L_StatDev.Right + 4);
        NUD_TypePercent.Left = Math.Max(NUD_TypePercent.Left, L_SingleType.Right + 4);
        NUD_Egg.Left = Math.Max(NUD_Egg.Left, L_Same.Right + 4);

        int dividerY = (CHK_Shuffle.Bottom + CHK_KeepShedinjaWG.Top) / 2;
        var divider = new Label
        {
            Name = "L_RandDivider",
            AutoSize = false,
            BorderStyle = BorderStyle.Fixed3D,
            Location = new Point(6, dividerY),
            Size = new Size(GB_Randomizer.ClientSize.Width - 12, 2),
        };
        GB_Randomizer.Controls.Add(divider);
    }
    #region Global Variables
    private readonly string mode = Main.Config.ORAS ? "ORAS" : "XY";
    private readonly byte[][] files;

    private string[] items = [];
    private string[] moves = [];
    private string[] species = [];
    private readonly string[] abilities = [];

    private readonly ComboBox[] helditem_boxes;
    private readonly ComboBox[] ability_boxes;
    private readonly ComboBox[] typing_boxes;
    private readonly ComboBox[] eggGroup_boxes;

    private readonly MaskedTextBox[] byte_boxes;
    private readonly MaskedTextBox[] ev_boxes;
    private readonly CheckBox[] rstat_boxes;

    private readonly string[] types = [];

    private readonly string[] eggGroups = ["---", "Monster", "Water 1", "Bug", "Flying", "Field", "Fairy", "Grass", "Human-Like", "Water 3", "Mineral", "Amorphous", "Water 2", "Ditto", "Dragon", "Undiscovered",
    ];
    private readonly string[] EXPGroups = ["Medium-Fast", "Erratic", "Fluctuating", "Medium-Slow", "Fast", "Slow"];
    private readonly string[] colors = ["Red", "Blue", "Yellow", "Green", "Black", "Brown", "Purple", "Gray", "White", "Pink",
    ];

    /*
    public string[] tutormoves = { "Frenzy Plant", "Blast Burn", "Hydro Cannon", "Grass Pledge", "Fire Pledge", "Water Pledge", "Draco Meteor", "Dragon's Ascent" };
    public string[] tutor1 = { "Bug Bite", "Covet", "Super Fang", "Dual Chop", "Signal Beam", "Iron Head", "Seed Bomb", "Drill Run", "Bounce", "Low Kick", "Gunk Shot", "Uproar", "Thunder Punch", "Fire Punch", "Ice Punch" };
    public string[] tutor2 = { "Magic Coat", "Block", "Earth Power", "Foul Play", "Gravity", "Magnet Rise", "Iron Defense", "Last Resort", "Superpower", "Electroweb", "Icy Wind", "Aqua Tail", "Dark Pulse", "Zen Headbutt", "Dragon Pulse", "Hyper Voice", "Iron Tail" };
    public string[] tutor3 = { "Bind", "Snore", "Knock Off", "Synthesis", "Heat Wave", "Role Play", "Heal Bell", "Tailwind", "Sky Attack", "Pain Split", "Giga Drain", "Drain Punch", "Air Cutter", "Focus Punch", "Shock Wave", "Water Pulse" };
    public string[] tutor4 = { "Gastro Acid", "Worry Seed", "Spite", "After You", "Helping Hand", "Trick", "Magic Room", "Wonder Room", "Endeavor", "Outrage", "Recycle", "Snatch", "Stealth Rock", "Sleep Talk", "Skill Swap" };
    */
    private readonly ushort[] tutormoves = [520, 519, 518, 338, 307, 308, 434, 620];
    private readonly ushort[] tutor1 = [450, 343, 162, 530, 324, 442, 402, 529, 340, 067, 441, 253, 009, 007, 008];
    private readonly ushort[] tutor2 = [277, 335, 414, 492, 356, 393, 334, 387, 276, 527, 196, 401, 399, 428, 406, 304, 231,
    ];
    private readonly ushort[] tutor3 = [020, 173, 282, 235, 257, 272, 215, 366, 143, 220, 202, 409, 355, 264, 351, 352,
    ];
    private readonly ushort[] tutor4 = [380, 388, 180, 495, 270, 271, 478, 472, 283, 200, 278, 289, 446, 214, 285];

    private readonly int[] baseForms, formVal;
    private readonly ushort[] TMs, HMs;
    private int entry = -1;
    #endregion
    private void Setup()
    {
        CLB_TMHM.Items.Clear();
        int hmcount = Main.Config.ORAS ? 7 : 5;

        if (TMs.Length == 0) // No ExeFS to grab TMs from.
        {
            for (int i = 1; i <= 100; i++)
                CLB_TMHM.Items.Add($"TM{i:00}");
            for (int i = 1; i <= hmcount; i++)
                CLB_TMHM.Items.Add($"HM{i:00}");
        }
        else // Use TMHM moves.
        {
            for (int i = 1; i <= 100; i++)
                CLB_TMHM.Items.Add($"TM{i:00} {moves[TMs[i - 1]]}");
            for (int i = 1; i <= hmcount; i++)
                CLB_TMHM.Items.Add($"HM{i:00} {moves[HMs[i - 1]]}");
        }
        for (int i = 0; i < tutormoves.Length - 1; i++)
            CLB_MoveTutors.Items.Add(moves[tutormoves[i]]);

        if (mode == "XY")
        {
            string[] temp_items = new string[718]; // 719 items in XY
            Array.Copy(items, temp_items, temp_items.Length);
            items = temp_items;

            string[] temp_moves = new string[moves.Length - 4]; // 4 new moves added in ORAS
            Array.Copy(moves, temp_moves, temp_moves.Length);
            moves = temp_moves;

            string[] temp_species = new string[799]; // 799 species in XY
            Array.Copy(species, temp_species, temp_species.Length);
            species = temp_species;

            CLB_ORASTutors.Visible =
                CLB_ORASTutors.Enabled =
                    L_ORASTutors.Visible = false;
            CHK_ORASTutors.Visible = false;
        }
        else if (mode == "ORAS")
        {
            CLB_MoveTutors.Items.Add(moves[tutormoves[^1]]); //Dragon's Ascent
            ushort[] liveTutors = MoveTutorHandler.GetCurrentCompatTutorMoves(Main.Config, Main.ExeFSPath);
            int expectedCount = tutor1.Length + tutor2.Length + tutor3.Length + tutor4.Length;
            if (liveTutors.Length == expectedCount)
            {
                foreach (ushort tm in liveTutors)
                    CLB_ORASTutors.Items.Add(tm < moves.Length ? moves[tm] : $"Move #{tm}");
            }
            else
            {
                foreach (ushort tm in tutor1)
                    CLB_ORASTutors.Items.Add(moves[tm]);
                foreach (ushort tm in tutor2)
                    CLB_ORASTutors.Items.Add(moves[tm]);
                foreach (ushort tm in tutor3)
                    CLB_ORASTutors.Items.Add(moves[tm]);
                foreach (ushort tm in tutor4)
                    CLB_ORASTutors.Items.Add(moves[tm]);
            }

            CLB_ORASTutors.Visible =
                CLB_ORASTutors.Enabled =
                    L_ORASTutors.Visible = true;
        }
        for (int i = 0; i < species.Length; i++)
            CB_Species.Items.Add($"{species[i]} - {i:000}");

        foreach (ComboBox cb in helditem_boxes)
        {
            cb.Items.AddRange(items);
        }

        foreach (ComboBox cb in ability_boxes)
        {
            cb.Items.AddRange(abilities);
        }

        foreach (ComboBox cb in typing_boxes)
        {
            cb.Items.AddRange(types);
        }

        foreach (ComboBox cb in eggGroup_boxes)
        {
            cb.Items.AddRange(eggGroups);
        }

        CB_Color.Items.AddRange(colors);

        CB_EXPGroup.Items.AddRange(EXPGroups);
    }

    private void CB_Species_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (entry > -1 && !dumping) SaveEntry();
        entry = CB_Species.SelectedIndex;
        ReadEntry();
    }

    private void ByteLimiter(object sender, EventArgs e)
    {
        if (sender is not MaskedTextBox mtb)
            return;
        _ = int.TryParse(mtb.Text, out int val);
        if (Array.IndexOf(byte_boxes, mtb) > -1 && val > 255)
            mtb.Text = "255";
        else if (Array.IndexOf(ev_boxes, mtb) > -1 && val > 3)
            mtb.Text = "3";
    }

    private PersonalInfo pkm;

    private void ReadInfo()
    {
        pkm = Main.SpeciesStat[entry];

        TB_BaseHP.Text = pkm.HP.ToString("000");
        TB_BaseATK.Text = pkm.ATK.ToString("000");
        TB_BaseDEF.Text = pkm.DEF.ToString("000");
        TB_BaseSPE.Text = pkm.SPE.ToString("000");
        TB_BaseSPA.Text = pkm.SPA.ToString("000");
        TB_BaseSPD.Text = pkm.SPD.ToString("000");
        TB_HPEVs.Text = pkm.EV_HP.ToString("0");
        TB_ATKEVs.Text = pkm.EV_ATK.ToString("0");
        TB_DEFEVs.Text = pkm.EV_DEF.ToString("0");
        TB_SPEEVs.Text = pkm.EV_SPE.ToString("0");
        TB_SPAEVs.Text = pkm.EV_SPA.ToString("0");
        TB_SPDEVs.Text = pkm.EV_SPD.ToString("0");

        CB_Type1.SelectedIndex = pkm.Types[0];
        CB_Type2.SelectedIndex = pkm.Types[1];

        TB_CatchRate.Text = pkm.CatchRate.ToString("000");
        TB_Stage.Text = pkm.EvoStage.ToString("0");

        CB_HeldItem1.SelectedIndex = pkm.Items[0];
        CB_HeldItem2.SelectedIndex = pkm.Items[1];
        CB_HeldItem3.SelectedIndex = pkm.Items[2];

        TB_Gender.Text = pkm.Gender.ToString("000");
        TB_HatchCycles.Text = pkm.HatchCycles.ToString("000");
        TB_Friendship.Text = pkm.BaseFriendship.ToString("000");

        CB_EXPGroup.SelectedIndex = pkm.EXPGrowth;

        CB_EggGroup1.SelectedIndex = pkm.EggGroups[0];
        CB_EggGroup2.SelectedIndex = pkm.EggGroups[1];

        CB_Ability1.SelectedIndex = pkm.Abilities[0];
        CB_Ability2.SelectedIndex = pkm.Abilities[1];
        CB_Ability3.SelectedIndex = pkm.Abilities[2];

        TB_FormeCount.Text = pkm.FormeCount.ToString("000");
        TB_FormeSprite.Text = pkm.FormeSprite.ToString("000");

        TB_RawColor.Text = pkm.Color.ToString("000");
        CB_Color.SelectedIndex = pkm.Color & 0xF;

        TB_BaseExp.Text = pkm.BaseEXP.ToString("000");
        TB_BST.Text = pkm.BST.ToString("000");

        TB_Height.Text = ((decimal)pkm.Height / 100).ToString("00.00");
        TB_Weight.Text = ((decimal)pkm.Weight / 10).ToString("000.0");

        for (int i = 0; i < CLB_TMHM.Items.Count; i++)
            CLB_TMHM.SetItemChecked(i, pkm.TMHM[i]); // Bitflags for TMHM

        for (int i = 0; i < CLB_MoveTutors.Items.Count; i++)
            CLB_MoveTutors.SetItemChecked(i, pkm.TypeTutors[i]); // Bitflags for Tutors

        if (pkm.SpecialTutors.Length > 0)
        {
            int[] len = [tutor1.Length, tutor2.Length, tutor3.Length, tutor4.Length];
            int ctr = 0;
            for (int i = 0; i < len.Length; i++)
            {
                for (int b = 0; b < len[i]; b++)
                    CLB_ORASTutors.SetItemChecked(ctr++, pkm.SpecialTutors[i][b]);
            }
        }
    }

    private void ReadEntry()
    {
        ReadInfo();

        if (dumping) return;
        int s = baseForms[entry];
        int f = formVal[entry];
        if (entry <= Main.Config.MaxSpeciesID)
            s = entry;
        var rawImg = WinFormsUtil.GetSprite(s, f, 0, 0, Main.Config);
        var bigImg = new Bitmap(rawImg.Width * 2, rawImg.Height * 2);
        for (int x = 0; x < rawImg.Width; x++)
        {
            for (int y = 0; y < rawImg.Height; y++)
            {
                Color c = rawImg.GetPixel(x, y);
                bigImg.SetPixel(2 * x, 2 * y, c);
                bigImg.SetPixel((2 * x) + 1, 2 * y, c);
                bigImg.SetPixel(2 * x, (2 * y) + 1, c);
                bigImg.SetPixel((2 * x) + 1, (2 * y) + 1, c);
            }
        }
        PB_MonSprite.Image = bigImg;
    }

    private void SavePersonal()
    {
        pkm.HP = Convert.ToByte(TB_BaseHP.Text);
        pkm.ATK = Convert.ToByte(TB_BaseATK.Text);
        pkm.DEF = Convert.ToByte(TB_BaseDEF.Text);
        pkm.SPE = Convert.ToByte(TB_BaseSPE.Text);
        pkm.SPA = Convert.ToByte(TB_BaseSPA.Text);
        pkm.SPD = Convert.ToByte(TB_BaseSPD.Text);

        pkm.EV_HP = Convert.ToByte(TB_HPEVs.Text);
        pkm.EV_ATK = Convert.ToByte(TB_ATKEVs.Text);
        pkm.EV_DEF = Convert.ToByte(TB_DEFEVs.Text);
        pkm.EV_SPE = Convert.ToByte(TB_SPEEVs.Text);
        pkm.EV_SPA = Convert.ToByte(TB_SPAEVs.Text);
        pkm.EV_SPD = Convert.ToByte(TB_SPDEVs.Text);

        pkm.CatchRate = Convert.ToByte(TB_CatchRate.Text);
        pkm.EvoStage = Convert.ToByte(TB_Stage.Text);

        pkm.Types = [CB_Type1.SelectedIndex, CB_Type2.SelectedIndex];
        pkm.Items = [CB_HeldItem1.SelectedIndex, CB_HeldItem2.SelectedIndex, CB_HeldItem3.SelectedIndex];

        pkm.Gender = Convert.ToByte(TB_Gender.Text);
        pkm.HatchCycles = Convert.ToByte(TB_HatchCycles.Text);
        pkm.BaseFriendship = Convert.ToByte(TB_Friendship.Text);
        pkm.EXPGrowth = (byte)CB_EXPGroup.SelectedIndex;
        pkm.EggGroups = [CB_EggGroup1.SelectedIndex, CB_EggGroup2.SelectedIndex];
        pkm.Abilities = [CB_Ability1.SelectedIndex, CB_Ability2.SelectedIndex, CB_Ability3.SelectedIndex];

        pkm.FormeSprite = Convert.ToUInt16(TB_FormeSprite.Text);
        pkm.FormeCount = Convert.ToByte(TB_FormeCount.Text);
        pkm.Color = (byte)(Convert.ToByte(CB_Color.SelectedIndex) | (Convert.ToByte(TB_RawColor.Text) & 0xF0));
        pkm.BaseEXP = Convert.ToUInt16(TB_BaseExp.Text);

        _ = decimal.TryParse(TB_Height.Text, out var h);
        _ = decimal.TryParse(TB_Weight.Text, out var w);
        pkm.Height = (int)(h * 100);
        pkm.Weight = (int)(w * 10);

        for (int i = 0; i < CLB_TMHM.Items.Count; i++)
            pkm.TMHM[i] = CLB_TMHM.GetItemChecked(i);

        for (int t = 0; t < CLB_MoveTutors.Items.Count; t++)
            pkm.TypeTutors[t] = CLB_MoveTutors.GetItemChecked(t);

        if (!Main.Config.ORAS) return;

        int[] len = [tutor1.Length, tutor2.Length, tutor3.Length, tutor4.Length];
        int ctr = 0;
        for (int i = 0; i < 4; i++)
        {
            for (int t = 0; t < len[i]; t++)
                pkm.SpecialTutors[i][t] = CLB_ORASTutors.GetItemChecked(ctr++);
        }
    }

    private void SaveEntry()
    {
        SavePersonal();
        byte[] edits = pkm.Write();
        files[entry] = edits;
    }

    private void B_Randomize_Click(object sender, EventArgs e)
    {
        SaveEntry();

        ushort[] compatTutors = Main.Config.ORAS
            ? MoveTutorHandler.GetCurrentCompatTutorMoves(Main.Config, Main.ExeFSPath)
            : [];
        if (compatTutors.Length == 0 && Main.Config.ORAS)
            compatTutors = [.. tutor1, .. tutor2, .. tutor3, .. tutor4];

        // input settings
        var rnd = new PersonalRandomizer(Main.SpeciesStat, Main.Config)
        {
            TypeCount = CB_Type1.Items.Count,
            ModifyCatchRate = CHK_CatchRate.Checked,
            ModifyEggGroup = CHK_EggGroup.Checked,
            ModifyStats = CHK_Stats.Checked,
            ShuffleStats = CHK_Shuffle.Checked,
            StatsToRandomize = rstat_boxes.Select(g => g.Checked).ToArray(),
            ModifyAbilities = CHK_Ability.Checked,
            ModifyLearnsetTM = CHK_TM.Checked,
            ModifyLearnsetHM = CHK_HM.Checked,
            ModifyLearnsetTypeTutors = CHK_Tutors.Checked,
            ModifyLearnsetMoveTutors = Main.Config.ORAS && CHK_ORASTutors.Checked,
            ModifyTypes = CHK_Type.Checked,
            ModifyHeldItems = CHK_Item.Checked,
            SameTypeChance = NUD_TypePercent.Value,
            SameEggGroupChance = NUD_Egg.Value,
            StatDeviation = NUD_StatDev.Value,
            AllowWonderGuard = CHK_WGuard.Checked,
            PreserveShedinjaWonderGuard = CHK_KeepShedinjaWG.Checked,
            EnsureTwoAbilities = CHK_EnsureTwoAbils.Checked,
            AbilitiesFollowEvolutions = CHK_AbilsFollowEvos.Checked,
            CustomBannedAbilities = bannedAbilities,
            SmartTMCompatPreferSameType = CHK_SmartTMType.Checked,
            SmartTMCompatLevelUpSanity = CHK_SmartTMLevelUp.Checked,
            SmartTMCompatFollowEvos = CHK_SmartTMFollowEvos.Checked,
            ClassicTMHMPercent = tmTutorConfig.ClassicTMHMPercent,
            ClassicMoveTutorPercent = tmTutorConfig.ClassicMoveTutorPercent,
            ClassicTypeTutorPercent = tmTutorConfig.ClassicTypeTutorPercent,
            SmartSameTypePercent = tmTutorConfig.SmartSameTypePercent,
            SmartNormalTypePercent = tmTutorConfig.SmartNormalTypePercent,
            SmartOtherTypePercent = tmTutorConfig.SmartOtherTypePercent,
            SmartTypeTutorSameTypePercent = tmTutorConfig.SmartTypeTutorSameTypePercent,
            SmartTypeTutorOtherTypePercent = tmTutorConfig.SmartTypeTutorOtherTypePercent,
            FollowEvoNewTypePercent = tmTutorConfig.FollowEvoNewTypePercent,
            FollowEvoOtherPercent = tmTutorConfig.FollowEvoOtherPercent,
            MoveIDsTMs = TMs,
            MoveIDsHMs = HMs,
            MoveIDsTypeTutors = tutormoves,
            MoveIDsSpecialTutors = compatTutors,
        };
        rnd.Execute();
        Main.SpeciesStat.Select(z => z.Write()).ToArray().CopyTo(files, 0);

        ReadEntry();
    }

    private void B_ModifyAll(object sender, EventArgs e)
    {
        for (int i = 1; i < CB_Species.Items.Count; i++)
        {
            CB_Species.SelectedIndex = i; // Get new Species

            if (CHK_NoEV.Checked)
            {
                for (int z = 0; z < 6; z++)
                    ev_boxes[z].Text = 0.ToString();
            }

            if (CHK_Growth.Checked)
                CB_EXPGroup.SelectedIndex = 5;
            if (CHK_EXP.Checked)
                TB_BaseExp.Text = ((float)NUD_EXP.Value * (Convert.ToUInt16(TB_BaseExp.Text) / 100f)).ToString("000");

            if (CHK_NoTutor.Checked)
            {
                // preserve HM compatibility to ensure story progression
                for (int tm = 0; tm < 100; tm++)
                    CLB_TMHM.SetItemCheckState(tm, CheckState.Unchecked);
                for (int mt = 0; mt < CLB_MoveTutors.Items.Count; mt++)
                    CLB_MoveTutors.SetItemCheckState(mt, CheckState.Unchecked);
                for (int ao = 0; ao < CLB_ORASTutors.Items.Count; ao++)
                    CLB_ORASTutors.SetItemCheckState(ao, CheckState.Unchecked);
            }

            if (CHK_FullTMCompatibility.Checked)
            {
                for (int t = 0; t < 100; t++)
                    CLB_TMHM.SetItemCheckState(t, CheckState.Checked);
            }

            if (CHK_FullHMCompatibility.Checked)
            {
                for (int h = 100; h < CLB_TMHM.Items.Count; h++)
                    CLB_TMHM.SetItemCheckState(h, CheckState.Checked);
            }

            if (CHK_FullMoveTutorCompatibility.Checked)
            {
                for (int m = 0; m < CLB_MoveTutors.Items.Count; m++)
                    CLB_MoveTutors.SetItemCheckState(m, CheckState.Checked);
                for (int ao = 0; ao < CLB_ORASTutors.Items.Count; ao++)
                    CLB_ORASTutors.SetItemCheckState(ao, CheckState.Checked);
            }

            if (CHK_QuickHatch.Checked)
                TB_HatchCycles.Text = 1.ToString();
            if (CHK_CatchRateMod.Checked)
                TB_CatchRate.Text = ((int)NUD_CatchRateMod.Value).ToString();
        }
        CB_Species.SelectedIndex = 1;
    }

    private bool dumping;

    private void B_Dump_Click(object sender, EventArgs e)
    {
        if (DialogResult.Yes != WinFormsUtil.Prompt(MessageBoxButtons.YesNo, "Dump all Personal Entries to Text File?"))
            return;
        var sfd = new SaveFileDialog { FileName = "Personal Entries.txt", Filter = "Text File|*.txt" };
        SystemSounds.Asterisk.Play();
        if (sfd.ShowDialog() != DialogResult.OK)
            return;

        dumping = true;
        List<string> lines = [];
        for (int i = 0; i < CB_Species.Items.Count; i++)
        {
            CB_Species.SelectedIndex = i; // Get new Species
            lines.Add("======");
            lines.Add($"{entry} - {CB_Species.Text} (Stage: {TB_Stage.Text})");
            lines.Add("======");
            lines.Add($"Base Stats: {TB_BaseHP.Text}.{TB_BaseATK.Text}.{TB_BaseDEF.Text}.{TB_BaseSPA.Text}.{TB_BaseSPD.Text}.{TB_BaseSPE.Text} (BST: {pkm.BST})");
            lines.Add($"EV Yield: {TB_HPEVs.Text}.{TB_ATKEVs.Text}.{TB_DEFEVs.Text}.{TB_SPAEVs.Text}.{TB_SPDEVs.Text}.{TB_SPEEVs.Text}");
            lines.Add($"Abilities: {CB_Ability1.Text} (1) | {CB_Ability2.Text} (2) | {CB_Ability3.Text} (H)");
            lines.Add(string.Format(CB_Type1.SelectedIndex != CB_Type2.SelectedIndex
                ? "Type: {0} / {1}"
                : "Type: {0}", CB_Type1.Text, CB_Type2.Text));

            lines.Add($"Item 1 (50%): {CB_HeldItem1.Text}");
            lines.Add($"Item 2 (5%): {CB_HeldItem2.Text}");
            lines.Add($"Item 3 (1%): {CB_HeldItem3.Text}");

            lines.Add($"EXP Group: {CB_EXPGroup.Text}");
            lines.Add(string.Format(CB_EggGroup1.SelectedIndex != CB_EggGroup2.SelectedIndex
                ? "Egg Group: {0} / {1}"
                : "Egg Group: {0}", CB_EggGroup1.Text, CB_EggGroup2.Text));
            lines.Add($"Hatch Cycles: {TB_HatchCycles.Text}");
            lines.Add($"Height: {TB_Height.Text} m, Weight: {TB_Weight.Text} kg, Color: {CB_Color.Text}");
            lines.Add("");
        }
        string path = sfd.FileName;
        File.WriteAllLines(path, lines, Encoding.Unicode);
    }

    private void CHK_Stats_CheckedChanged(object sender, EventArgs e)
    {
        L_StatDev.Enabled = NUD_StatDev.Enabled = CHK_Stats.Checked;
        CHK_rHP.Enabled = CHK_rATK.Enabled = CHK_rDEF.Enabled = CHK_rSPA.Enabled = CHK_rSPD.Enabled = CHK_rSPE.Enabled = CHK_Stats.Checked;
    }

    private void CHK_Ability_CheckedChanged(object sender, EventArgs e)
    {
        bool active = CHK_Ability.Checked;
        CHK_WGuard.Enabled = active;
        CHK_KeepShedinjaWG.Enabled = active;
        CHK_EnsureTwoAbils.Enabled = active;
        CHK_AbilsFollowEvos.Enabled = active;
        B_BannedAbilities.Enabled = active;
    }

    private void CHK_TMCompat_CheckedChanged(object sender, EventArgs e)
    {
        bool active = CHK_TM.Checked || CHK_HM.Checked || CHK_Tutors.Checked || (Main.Config.ORAS && CHK_ORASTutors.Checked);
        CHK_SmartTMType.Enabled = active;
        CHK_SmartTMLevelUp.Enabled = active;
        CHK_SmartTMFollowEvos.Enabled = active;
        B_TMCompatConfig.Enabled = active;
    }

    private void Form_Closing(object sender, FormClosingEventArgs e)
    {
        // Handled cleanly by EditorSession.
    }
}