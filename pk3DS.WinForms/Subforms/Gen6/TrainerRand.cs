using pk3DS.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public partial class TrainerRand : Form
{
    private readonly Func<int> getProtectedCount;
    private readonly Func<TrainerProtectionOptions, TrainerProtectionOptions> configureProtectedCallback;

    public TrainerRand(
        Func<int> getProtectedCount = null,
        Func<TrainerProtectionOptions, TrainerProtectionOptions> configureProtectedCallback = null)
    {
        this.getProtectedCount = getProtectedCount;
        this.configureProtectedCallback = configureProtectedCallback;

        InitializeComponent();
        CB_Moves.SelectedIndex = 1;
        CB_HeldItemMode.SelectedIndex = 2; // Sensible (Competitive) default on fresh config
        CB_EvoMode.SelectedIndex = 0;
        var trClassnorep = new List<string>();
        trClassnorep.AddRange(trClass.Where(tclass => !trClassnorep.Contains(tclass) && !tclass.StartsWith("[~")));
        trClassnorep.Sort();
        RandSettings.GetFormSettings(this, Controls);
        UpdateProtectedSummaryText();
        UpdateTeamRulesEnabled();
        UpdateHeldItemControls();
        UpdateProtectionControls();
        InitQualityRulesToolTips();
    }

    private ToolTip rulesToolTip;

    private void InitQualityRulesToolTips()
    {
        rulesToolTip = new ToolTip
        {
            AutoPopDelay = 12000,
            InitialDelay = 300,
            ReshowDelay = 150,
            ShowAlways = true,
        };
        Disposed += (_, _) => rulesToolTip.Dispose();

        const string tipExtra = "Adds extra Pokémon (+0 to +5) by trainer tier, up to 6 max (capped at 3 in Multi-Battles; skips early tutorial/no-buff fights and keeps the Ace/starter last).";
        const string tipBoss = "Extra Pokémon added to Boss trainers (Gym Leaders, Elite Four, Champion, Evil Team Bosses). Capped at 6 (3 in Multi-Battles).";
        const string tipImp = "Extra Pokémon added to Important trainers (Rivals, Evil Team Admins, notable story battles). Skips early tutorial/no-buff battles.";
        const string tipReg = "Extra Pokémon added to Regular NPC trainers (capped at 6, or 3 in Multi-Battles).";
        const string tipWg = "Prevents trainers below this level from receiving Pokémon that currently have Wonder Guard (checks live Personal stats, including randomized abilities).";
        const string tipDiv = "Tries to avoid repeating Pokémon types within the same trainer's team. Automatically ignored when Type Theme Trainers is active for that trainer.";
        const string tipPreEvo = "Prevents evolved Pokémon from appearing below their minimum legal level-up evolution level (e.g., no Lv. 10 Charizard).";
        const string tipE4 = "Reserves the top N highest-level Pokémon of each Elite Four member first and bans those species from appearing on any other trainer.";
        const string tipEvoMode = "Unchanged: keep species stage.\nEvolve Legally: evolve each team member along its own line when its level reaches its evolution level.\nFully Evolve Own Line at Lv: evolve each team member to its final stage at or above the specified level (preserving BST).";

        rulesToolTip.SetToolTip(L_AddPKM, tipExtra);
        rulesToolTip.SetToolTip(L_AddBoss, tipBoss);
        rulesToolTip.SetToolTip(NUD_AddBoss, tipBoss);
        rulesToolTip.SetToolTip(L_AddImp, tipImp);
        rulesToolTip.SetToolTip(NUD_AddImportant, tipImp);
        rulesToolTip.SetToolTip(L_AddReg, tipReg);
        rulesToolTip.SetToolTip(NUD_AddRegular, tipReg);
        rulesToolTip.SetToolTip(CHK_NoEarlyWG, tipWg);
        rulesToolTip.SetToolTip(NUD_EarlyWGLevel, tipWg);
        rulesToolTip.SetToolTip(CHK_DiverseTypes, tipDiv);
        rulesToolTip.SetToolTip(CHK_NoPrematureEvos, tipPreEvo);
        rulesToolTip.SetToolTip(L_E4Unique, tipE4);
        rulesToolTip.SetToolTip(NUD_E4Unique, tipE4);
        rulesToolTip.SetToolTip(L_EvoMode, tipEvoMode);
        rulesToolTip.SetToolTip(CB_EvoMode, tipEvoMode);
        rulesToolTip.SetToolTip(NUD_ForceFullyEvolved, tipEvoMode);
    }

    //private readonly string[] trName = Main.Config.GetText(TextName.TrainerNames);
    private readonly string[] trClass = Main.Config.GetText(TextName.TrainerClasses);
    //private readonly List<string> trClassnorep;
    private static readonly int[] Legendary = Legal.Legendary_6;
    private static readonly int[] Mythical = Legal.Mythical_6;

    private void B_Close_Click(object sender, EventArgs e)
    {
        Close();
    }

    private void B_Save_Click(object sender, EventArgs e)
    {
        if (WinFormsUtil.Prompt(MessageBoxButtons.YesNo, "Randomize all? Cannot undo.", "Double check Randomization settings before continuing.") != DialogResult.Yes)
            return;

        RSTE.rPKM = CHK_RandomPKM.Checked;
        RSTE.rSmart = CHK_BST.Checked;
        RSTE.rLevel = CHK_Level.Checked;
        RSTE.rLevelMultiplier = NUD_Level.Value;
        RSTE.rNoFixedDamage = CHK_NoFixedDamage.Checked;

        RSTE.rMove = CB_Moves.SelectedIndex == 1;
        RSTE.rNoMove = CB_Moves.SelectedIndex == 2;
        RSTE.rMetronome = CB_Moves.SelectedIndex == 3;
        if (RSTE.rMove)
        {
            RSTE.rDMG = CHK_Damage.Checked;
            if (RSTE.rDMG)
                RSTE.rDMGCount = (int)NUD_Damage.Value;
            RSTE.rSTAB = CHK_STAB.Checked;
            if (RSTE.rSTAB)
                RSTE.rSTABCount = (int)NUD_STAB.Value;
        }
        RSTE.rItem = CB_HeldItemMode.SelectedIndex > 0;
        RSTE.rHeldItemOptions = new TrainerHeldItemOptions
        {
            Mode = CB_HeldItemMode.SelectedIndex switch
            {
                1 => TrainerHeldItemMode.RandomAll,
                2 => TrainerHeldItemMode.Sensible,
                _ => TrainerHeldItemMode.Unchanged,
            },
            ForBosses = CHK_ItemsBoss.Checked,
            ForImportant = CHK_ItemsImportant.Checked,
            ForRegular = CHK_ItemsRegular.Checked,
            ConsumablesOnly = CHK_ItemsConsumable.Checked,
            HighestLevelOnly = CHK_ItemsHighestOnly.Checked,
        };
        RSTE.rTeamRules = new TrainerTeamRulesOptions
        {
            AdditionalBossPokemon = (int)NUD_AddBoss.Value,
            AdditionalImportantPokemon = (int)NUD_AddImportant.Value,
            AdditionalRegularPokemon = (int)NUD_AddRegular.Value,
            NoEarlyWonderGuard = CHK_NoEarlyWG.Checked,
            EarlyWonderGuardMaxLevel = (int)NUD_EarlyWGLevel.Value,
            AvoidDuplicates = CHK_AvoidDuplicates.Checked,
            DiverseTypes = CHK_DiverseTypes.Checked,
            EliteFourUniqueCount = (int)NUD_E4Unique.Value,
            NoPrematureEvolutions = CHK_NoPrematureEvos.Checked,
            EvolutionMode = CB_EvoMode.SelectedIndex switch
            {
                1 => TrainerEvolutionMode.EvolveLegally,
                2 => TrainerEvolutionMode.FullyEvolveOwnLineAtLevel,
                _ => TrainerEvolutionMode.Unchanged,
            },
            ForceFullyEvolvedLevel = (int)NUD_ForceFullyEvolved.Value,
        };
        RSTE.rProtectionOptions = GetProtectionOptionsFromUI();
        RSTE.rAbility = CHK_RandomAbilities.Checked;
        RSTE.rDiffIV = CHK_MaxDiffPKM.Checked;

        RSTE.rClass = CHK_RandomClass.Checked;
        if (RSTE.rClass)
        {
            RSTE.rIgnoreClass = CHK_IgnoreSpecialClass.Checked
                ? Main.Config.ORAS
                    ? Legal.SpecialClasses_ORAS
                    : Legal.SpecialClasses_XY
                : [];
            RSTE.rOnlySingles = CHK_OnlySingles.Checked;
        }
        RSTE.rGift = CHK_RandomGift.Checked;
        RSTE.rGiftPercent = NUD_GiftPercent.Value;
        RSTE.rDiffAI = CHK_MaxDiffAI.Checked;
        RSTE.rTypeTheme = CHK_TypeTheme.Checked;
        RSTE.rTypeGymTrainers = CHK_GymTrainers.Checked;
        RSTE.rGymE4Only = CHK_GymE4Only.Checked;
        RSTE.rMinPKM = NUD_RMin.Value;
        RSTE.rMaxPKM = NUD_RMax.Value;
        RSTE.rRandomMegas = CHK_RandomMegaForm.Checked;
        RSTE.rRivalCarriesStarter = CHK_RivalCarriesStarter.Checked;
        RSTE.rForceHighPower = CHK_ForceHighPower.Checked;
        RSTE.rForceHighPowerLevel = NUD_ForceHighPower.Value;

        if (CHK_StoryMEvos.Checked)
        {
            RSTE.rEnsureMEvo = Main.Config.ORAS
                ? [178, 235, 557, 583, 687, 698, 699, 700, 701, 713, 906, 907, 908, 909, 910, 911, 912, 913, 942, 944, 946,
                ]
                : [188, 263, 276, 277, 519, 520, 521, 526, 599, 600, 601];
        }
        else
        {
            RSTE.rEnsureMEvo = [];
        }

        RSTE.rThemedClasses = new bool[trClass.Length];
        RSTE.rSpeciesRand = new SpeciesRandomizer(Main.Config)
        {
            G1 = CHK_G1.Checked,
            G2 = CHK_G2.Checked,
            G3 = CHK_G3.Checked,
            G4 = CHK_G4.Checked,
            G5 = CHK_G5.Checked,
            G6 = CHK_G6.Checked,

            L = CHK_L.Checked,
            E = CHK_E.Checked,
            Shedinja = true,

            rBST = CHK_BST.Checked,
            rEXP = false,
        };
        RSTE.rSpeciesRand.Initialize();

        // add Legendary/Mythical to final evolutions if checked (fresh list per randomization)
        RSTE.rFinalEvo = Legal.FinalEvolutions_6;
        if (CHK_L.Checked) RSTE.rFinalEvo = [.. RSTE.rFinalEvo, .. Legendary];
        if (CHK_E.Checked) RSTE.rFinalEvo = [.. RSTE.rFinalEvo, .. Mythical];

        RSTE.rDoRand = true;
        RandSettings.SetFormSettings(this, Controls);
        Close();
    }

    private void CHK_RandomPKM_CheckedChanged(object sender, EventArgs e)
    {
        GB_Tweak.Enabled =
            CHK_G1.Checked = CHK_G2.Checked = CHK_G3.Checked =
                CHK_G4.Checked = CHK_G5.Checked = CHK_G6.Checked =
                    CHK_L.Checked = CHK_E.Checked = CHK_StoryMEvos.Checked =
                        CHK_RandomPKM.Checked;

        CHK_TypeTheme.Checked = CHK_GymTrainers.Checked = CHK_GymE4Only.Checked =
            CHK_BST.Checked = CHK_RandomMegaForm.Checked = false; // Off by default
        CB_EvoMode.SelectedIndex = 0;
        UpdateTeamRulesEnabled();
    }

    private TrainerProtectionOptions GetProtectionOptionsFromUI() => new()
    {
        Enabled = CHK_ProtectEnabled.Checked,
        ProtectSpecies = CHK_ProtSpecies.Checked,
        ProtectMoves = CHK_ProtMoves.Checked,
        ProtectItems = CHK_ProtItems.Checked,
        ProtectLevels = CHK_ProtLevels.Checked,
        ProtectTeamSize = CHK_ProtTeamSize.Checked,
        ProtectOther = CHK_ProtOther.Checked,
    };

    private void ApplyProtectionOptionsToUI(TrainerProtectionOptions opts)
    {
        CHK_ProtectEnabled.Checked = opts.Enabled;
        CHK_ProtSpecies.Checked = opts.ProtectSpecies;
        CHK_ProtMoves.Checked = opts.ProtectMoves;
        CHK_ProtItems.Checked = opts.ProtectItems;
        CHK_ProtLevels.Checked = opts.ProtectLevels;
        CHK_ProtTeamSize.Checked = opts.ProtectTeamSize;
        CHK_ProtOther.Checked = opts.ProtectOther;
        UpdateProtectionControls();
    }

    private void UpdateProtectedSummaryText()
    {
        int count = getProtectedCount?.Invoke() ?? 0;
        CHK_ProtectEnabled.Text = $"Protect Locked Trainers ({count})";
    }

    private void UpdateTeamRulesEnabled()
    {
        bool pkmRand = CHK_RandomPKM.Checked;
        CHK_NoEarlyWG.Enabled = pkmRand;
        NUD_EarlyWGLevel.Enabled = pkmRand && CHK_NoEarlyWG.Checked;
        CHK_AvoidDuplicates.Enabled = pkmRand;
        CHK_DiverseTypes.Enabled = pkmRand;
        CHK_NoPrematureEvos.Enabled = pkmRand;
        NUD_E4Unique.Enabled = pkmRand;
        NUD_ForceFullyEvolved.Enabled = CB_EvoMode.SelectedIndex == 2;
    }

    private void CB_EvoMode_SelectedIndexChanged(object sender, EventArgs e) => UpdateTeamRulesEnabled();

    private void UpdateHeldItemControls()
    {
        bool active = CB_HeldItemMode.SelectedIndex > 0;
        CHK_ItemsBoss.Enabled = active;
        CHK_ItemsImportant.Enabled = active;
        CHK_ItemsRegular.Enabled = active;
        CHK_ItemsConsumable.Enabled = active;
        CHK_ItemsHighestOnly.Enabled = active;
    }

    private void UpdateProtectionControls()
    {
        bool active = CHK_ProtectEnabled.Checked;
        CHK_ProtSpecies.Enabled = active;
        CHK_ProtMoves.Enabled = active;
        CHK_ProtItems.Enabled = active;
        CHK_ProtLevels.Enabled = active;
        CHK_ProtTeamSize.Enabled = active;
        CHK_ProtOther.Enabled = active;
    }

    private void CHK_NoEarlyWG_CheckedChanged(object sender, EventArgs e) => UpdateTeamRulesEnabled();

    private void CB_HeldItemMode_SelectedIndexChanged(object sender, EventArgs e) => UpdateHeldItemControls();

    private void CHK_ProtectEnabled_CheckedChanged(object sender, EventArgs e) => UpdateProtectionControls();

    private void B_ConfigProtected_Click(object sender, EventArgs e)
    {
        if (configureProtectedCallback == null)
            return;

        var updated = configureProtectedCallback(GetProtectionOptionsFromUI());
        if (updated != null)
            ApplyProtectionOptionsToUI(updated);
        UpdateProtectedSummaryText();
    }

    private void CHK_Level_CheckedChanged(object sender, EventArgs e)
    {
        NUD_Level.Enabled = CHK_Level.Checked;
    }

    private void ChangeLevelPercent(object sender, EventArgs e)
    {
        CHK_Level.Checked = NUD_Level.Value != 0;
    }

    private void CHK_RandomGift_CheckedChanged(object sender, EventArgs e)
    {
        NUD_GiftPercent.Enabled = CHK_RandomGift.Checked;
        NUD_GiftPercent.Value = Convert.ToDecimal(CHK_RandomGift.Checked) * 15;
    }

    private void ChangeGiftPercent(object sender, EventArgs e)
    {
        CHK_RandomGift.Checked = NUD_GiftPercent.Value != 0;
    }

    private void CHK_TypeTheme_CheckedChanged(object sender, EventArgs e)
    {
        CHK_GymTrainers.Enabled = CHK_GymTrainers.Checked = CHK_GymE4Only.Enabled = CHK_TypeTheme.Checked;
        if (!CHK_TypeTheme.Checked)
            CHK_GymTrainers.Checked = CHK_GymE4Only.Checked = false;
    }

    private void CHK_RandomClass_CheckedChanged(object sender, EventArgs e)
    {
        CHK_IgnoreSpecialClass.Enabled = CHK_IgnoreSpecialClass.Checked =
            CHK_OnlySingles.Enabled = CHK_OnlySingles.Checked = CHK_RandomClass.Checked;
    }

    private void ChangeMoveRandomization(object sender, EventArgs e)
    {
        CHK_Damage.Checked = CHK_STAB.Checked =
            CHK_Damage.Enabled = CHK_STAB.Enabled =
                NUD_Damage.Enabled = NUD_STAB.Enabled = CB_Moves.SelectedIndex == 1;

        CHK_ForceHighPower.Enabled = CHK_ForceHighPower.Checked = NUD_ForceHighPower.Enabled =
            CHK_NoFixedDamage.Enabled = CHK_NoFixedDamage.Checked = CB_Moves.SelectedIndex is 1 or 2;
    }
}