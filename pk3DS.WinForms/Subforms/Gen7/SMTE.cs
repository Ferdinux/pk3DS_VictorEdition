using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Windows.Forms;

using pk3DS.Core;
using pk3DS.Core.Randomizers;
using pk3DS.Core.Structures;

namespace pk3DS.WinForms;

public partial class SMTE : Form
{
    private readonly LearnsetRandomizer learn = new(Main.Config, Main.Config.Learnsets);
    private readonly TrainerData7[] Trainers;
    private string[][] AltForms;
    private readonly int[] SpecialClasses = Main.Config.USUM ? Legal.SpecialClasses_USUM : Legal.SpecialClasses_SM;
    private readonly int[] ImportantTrainers = Main.Config.USUM ? Legal.ImportantTrainers_USUM : Legal.ImportantTrainers_SM;
    private readonly int[] Legendary = Main.Config.USUM ? Legal.Legendary_USUM : Legal.Legendary_SM;
    private readonly int[] Mythical = Main.Config.USUM ? Legal.Mythical_USUM : Legal.Mythical_SM;
    private readonly Dictionary<int, int[]> MegaDictionary;
    private int index = -1;
    private PictureBox[] pba;
    private CheckBox[] AIBits;

    //private readonly byte[][] trclass;
    private readonly byte[][] trdata;
    private readonly byte[][] trpoke;
    private readonly string[] abilitylist = Main.Config.GetText(TextName.AbilityNames);
    private readonly string[] movelist = Main.Config.GetText(TextName.MoveNames);
    private readonly string[] itemlist = Main.Config.GetText(TextName.ItemNames);
    private readonly string[] specieslist = Main.Config.GetText(TextName.SpeciesNames);
    private readonly string[] types = Main.Config.GetText(TextName.Types);
    private readonly string[] natures = Main.Config.GetText(TextName.Natures);
    private readonly string[] forms = Enumerable.Range(0, 1000).Select(i => i.ToString("000")).ToArray();
    private readonly string[] trName = Main.Config.GetText(TextName.TrainerNames);
    private readonly string[] trClass = Main.Config.GetText(TextName.TrainerClasses);
    //private readonly TextData trText = Main.Config.GetTextData(TextName.TrainerText);
    private readonly TextData TrainerNames;

    public SMTE(byte[][] trd, byte[][] trp)
    {
        //trclass = trc;
        trdata = trd;
        trpoke = trp;
        TrainerNames = new TextData(trName);
        InitializeComponent();

        mnuView.Click += ClickView;
        mnuSet.Click += ClickSet;
        mnuDelete.Click += ClickDelete;
        Trainers = new TrainerData7[trdata.Length];
        Setup();
        foreach (var pb in pba)
            pb.Click += ClickSlot;

        CB_TrainerID.SelectedIndex = 0;
        CB_Moves.SelectedIndex = 0;
        CB_HeldItemMode.SelectedIndex = 2; // Sensible (Competitive) default on fresh config
        CB_EvoMode.SelectedIndex = 0;
        MegaDictionary = GiftEditor6.GetMegaDictionary(Main.Config);

        LoadProtectedTrainers();
        loadingRandSettings = true;
        try
        {
            RandSettings.GetFormSettings(this, Tab_Rand.Controls);
        }
        finally
        {
            loadingRandSettings = false;
        }
        SyncRandomizerControlStates();
        UpdateProtectedSummaryText();
        InitQualityRulesToolTips();

        CHK_ForceHighPower.CheckedChanged += (_, _) =>
            NUD_ForceHighPower.Enabled = CHK_ForceHighPower.Enabled && CHK_ForceHighPower.Checked;
        CB_Ability.SelectedIndexChanged += OnPokemonFieldChanged;
        CB_Item.SelectedIndexChanged += OnPokemonFieldChanged;
        CHK_Shiny.CheckedChanged += OnPokemonFieldChanged;
        CB_Gender.SelectedIndexChanged += OnPokemonFieldChanged;
        CB_Move1.SelectedIndexChanged += OnPokemonFieldChanged;
        CB_Move2.SelectedIndexChanged += OnPokemonFieldChanged;
        CB_Move3.SelectedIndexChanged += OnPokemonFieldChanged;
        CB_Move4.SelectedIndexChanged += OnPokemonFieldChanged;

        origTrdata = EditorSession.CloneFiles(trdata);
        origTrpoke = EditorSession.CloneFiles(trpoke);
        origTrNames = (string[])trName.Clone();
        session = EditorSession.AttachBar(
            this,
            hasChanges: HasUnsavedChanges,
            onSave: () =>
            {
                SaveEntry();
                if (TrainerNames.Modified)
                    Main.Config.SetText(TextName.TrainerNames, TrainerNames.Lines);
            },
            onReset: ResetData,
            onDiscard: () =>
            {
                EditorSession.RestoreFiles(trdata, origTrdata);
                EditorSession.RestoreFiles(trpoke, origTrpoke);
                for (int i = 0; i < origTrNames.Length; i++)
                    TrainerNames[i] = origTrNames[i];
            },
            onBeforeClose: () => RandSettings.SetFormSettings(this, Tab_Rand.Controls),
            saveTargetDescription: "Writes updated trainer teams, items, moves, AI, and trainer names to the ROM.");
    }

    private readonly EditorSession session;
    private readonly byte[][] origTrdata;
    private readonly byte[][] origTrpoke;
    private readonly string[] origTrNames;

    private bool HasUnsavedChanges()
    {
        SaveEntry();
        return !EditorSession.FilesEqual(trdata, origTrdata)
            || !EditorSession.FilesEqual(trpoke, origTrpoke)
            || !TrainerNames.Lines.SequenceEqual(origTrNames);
    }

    private void ResetData()
    {
        EditorSession.RestoreFiles(trdata, origTrdata);
        EditorSession.RestoreFiles(trpoke, origTrpoke);
        for (int i = 0; i < origTrNames.Length; i++)
            TrainerNames[i] = origTrNames[i];
        for (int i = 1; i < trdata.Length; i++)
        {
            Trainers[i] = new TrainerData7(trdata[i], trpoke[i])
            {
                Name = origTrNames[i],
                ID = i,
            };
        }
        index = -1;
        LoadEntry();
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

        const string tipExtra = "Adds extra Pokémon (+0 to +5) by trainer tier, up to 6 max (capped at 3 in Multi-Battles and 1 in Battle Royal; skips early tutorial/no-buff fights and keeps the Ace/starter last).";
        const string tipBoss = "Extra Pokémon added to Boss trainers (Elite Four, Champion, Kahunas, Trials/Totems, Team Rainbow Rocket/Aether Bosses). Capped at 6 (3 in Multi-Battles).";
        const string tipImp = "Extra Pokémon added to Important trainers (Rivals, Admins, notable story battles). Skips early tutorial/no-buff battles.";
        const string tipReg = "Extra Pokémon added to Regular NPC trainers (capped at 6, 3 in Multi-Battles, 1 in Battle Royal).";
        const string tipWg = "Prevents trainers below this level from receiving Pokémon that currently have Wonder Guard (checks live Personal stats, including randomized abilities).";
        const string tipDiv = "Tries to avoid repeating Pokémon types within the same trainer's team. Automatically ignored when Type Theme Trainers is active for that trainer.";
        const string tipPreEvo = "Prevents evolved Pokémon from appearing below their minimum legal level-up evolution level (e.g., no Lv. 10 Charizard).";
        const string tipE4 = "Reserves the top N highest-level Pokémon of each Elite Four member first and bans those species from appearing on any other trainer.";
        const string tipEvoMode = "Unchanged: keep species stage.\nEvolve Legally: evolve each team member along its own line when its level reaches its evolution level.\nFully Evolve Own Line at Lv: evolve each team member to its final stage at or above the specified level (preserving BST).";
        const string tipTeamSlot = "Left-click: Select & edit slot.\nRight-click: View / Set (Add or Overwrite) / Delete (or Ctrl / Shift / Alt + Click).";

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

        rulesToolTip.SetToolTip(CHK_BST, "Matches randomized species to a similar Base Stat Total as the original Pokémon.");
        rulesToolTip.SetToolTip(CHK_RandomShiny, "Gives each trainer Pokémon the configured % chance to be Shiny.");
        rulesToolTip.SetToolTip(NUD_Shiny, "Percentage chance for trainer Pokémon to be Shiny.");
        rulesToolTip.SetToolTip(CHK_Level, "Multiplies every trainer Pokémon's level by the chosen factor (clamped to 1-100).");
        rulesToolTip.SetToolTip(CHK_ForceHighPower, "Replaces trainer movesets with high-powered level-up moves once a Pokémon reaches the threshold level.");
        rulesToolTip.SetToolTip(CHK_TypeTheme, "Assigns one coherent Type theme to each trainer's team.");
        rulesToolTip.SetToolTip(CHK_RandomMegaForm, "Allows trainer Pokémon to spawn directly in Mega or alternate forms when randomized.");
        rulesToolTip.SetToolTip(CHK_ReplaceMega, "Preserves Mega-capable ace slots on post-game/story trainers that originally carried a Mega Stone.");
        rulesToolTip.SetToolTip(CHK_RivalCarriesStarter, "Mirrors the player/rival starter evolutionary line on rival fights.");
        rulesToolTip.SetToolTip(CB_HeldItemMode, "Unchanged: keep vanilla held items.\nRandom (All): any random item.\nSensible (Competitive): curated battle items matching species/moves.");
        rulesToolTip.SetToolTip(CHK_UsableZCrystals, "Keeps/assigns Z-Crystals that match the Pokémon's actual damaging moves (and strips incompatible species Z-Crystals).");
        rulesToolTip.SetToolTip(CHK_ProtectTrainer, "Excludes this trainer from randomization according to the fields checked under Protect.");
        rulesToolTip.SetToolTip(B_ProtectedList, "Opens the full Protected Trainers manager and per-field protection options.");
        rulesToolTip.SetToolTip(B_ConfigProtected, "Opens the full Protected Trainers manager.");

        foreach (PictureBox pb in pba)
            rulesToolTip.SetToolTip(pb, tipTeamSlot);
    }

    private HashSet<int> protectedTrainers = [];
    private byte[] loadedTrdSnapshot, loadedTrpSnapshot;

    private string ProtectedTrainersDirectory => Path.Combine(Application.StartupPath, "ProtectedTrainers");
    private string LastProtectedPath => TrainerProtectionStore.GetDefaultPath(ProtectedTrainersDirectory, Main.Config);

    private void LoadProtectedTrainers()
    {
        protectedTrainers = TrainerProtectionStore.ReadProtectedFile(LastProtectedPath, Trainers.Length - 1);
    }

    private void SaveProtectedTrainers()
    {
        var labels = BuildTrainerLabels();
        TrainerProtectionStore.WriteProtectedFile(LastProtectedPath, protectedTrainers, labels);
        UpdateProtectedSummaryText();
    }

    private string[] BuildTrainerLabels()
    {
        var labels = new string[Trainers.Length];
        for (int i = 1; i < Trainers.Length; i++)
        {
            var tr = Trainers[i];
            string cls = tr.TrainerClass >= 0 && tr.TrainerClass < trClass.Length ? trClass[tr.TrainerClass] : $"Class {tr.TrainerClass}";
            string name = tr.Name ?? (i < trName.Length ? trName[i] : $"Trainer {i}");
            labels[i] = $"{cls} {name}".Trim();
        }
        return labels;
    }

    private List<(int Id, string DisplayName, TrainerTier Tier)> BuildTrainerList()
    {
        var list = new List<(int, string, TrainerTier)>(Trainers.Length);
        var labels = BuildTrainerLabels();
        for (int i = 1; i < Trainers.Length; i++)
            list.Add((i, labels[i], TrainerTierClassifier.GetTier(Main.Config, i)));
        return list;
    }

    private void UpdateProtectedSummaryText()
    {
        CHK_ProtectEnabled.Text = $"Protect Locked ({protectedTrainers.Count})";
        B_ProtectedList.Text = $"Protected ({protectedTrainers.Count})";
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
    private void CB_EvoMode_SelectedIndexChanged(object sender, EventArgs e) => UpdateTeamRulesEnabled();
    private void CB_HeldItemMode_SelectedIndexChanged(object sender, EventArgs e) => UpdateHeldItemControls();
    private void CHK_ProtectEnabled_CheckedChanged(object sender, EventArgs e) => UpdateProtectionControls();

    private void CHK_ProtectTrainer_CheckedChanged(object sender, EventArgs e)
    {
        if (loading || index <= 0)
            return;

        if (CHK_ProtectTrainer.Checked)
            protectedTrainers.Add(index);
        else
            protectedTrainers.Remove(index);

        SaveProtectedTrainers();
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

    private void B_ConfigProtected_Click(object sender, EventArgs e)
    {
        SaveEntry();
        using var dlg = new ProtectedTrainersForm(
            Main.Config,
            BuildTrainerList(),
            protectedTrainers,
            GetProtectionOptionsFromUI(),
            trdata,
            trpoke,
            ProtectedTrainersDirectory);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            protectedTrainers = dlg.ProtectedIds;
            ApplyProtectionOptionsToUI(dlg.ProtectionOptions);
            SaveProtectedTrainers();
            if (index > 0)
            {
                loading = true;
                CHK_ProtectTrainer.Checked = protectedTrainers.Contains(index);
                loading = false;
            }
        }
    }

    private int GetSlot(object sender)
    {
        var send = ((sender as ToolStripItem)?.Owner as ContextMenuStrip)?.SourceControl ?? sender as PictureBox;
        return Array.IndexOf(pba, send);
    }

    private int activeSlot = -1;
    private bool loadingSlot;
    private bool loadingRandSettings;
    private bool activeSlotDirty;

    private void OnPokemonFieldChanged(object sender, EventArgs e) => MarkSlotDirtyAndCommit();

    private void MarkSlotDirtyAndCommit()
    {
        if (loading || loadingSlot || updatingStats || index <= 0 || activeSlot < 0)
            return;
        activeSlotDirty = true;
        CommitActiveSlot();
    }

    private void CommitActiveSlot()
    {
        if (!activeSlotDirty || loading || loadingSlot || index <= 0 || activeSlot < 0)
            return;

        var tr = Trainers[index];
        if (activeSlot >= tr.NumPokemon || activeSlot >= tr.Pokemon.Count)
        {
            activeSlotDirty = false;
            return;
        }
        if (CB_Species.SelectedIndex <= 0)
            return;

        var updated = PrepareTP7();
        tr.Pokemon[activeSlot] = updated;
        GetQuickFiller(pba[activeSlot], updated);
        activeSlotDirty = false;
    }

    private void SelectSlot(int slot, Image highlight = null)
    {
        if (index <= 0 || slot < 0 || slot >= Trainers[index].NumPokemon || slot >= Trainers[index].Pokemon.Count)
        {
            activeSlot = -1;
            activeSlotDirty = false;
            foreach (PictureBox t in pba)
                t.BackgroundImage = null;
            loadingSlot = true;
            pkm = new TrainerPoke7();
            PopulateFieldsTP7(pkm);
            loadingSlot = false;
            return;
        }

        loadingSlot = true;
        activeSlot = slot;
        activeSlotDirty = false;
        PopulateFieldsTP7(Trainers[index].Pokemon[slot]);
        loadingSlot = false;
        GetSlotColor(slot, highlight ?? Properties.Resources.slotView);
    }

    private void ClickSlot(object sender, EventArgs e)
    {
        switch (ModifierKeys)
        {
            case Keys.Control: ClickView(sender, e); break;
            case Keys.Shift: ClickSet(sender, e); break;
            case Keys.Alt: ClickDelete(sender, e); break;
            case Keys.None:
                int slot = GetSlot(sender);
                if (index > 0 && slot >= 0 && slot < Trainers[index].NumPokemon)
                    ClickView(sender, e);
                break;
        }
    }

    private void ClickView(object sender, EventArgs e)
    {
        int slot = GetSlot(sender);
        if (index <= 0 || slot < 0 || slot >= Trainers[index].NumPokemon || slot >= Trainers[index].Pokemon.Count)
        { SystemSounds.Exclamation.Play(); return; }

        if (activeSlot != slot)
            CommitActiveSlot();

        var pk = Trainers[index].Pokemon[slot];
        if (pk.Species != 0)
            SelectSlot(slot, Properties.Resources.slotView);
        else
            SystemSounds.Exclamation.Play();
    }

    private void ClickSet(object sender, EventArgs e)
    {
        if (index <= 0)
        { SystemSounds.Exclamation.Play(); return; }

        int slot = GetSlot(sender);
        if (slot < 0)
            return;
        if (CB_Species.SelectedIndex <= 0)
        { WinFormsUtil.Alert("Can't set empty slot."); return; }

        var pk = PrepareTP7();
        var tr = Trainers[index];
        if (slot < tr.NumPokemon)
        {
            tr.Pokemon[slot] = pk;
        }
        else
        {
            tr.Pokemon.Add(pk);
            slot = tr.Pokemon.Count - 1;
            tr.NumPokemon = tr.Pokemon.Count;
            loading = true;
            NUD_NumPoke.Value = Math.Min(NUD_NumPoke.Maximum, tr.NumPokemon);
            loading = false;
        }

        activeSlot = slot;
        activeSlotDirty = false;
        GetQuickFiller(pba[slot], pk);
        GetSlotColor(slot, Properties.Resources.slotSet);
    }

    private void ClickDelete(object sender, EventArgs e)
    {
        if (index <= 0)
        { SystemSounds.Exclamation.Play(); return; }

        int slot = GetSlot(sender);
        var tr = Trainers[index];
        if (slot < 0 || slot >= tr.NumPokemon)
            return;

        tr.Pokemon.RemoveAt(slot);
        tr.NumPokemon = tr.Pokemon.Count;
        loading = true;
        NUD_NumPoke.Value = Math.Min(NUD_NumPoke.Maximum, tr.NumPokemon);
        loading = false;

        PopulateTeam(tr);
        if (tr.NumPokemon > 0)
        {
            SelectSlot(Math.Min(slot, tr.NumPokemon - 1), Properties.Resources.slotDel);
        }
        else
        {
            SelectSlot(-1);
            GetSlotColor(slot, Properties.Resources.slotDel);
        }
    }

    private void PopulateTeam(TrainerData7 tr)
    {
        for (int i = 0; i < tr.NumPokemon && i < tr.Pokemon.Count; i++)
            GetQuickFiller(pba[i], tr.Pokemon[i]);
        for (int i = Math.Min(tr.NumPokemon, tr.Pokemon.Count); i < 6; i++)
            pba[i].Image = null;
    }

    private void GetSlotColor(int slot, Image color)
    {
        foreach (PictureBox t in pba)
            t.BackgroundImage = null;

        if (slot >= 0 && slot < pba.Length)
            pba[slot].BackgroundImage = color;
    }

    private static void GetQuickFiller(PictureBox pb, TrainerPoke7 pk)
    {
        Bitmap rawImg = WinFormsUtil.GetSprite(pk.Species, pk.Form, pk.Gender, pk.Item, Main.Config, pk.Shiny);
        pb.Image = WinFormsUtil.ScaleImage(rawImg, 2);
    }

    // Top Level Functions
    private void RefreshFormAbility(object sender, EventArgs e)
    {
        if (index < 0)
            return;
        pkm.Form = CB_Forme.SelectedIndex;
        RefreshPKMSlotAbility();
        if (!loadingSlot)
            UpdateStats(null, null);
        MarkSlotDirtyAndCommit();
    }

    private void RefreshSpeciesAbility(object sender, EventArgs e)
    {
        if (index < 0)
            return;
        pkm.Species = (ushort)CB_Species.SelectedIndex;
        FormUtil.SetForms(CB_Species.SelectedIndex, CB_Forme, AltForms);
        RefreshPKMSlotAbility();
        if (!loadingSlot)
            UpdateStats(null, null);
        MarkSlotDirtyAndCommit();
    }

    private void RefreshPKMSlotAbility()
    {
        int previousAbility = CB_Ability.SelectedIndex;

        int species = CB_Species.SelectedIndex;
        int formnum = CB_Forme.SelectedIndex;
        species = Main.SpeciesStat[species].FormeIndex(species, formnum);

        CB_Ability.Items.Clear();
        CB_Ability.Items.Add("Any (1 or 2)");
        CB_Ability.Items.Add(abilitylist[Main.SpeciesStat[species].Abilities[0]] + " (1)");
        CB_Ability.Items.Add(abilitylist[Main.SpeciesStat[species].Abilities[1]] + " (2)");
        CB_Ability.Items.Add(abilitylist[Main.SpeciesStat[species].Abilities[2]] + " (H)");

        CB_Ability.SelectedIndex = previousAbility;
    }

    private static string GetEntryTitle(string str, int i) => $"{str} - {i:000}";

    private void Setup()
    {
        AltForms = forms.Select(_ => Enumerable.Range(0, 100).Select(i => i.ToString()).ToArray()).ToArray();
        CB_TrainerID.Items.Clear();
        for (int i = 0; i < trdata.Length; i++)
            CB_TrainerID.Items.Add(GetEntryTitle(trName[i] ?? "UNKNOWN", i));

        CB_Trainer_Class.Items.Clear();
        for (int i = 0; i < trClass.Length; i++)
            CB_Trainer_Class.Items.Add(GetEntryTitle(trClass[i], i));

        Trainers[0] = new TrainerData7();

        for (int i = 1; i < trdata.Length; i++)
        {
            Trainers[i] = new TrainerData7(trdata[i], trpoke[i])
            {
                Name = trName[i],
                ID = i,
            };
        }

        specieslist[0] = "---";
        abilitylist[0] = itemlist[0] = movelist[0] = "(None)";
        pba = [PB_Team1, PB_Team2, PB_Team3, PB_Team4, PB_Team5, PB_Team6];
        AIBits = [CHK_AI0, CHK_AI1, CHK_AI2, CHK_AI3, CHK_AI4, CHK_AI5, CHK_AI6, CHK_AI7];

        CB_Species.Items.Clear();
        CB_Species.Items.AddRange(specieslist);

        CB_Move1.Items.Clear();
        CB_Move2.Items.Clear();
        CB_Move3.Items.Clear();
        CB_Move4.Items.Clear();
        foreach (string s in movelist)
        {
            CB_Move1.Items.Add(s);
            CB_Move2.Items.Add(s);
            CB_Move3.Items.Add(s);
            CB_Move4.Items.Add(s);
        }

        CB_HPType.DataSource = types.Skip(1).Take(16).ToArray();
        CB_HPType.SelectedIndex = 0;

        CB_Nature.Items.Clear();
        CB_Nature.Items.AddRange(natures.Take(25).ToArray());

        CB_Item.Items.Clear();
        CB_Item.Items.AddRange(itemlist);

        CB_Gender.Items.Clear();
        CB_Gender.Items.Add("- / Genderless/Random");
        CB_Gender.Items.Add("♂ / Male");
        CB_Gender.Items.Add("♀ / Female");

        CB_Forme.Items.Add("");

        CB_Species.SelectedIndex = 0;
        CB_Item_1.Items.Clear();
        CB_Item_2.Items.Clear();
        CB_Item_3.Items.Clear();
        CB_Item_4.Items.Clear();
        foreach (string s in itemlist)
        {
            CB_Item_1.Items.Add(s);
            CB_Item_2.Items.Add(s);
            CB_Item_3.Items.Add(s);
            CB_Item_4.Items.Add(s);
        }

        CB_Money.Items.Clear();
        for (int i = 0; i < 256; i++)
        { CB_Money.Items.Add(i.ToString()); }

        CB_TrainerID.SelectedIndex = 0;
        index = 0;
        pkm = new TrainerPoke7();
        PopulateFieldsTP7(pkm);
    }

    private void ChangeTrainerIndex(object sender, EventArgs e)
    {
        SaveEntry();
        LoadEntry();
        if (TC_trdata.SelectedIndex == TC_trdata.TabCount - 1) // last
            TC_trdata.SelectedIndex = 0;
    }

    private void SaveEntry()
    {
        if (index <= 0)
            return;
        CommitActiveSlot();
        var tr = Trainers[index];
        PrepareTR7(tr);
        SaveData(tr, index);
        TrainerNames[index] = TB_TrainerName.Text;

        if (loadedTrdSnapshot != null && loadedTrpSnapshot != null &&
            (!trdata[index].AsSpan().SequenceEqual(loadedTrdSnapshot) || !trpoke[index].AsSpan().SequenceEqual(loadedTrpSnapshot)))
        {
            if (protectedTrainers.Add(index))
            {
                SaveProtectedTrainers();
                loading = true;
                CHK_ProtectTrainer.Checked = true;
                loading = false;
            }
        }
    }

    private void SaveData(TrainerData7 tr, int i)
    {
        tr.Write(out byte[] trd, out byte[] trp);
        trdata[i] = trd;
        trpoke[i] = trp;
    }

    private void LoadEntry()
    {
        index = CB_TrainerID.SelectedIndex;
        var tr = Trainers[index];

        loading = true;
        TB_TrainerName.Text = TrainerNames[index];

        PopulateFieldsTD7(tr);
        CHK_ProtectTrainer.Checked = index > 0 && protectedTrainers.Contains(index);
        loading = false;

        if (index > 0)
        {
            tr.Write(out byte[] snapD, out byte[] snapP);
            loadedTrdSnapshot = (byte[])snapD.Clone();
            loadedTrpSnapshot = (byte[])snapP.Clone();
            SelectSlot(tr.NumPokemon > 0 ? 0 : -1);
        }
        else
        {
            loadedTrdSnapshot = null;
            loadedTrpSnapshot = null;
            SelectSlot(-1);
        }
    }

    private bool loading;
    private TrainerPoke7 pkm;

    private void PopulateFieldsTP7(TrainerPoke7 pk)
    {
        pkm = pk.Clone();

        int spec = pkm.Species, form = pkm.Form;

        CB_Species.SelectedIndex = Math.Clamp(spec, 0, Math.Max(0, CB_Species.Items.Count - 1));
        if (CB_Forme.Items.Count > 0)
            CB_Forme.SelectedIndex = form % CB_Forme.Items.Count;
        if (CB_Ability.Items.Count > 0)
            CB_Ability.SelectedIndex = Math.Clamp(pkm.Ability, 0, CB_Ability.Items.Count - 1);
        CB_Item.SelectedIndex = Math.Clamp(pkm.Item, 0, Math.Max(0, CB_Item.Items.Count - 1));
        CHK_Shiny.Checked = pkm.Shiny;
        CB_Gender.SelectedIndex = Math.Clamp(pkm.Gender, 0, Math.Max(0, CB_Gender.Items.Count - 1));

        CB_Move1.SelectedIndex = Math.Clamp(pkm.Move1, 0, Math.Max(0, CB_Move1.Items.Count - 1));
        CB_Move2.SelectedIndex = Math.Clamp(pkm.Move2, 0, Math.Max(0, CB_Move2.Items.Count - 1));
        CB_Move3.SelectedIndex = Math.Clamp(pkm.Move3, 0, Math.Max(0, CB_Move3.Items.Count - 1));
        CB_Move4.SelectedIndex = Math.Clamp(pkm.Move4, 0, Math.Max(0, CB_Move4.Items.Count - 1));

        updatingStats = true;
        CB_Nature.SelectedIndex = Math.Clamp(pkm.Nature, 0, Math.Max(0, CB_Nature.Items.Count - 1));
        NUD_Level.Value = Math.Clamp(pkm.Level, NUD_Level.Minimum, NUD_Level.Maximum);

        TB_HPIV.Text = pkm.IV_HP.ToString();
        TB_ATKIV.Text = pkm.IV_ATK.ToString();
        TB_DEFIV.Text = pkm.IV_DEF.ToString();
        TB_SPAIV.Text = pkm.IV_SPA.ToString();
        TB_SPEIV.Text = pkm.IV_SPE.ToString();
        TB_SPDIV.Text = pkm.IV_SPD.ToString();

        TB_HPEV.Text = pkm.EV_HP.ToString();
        TB_ATKEV.Text = pkm.EV_ATK.ToString();
        TB_DEFEV.Text = pkm.EV_DEF.ToString();
        TB_SPAEV.Text = pkm.EV_SPA.ToString();
        TB_SPEEV.Text = pkm.EV_SPE.ToString();
        TB_SPDEV.Text = pkm.EV_SPD.ToString();
        updatingStats = false;
        UpdateStats(null, null);
    }

    private TrainerPoke7 PrepareTP7()
    {
        var pk = pkm.Clone();
        pk.Species = CB_Species.SelectedIndex;
        pk.Form = CB_Forme.SelectedIndex;
        pk.Level = (byte)NUD_Level.Value;
        pk.Ability = CB_Ability.SelectedIndex;
        pk.Item = CB_Item.SelectedIndex;
        pk.Shiny = CHK_Shiny.Checked;
        pk.Nature = CB_Nature.SelectedIndex;
        pk.Gender = CB_Gender.SelectedIndex;

        pk.Move1 = CB_Move1.SelectedIndex;
        pk.Move2 = CB_Move2.SelectedIndex;
        pk.Move3 = CB_Move3.SelectedIndex;
        pk.Move4 = CB_Move4.SelectedIndex;

        pk.IV_HP = WinFormsUtil.ToInt32(TB_HPIV);
        pk.IV_ATK = WinFormsUtil.ToInt32(TB_ATKIV);
        pk.IV_DEF = WinFormsUtil.ToInt32(TB_DEFIV);
        pk.IV_SPA = WinFormsUtil.ToInt32(TB_SPAIV);
        pk.IV_SPE = WinFormsUtil.ToInt32(TB_SPEIV);
        pk.IV_SPD = WinFormsUtil.ToInt32(TB_SPDIV);

        pk.EV_HP = WinFormsUtil.ToInt32(TB_HPEV);
        pk.EV_ATK = WinFormsUtil.ToInt32(TB_ATKEV);
        pk.EV_DEF = WinFormsUtil.ToInt32(TB_DEFEV);
        pk.EV_SPA = WinFormsUtil.ToInt32(TB_SPAEV);
        pk.EV_SPE = WinFormsUtil.ToInt32(TB_SPEEV);
        pk.EV_SPD = WinFormsUtil.ToInt32(TB_SPDEV);

        return pk;
    }

    private void PopulateFieldsTD7(TrainerData7 tr)
    {
        // Load Trainer Data
        CB_Trainer_Class.SelectedIndex = tr.TrainerClass;
        NUD_NumPoke.Value = tr.NumPokemon;
        CB_Item_1.SelectedIndex = tr.Item1;
        CB_Item_2.SelectedIndex = tr.Item2;
        CB_Item_3.SelectedIndex = tr.Item3;
        CB_Item_4.SelectedIndex = tr.Item4;
        CB_Money.SelectedIndex = tr.Money;
        CB_Mode.SelectedIndex = (int)tr.Mode;
        LoadAIBits((uint)tr.AI);
        CHK_Flag.Checked = tr.Flag;
        PopulateTeam(tr);
    }

    private void PrepareTR7(TrainerData7 tr)
    {
        tr.TrainerClass = (byte)CB_Trainer_Class.SelectedIndex;
        tr.NumPokemon = (byte)NUD_NumPoke.Value;
        tr.Item1 = CB_Item_1.SelectedIndex;
        tr.Item2 = CB_Item_2.SelectedIndex;
        tr.Item3 = CB_Item_3.SelectedIndex;
        tr.Item4 = CB_Item_4.SelectedIndex;
        tr.Money = CB_Money.SelectedIndex;
        tr.Mode = (BattleMode)CB_Mode.SelectedIndex;
        tr.AI = (int)SaveAIBits();
        tr.Flag = CHK_Flag.Checked;
    }

    private void LoadAIBits(uint val)
    {
        for (int i = 0; i < AIBits.Length; i++)
            AIBits[i].Checked = ((val >> i) & 1) == 1;
    }

    private uint SaveAIBits()
    {
        uint val = 0;
        for (int i = 0; i < AIBits.Length; i++)
            val |= AIBits[i].Checked ? 1u << i : 0;
        return val;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
    }

    // Dumping
    private void DumpTxt(object sender, EventArgs e)
    {
        var sfd = new SaveFileDialog { FileName = "Trainers.txt" };
        if (sfd.ShowDialog() != DialogResult.OK)
            return;
        var sb = new StringBuilder();
        foreach (var Trainer in Trainers)
            sb.Append(GetTrainerString(Trainer));
        File.WriteAllText(sfd.FileName, sb.ToString());
    }

    private string GetTrainerString(TrainerData7 tr)
    {
        var sb = new StringBuilder();
        sb.AppendLine("======");
        sb.Append(tr.ID).Append(" - ").Append(trClass[tr.TrainerClass]).Append(' ').AppendLine(tr.Name);
        sb.AppendLine("======");
        sb.Append("Pokemon: ").Append(tr.NumPokemon).AppendLine();
        for (int i = 0; i < tr.NumPokemon; i++)
        {
            if (tr.Pokemon[i].Shiny)
                sb.Append("Shiny ");
            sb.Append(specieslist[tr.Pokemon[i].Species]);
            sb.Append(" (Lv. ").Append(tr.Pokemon[i].Level).Append(") ");
            if (tr.Pokemon[i].Item > 0)
                sb.Append('@').Append(itemlist[tr.Pokemon[i].Item]);

            if (tr.Pokemon[i].Nature != 0)
                sb.Append(" (Nature: ").Append(natures[tr.Pokemon[i].Nature]).Append(')');

            sb.Append(" (Moves: ").AppendJoin("/", tr.Pokemon[i].Moves.Select(m => m == 0 ? "(None)" : movelist[m])).Append(')');
            sb.Append(" IVs: ").AppendJoin("/", tr.Pokemon[i].IVs);
            sb.Append(" EVs: ").AppendJoin("/", tr.Pokemon[i].EVs);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private void UpdateNumPokemon(object sender, EventArgs e)
    {
        if (index < 0)
            return;
        Trainers[index].NumPokemon = (int)NUD_NumPoke.Value;
    }

    private void UpdateTrainerName(object sender, EventArgs e)
    {
        if (loading)
            return;
        string str = TB_TrainerName.Text;
        CB_TrainerID.Items[index] = GetEntryTitle(str, index);
    }

    private static bool updatingStats;

    private void UpdateStats(object sender, EventArgs e)
    {
        if (updatingStats)
            return;

        int species = CB_Species.SelectedIndex;
        if (species < 0 || species >= Main.SpeciesStat.Length)
            return;

        var tb_iv = new[] { TB_HPIV, TB_ATKIV, TB_DEFIV, TB_SPEIV, TB_SPAIV, TB_SPDIV };
        var tb_ev = new[] { TB_HPEV, TB_ATKEV, TB_DEFEV, TB_SPEEV, TB_SPAEV, TB_SPDEV };
        for (int i = 0; i < 6; i++)
        {
            updatingStats = true;
            if (WinFormsUtil.ToInt32(tb_iv[i]) > 31)
                tb_iv[i].Text = "31";
            if (WinFormsUtil.ToInt32(tb_ev[i]) > 255)
                tb_ev[i].Text = "255";
            updatingStats = false;
        }

        int forme = Math.Max(0, CB_Forme.SelectedIndex);
        species = Main.SpeciesStat[species].FormeIndex(species, forme);
        var p = Main.SpeciesStat[species];
        int level = (int)NUD_Level.Value;
        int Nature = Math.Max(0, CB_Nature.SelectedIndex);

        ushort[] Stats = new ushort[6];
        Stats[0] = (ushort)(p.HP == 1 ? 1 : ((Util.ToInt32(TB_HPIV.Text) + (2 * p.HP) + (Util.ToInt32(TB_HPEV.Text) / 4) + 100) * level / 100) + 10);
        Stats[1] = (ushort)(((Util.ToInt32(TB_ATKIV.Text) + (2 * p.ATK) + (Util.ToInt32(TB_ATKEV.Text) / 4)) * level / 100) + 5);
        Stats[2] = (ushort)(((Util.ToInt32(TB_DEFIV.Text) + (2 * p.DEF) + (Util.ToInt32(TB_DEFEV.Text) / 4)) * level / 100) + 5);
        Stats[4] = (ushort)(((Util.ToInt32(TB_SPAIV.Text) + (2 * p.SPA) + (Util.ToInt32(TB_SPAEV.Text) / 4)) * level / 100) + 5);
        Stats[5] = (ushort)(((Util.ToInt32(TB_SPDIV.Text) + (2 * p.SPD) + (Util.ToInt32(TB_SPDEV.Text) / 4)) * level / 100) + 5);
        Stats[3] = (ushort)(((Util.ToInt32(TB_SPEIV.Text) + (2 * p.SPE) + (Util.ToInt32(TB_SPEEV.Text) / 4)) * level / 100) + 5);

        // Account for nature
        int incr = (Nature / 5) + 1;
        int decr = (Nature % 5) + 1;
        if (incr != decr)
        {
            Stats[incr] *= 11;
            Stats[incr] /= 10;
            Stats[decr] *= 9;
            Stats[decr] /= 10;
        }

        Stat_HP.Text = Stats[0].ToString();
        Stat_ATK.Text = Stats[1].ToString();
        Stat_DEF.Text = Stats[2].ToString();
        Stat_SPA.Text = Stats[4].ToString();
        Stat_SPD.Text = Stats[5].ToString();
        Stat_SPE.Text = Stats[3].ToString();

        TB_IVTotal.Text = tb_iv.Sum(WinFormsUtil.ToInt32).ToString();
        TB_EVTotal.Text = tb_ev.Sum(WinFormsUtil.ToInt32).ToString();

        // Recolor the Stat Labels based on boosted stats.
        {
            incr--;
            decr--;
            Label[] labarray = [Label_ATK, Label_DEF, Label_SPE, Label_SPA, Label_SPD];
            // Reset Label Colors
            foreach (Label label in labarray)
                label.ResetForeColor();

            // Set Colored StatLabels only if Nature isn't Neutral
            if (incr != decr)
            {
                labarray[incr].ForeColor = Color.Red;
                labarray[decr].ForeColor = Color.Blue;
            }
        }
        var ivs = tb_iv.Select(tb => WinFormsUtil.ToInt32(tb) & 1).ToArray();
        updatingStats = true;
        CB_HPType.SelectedIndex = 15 * (ivs[0] + (2 * ivs[1]) + (4 * ivs[2]) + (8 * ivs[3]) + (16 * ivs[4]) + (32 * ivs[5])) / 63;
        updatingStats = false;
        MarkSlotDirtyAndCommit();
    }

    private void UpdateHPType(object sender, EventArgs e)
    {
        if (updatingStats)
            return;
        var tb_iv = new[] { TB_HPIV, TB_ATKIV, TB_DEFIV, TB_SPAIV, TB_SPDIV, TB_SPEIV };
        int[] newIVs = SetHPIVs(CB_HPType.SelectedIndex, tb_iv.Select(WinFormsUtil.ToInt32).ToArray());
        updatingStats = true;
        TB_HPIV.Text = newIVs[0].ToString();
        TB_ATKIV.Text = newIVs[1].ToString();
        TB_DEFIV.Text = newIVs[2].ToString();
        TB_SPAIV.Text = newIVs[3].ToString();
        TB_SPDIV.Text = newIVs[4].ToString();
        TB_SPEIV.Text = newIVs[5].ToString();
        updatingStats = false;
        UpdateStats(null, null);
    }

    public static int[] SetHPIVs(int type, int[] ivs)
    {
        for (int i = 0; i < 6; i++)
            ivs[i] = (ivs[i] & 0x1E) + hpivs[type, i];
        return ivs;
    }

    private static readonly int[,] hpivs = {
        { 1, 1, 0, 0, 0, 0 }, // Fighting
        { 0, 0, 0, 0, 0, 1 }, // Flying
        { 1, 1, 0, 0, 0, 1 }, // Poison
        { 1, 1, 1, 0, 0, 1 }, // Ground
        { 1, 1, 0, 1, 0, 0 }, // Rock
        { 1, 0, 0, 1, 0, 1 }, // Bug
        { 1, 0, 1, 1, 0, 1 }, // Ghost
        { 1, 1, 1, 1, 0, 1 }, // Steel
        { 1, 0, 1, 0, 1, 0 }, // Fire
        { 1, 0, 0, 0, 1, 1 }, // Water
        { 1, 0, 1, 0, 1, 1 }, // Grass
        { 1, 1, 1, 0, 1, 1 }, // Electric
        { 1, 0, 1, 1, 1, 0 }, // Psychic
        { 1, 0, 0, 1, 1, 1 }, // Ice
        { 1, 0, 1, 1, 1, 1 }, // Dragon
        { 1, 1, 1, 1, 1, 1 }, // Dark
    };

    private static readonly int[] usualBan = [165, 621, 464];

    private void B_Randomize_Click(object sender, EventArgs e)
    {
        ExecuteRandomization(showAlerts: false);
    }

    internal void ExecuteRandomization(bool showAlerts = false)
    {
        int prevIndex = index;
        SaveEntry();
        RandSettings.SetFormSettings(this, Tab_Rand.Controls);

        CB_TrainerID.SelectedIndex = 0;
        var rnd = new SpeciesRandomizer(Main.Config)
        {
            G1 = CHK_G1.Checked,
            G2 = CHK_G2.Checked,
            G3 = CHK_G3.Checked,
            G4 = CHK_G4.Checked,
            G5 = CHK_G5.Checked,
            G6 = CHK_G6.Checked,
            G7 = CHK_G7.Checked,

            E = CHK_E.Checked,
            L = CHK_L.Checked,
            Shedinja = true,
            rBST = CHK_BST.Checked,
        };
        rnd.Initialize();

        // add Legendary/Mythical to final evolutions if checked (fresh list per randomization)
        int[] finalEvo = Legal.FinalEvolutions_7;
        if (CHK_L.Checked) finalEvo = [.. finalEvo, .. Legendary];
        if (CHK_E.Checked) finalEvo = [.. finalEvo, .. Mythical];
        var finalEvoSet = new HashSet<int>(finalEvo);

        var banned = new List<int>(usualBan.Concat(Legal.Z_Moves)); // Struggle, Hyperspace Fury, Dark Void
        if (CHK_NoFixedDamage.Checked)
            banned.AddRange(MoveRandomizer.FixedDamageMoves);
        var move = new MoveRandomizer(Main.Config)
        {
            BannedMoves = banned,
            rSTABCount = (int)NUD_STAB.Value,
            rDMG = CHK_Damage.Checked,
            rDMGCount = (int)NUD_Damage.Value,
            rSTAB = CHK_STAB.Checked,
        };

        var protectionOpts = GetProtectionOptionsFromUI();
        var teamRules = new TrainerTeamRulesOptions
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
        var heldItemOpts = new TrainerHeldItemOptions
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
            RandomUsableZCrystals = CHK_UsableZCrystals.Checked,
        };

        var evoValidator = new TrainerEvolutionValidator(Main.Config);
        var speciesSelector = new TrainerSpeciesSelector(Main.Config, rnd.GetAllowedSpecies(), evoValidator);
        var e4Indices = TrainerTierClassifier.GetEliteFourIndices(Main.Config);
        var e4ReservedSpecies = new HashSet<int>();

        RivalStarterHandler rivalHandler = CHK_RivalCarriesStarter.Checked ? new RivalStarterHandler(Main.Config, Main.RomFSPath) : null;
        var starterFamiliesBannedFromE4 = new HashSet<int>();
        if (rivalHandler != null)
        {
            foreach (var (sp, _) in rivalHandler.Starters)
            {
                if (sp > 0)
                    starterFamiliesBannedFromE4.Add(sp);
            }
        }

        // Process Elite Four trainers first when reserving E4 exclusive species.
        var processingOrder = new List<int>(Trainers.Length);
        if (teamRules.EliteFourUniqueCount > 0)
        {
            for (int i = 0; i < Trainers.Length; i++)
            {
                if (e4Indices.Contains(i))
                    processingOrder.Add(i);
            }
            for (int i = 0; i < Trainers.Length; i++)
            {
                if (!e4Indices.Contains(i))
                    processingOrder.Add(i);
            }
        }
        else
        {
            for (int i = 0; i < Trainers.Length; i++)
                processingOrder.Add(i);
        }

        foreach (int i in processingOrder)
        {
            var tr = Trainers[i];
            if (tr.Pokemon.Count == 0)
                continue;

            bool isLocked = protectionOpts.Enabled && protectedTrainers.Contains(i);
            if (isLocked && protectionOpts.IsFullyProtected)
                continue;

            bool canSpecies = !isLocked || !protectionOpts.ProtectSpecies;
            bool canMoves = !isLocked || !protectionOpts.ProtectMoves;
            bool canItems = !isLocked || !protectionOpts.ProtectItems;
            bool canLevels = !isLocked || !protectionOpts.ProtectLevels;
            bool canTeamSize = !isLocked || !protectionOpts.ProtectTeamSize;
            bool canOther = !isLocked || !protectionOpts.ProtectOther;

            TrainerTier tier = TrainerTierClassifier.GetTier(Main.Config, i);
            bool noBuff = TrainerTierClassifier.IsNoBuffTrainer(Main.Config, i);
            bool isRoyal = TrainerTierClassifier.IsGen7RoyalTrainer(Main.Config, i);
            int teamCap = isRoyal ? 1 : (TrainerTierClassifier.IsMultiBattleTrainer(Main.Config, i) ? 3 : 6);

            int originalTeamLen = tr.Pokemon.Count;
            int origStarterSlot = originalTeamLen > 0
                ? (i is 12 or 13 or 14 or 76 or 77 or 78 or 217 or 218 or 219 ? 0 : originalTeamLen - 1)
                : 0;
            bool originalStarterHadMega = originalTeamLen > 0 && CHK_ReplaceMega.Checked && RivalStarterHandler.IsMegaStone(tr.Pokemon[origStarterSlot].Item);

            // Trainer Properties
            if (canOther && CHK_RandomClass.Checked)
            {
                if (CHK_IgnoreSpecialClass.Checked && !SpecialClasses.Contains(tr.TrainerClass))
                {
                    int randClass() => (int)(Util.Random32() % CB_Trainer_Class.Items.Count);
                    int rv; do { rv = randClass(); }
                    while (SpecialClasses.Contains(rv));
                    tr.TrainerClass = (byte)rv;
                }
                else if (!CHK_IgnoreSpecialClass.Checked)
                {
                    int randClass() => (int)(Util.Random32() % CB_Trainer_Class.Items.Count);
                    int rv; do { rv = randClass(); }
                    while (rv == 082); // Lusamine 2 can crash multi battles, skip
                    tr.TrainerClass = (byte)rv;
                }
            }

            if (canOther && CHK_MaxAI.Checked)
                tr.AI |= (int)(TrainerAI.Basic | TrainerAI.Strong | TrainerAI.Expert | TrainerAI.PokeChange);

            // Pick one type theme per trainer across all 18 types (including Fairy)
            bool typerand = CHK_TypeTheme.Checked;
            int Type = typerand ? (int)(Util.Random32() % types.Length) : -1;

            if (canTeamSize)
            {
                var avgBST = (int)tr.Pokemon.Average(pk => Main.SpeciesStat[pk.Species].BST);
                int lowest = 100;
                int highest = 1;
                bool duplicateHighest = false;
                foreach (var pk in tr.Pokemon)
                {
                    if (pk.Level == highest) duplicateHighest = true;
                    if (pk.Level < lowest) lowest = pk.Level;
                    if (pk.Level > highest) { highest = pk.Level; duplicateHighest = false; }
                }
                int upperBound = duplicateHighest ? highest : Math.Max(lowest, highest - 1);
                int avgLevel = (int)tr.Pokemon.Average(pk => pk.Level);
                int avgSpec = FindClosestBaseSpeciesByBST(avgBST);

                // Independent +0..+5 team size increase
                int addCount = noBuff ? 0 : teamRules.GetAdditionalCount(tier);
                for (int a = 0; a < addCount && tr.Pokemon.Count < teamCap; a++)
                {
                    int insertIdx = Math.Max(0, tr.Pokemon.Count - 1);
                    int newLvl = Util.Rand.Next(lowest, Math.Max(lowest, upperBound) + 1);
                    int sp = CHK_RandomPKM.Checked
                        ? speciesSelector.PickSpecies(
                            avgSpec, newLvl, CHK_BST.Checked, Type,
                            false,
                            finalEvoSet, teamRules.NoPrematureEvolutions,
                            teamRules.NoEarlyWonderGuard && newLvl < teamRules.EarlyWonderGuardMaxLevel,
                            null, null, null, Util.Rand)
                        : avgSpec;
                    tr.Pokemon.Insert(insertIdx, new TrainerPoke7
                    {
                        Species = sp,
                        Level = newLvl,
                    });
                }
                tr.NumPokemon = tr.Pokemon.Count;

                int effectiveMin = Math.Min((int)NUD_RMin.Value, teamCap);
                if (tr.NumPokemon < effectiveMin)
                {
                    for (int p = tr.NumPokemon; p < effectiveMin; p++)
                    {
                        int insertIdx = Math.Max(0, tr.Pokemon.Count - 1);
                        tr.Pokemon.Insert(insertIdx, new TrainerPoke7
                        {
                            Species = rnd.GetRandomSpecies(avgSpec),
                            Level = avgLevel,
                        });
                    }
                    tr.NumPokemon = tr.Pokemon.Count;
                }
                if (tr.NumPokemon > NUD_RMax.Value)
                {
                    tr.Pokemon.RemoveRange((int)NUD_RMax.Value, (int)(tr.NumPokemon - NUD_RMax.Value));
                    tr.NumPokemon = (int)NUD_RMax.Value;
                }

                // force 1 pkm to keep forced Battle Royal fair
                if (isRoyal)
                {
                    if (tr.Pokemon.Count > 1)
                        tr.Pokemon.RemoveRange(1, tr.Pokemon.Count - 1);
                    tr.NumPokemon = 1;
                }
            }

            bool isE4 = e4Indices.Contains(i);
            bool reserveE4 = isE4 && teamRules.EliteFourUniqueCount > 0;
            var slotOrder = Enumerable.Range(0, tr.Pokemon.Count).ToList();
            if (reserveE4)
                slotOrder = slotOrder.OrderByDescending(idx => tr.Pokemon[idx].Level).ThenByDescending(idx => idx).ToList();

            var e4UniqueSlots = reserveE4
                ? new HashSet<int>(slotOrder.Take(teamRules.EliteFourUniqueCount))
                : [];

            var alreadyPlaced = new HashSet<int>();
            var usedTypes = new HashSet<int>();

            // PKM Properties
            foreach (int slotIdx in slotOrder)
            {
                var pk = tr.Pokemon[slotIdx];
                if (canLevels && CHK_Level.Checked)
                    pk.Level = Randomizer.GetModifiedLevel(pk.Level, NUD_LevelBoost.Value);

                bool preserveMegaStone = CHK_ReplaceMega.Checked && MegaDictionary.Values.Any(z => z.Contains(pk.Item));

                if (canSpecies && CHK_RandomPKM.Checked)
                {
                    if (preserveMegaStone)
                    {
                        int[] mega = GetRandomMega(out int species);
                        pk.Species = species;
                        if (canItems)
                            pk.Item = mega[Util.Rand.Next(0, mega.Length)];
                        pk.Form = 0; // allow it to Mega Evolve naturally
                    }
                    else
                    {
                        bool isE4UniqueSlot = e4UniqueSlots.Contains(slotIdx);
                        var bannedSpecies = new HashSet<int>(e4ReservedSpecies);
                        if (isE4UniqueSlot)
                        {
                            foreach (int s in starterFamiliesBannedFromE4)
                                bannedSpecies.Add(s);
                        }

                        bool blockWG = teamRules.NoEarlyWonderGuard && pk.Level < teamRules.EarlyWonderGuardMaxLevel;
                        HashSet<int> avoidDup = teamRules.AvoidDuplicates ? alreadyPlaced : null;
                        HashSet<int> bannedTypes = (!typerand && teamRules.DiverseTypes) ? usedTypes : null;

                        pk.Species = speciesSelector.PickSpecies(
                            pk.Species,
                            pk.Level,
                            CHK_BST.Checked,
                            Type,
                            false,
                            finalEvoSet,
                            teamRules.NoPrematureEvolutions,
                            blockWG,
                            bannedSpecies,
                            avoidDup,
                            bannedTypes,
                            Util.Rand);

                        pk.Form = Randomizer.GetRandomForme(pk.Species, CHK_RandomMegaForm.Checked, true, Main.SpeciesStat);
                        if (canItems && RivalStarterHandler.IsMegaStone(pk.Item) && !RivalStarterHandler.DoesSpeciesMatchMegaStone(pk.Species, pk.Item))
                            pk.Item = 0;
                        if (canItems && !heldItemOpts.RandomUsableZCrystals
                            && SensibleHeldItemPicker.IsSpeciesSpecificZCrystal(pk.Item)
                            && !SensibleHeldItemPicker.DoesSpeciesMatchSpecificZCrystal(pk.Species, pk.Form, pk.Item))
                            pk.Item = 0;
                    }

                    if (canOther)
                    {
                        pk.Gender = 0; // random
                        pk.Nature = (int)(Util.Random32() % CB_Nature.Items.Count); // random
                    }
                }

                bool evolvedLine = false;
                if (canSpecies && !preserveMegaStone && teamRules.EvolutionMode != TrainerEvolutionMode.Unchanged)
                {
                    var (evoSpecies, evoForm) = evoValidator.EvolveTeamPokemon(
                        pk.Species, pk.Form, pk.Level, teamRules.EvolutionMode, teamRules.ForceFullyEvolvedLevel, Util.Rand);
                    if (evoSpecies != pk.Species || evoForm != pk.Form)
                    {
                        pk.Species = evoSpecies;
                        pk.Form = evoForm;
                        evolvedLine = true;
                        if (canItems && RivalStarterHandler.IsMegaStone(pk.Item) && !RivalStarterHandler.DoesSpeciesMatchMegaStone(pk.Species, pk.Item))
                            pk.Item = 0;
                        if (canItems && !heldItemOpts.RandomUsableZCrystals
                            && SensibleHeldItemPicker.IsSpeciesSpecificZCrystal(pk.Item)
                            && !SensibleHeldItemPicker.DoesSpeciesMatchSpecificZCrystal(pk.Species, pk.Form, pk.Item))
                            pk.Item = 0;
                    }
                }

                if (teamRules.AvoidDuplicates)
                    alreadyPlaced.Add(pk.Species);

                if (!typerand && teamRules.DiverseTypes && pk.Species > 0 && pk.Species < Main.SpeciesStat.Length)
                {
                    var spTypes = Main.SpeciesStat[pk.Species].Types;
                    usedTypes.Add(spTypes[0]);
                    usedTypes.Add(spTypes[1]);
                }

                if (e4UniqueSlots.Contains(slotIdx))
                    e4ReservedSpecies.Add(pk.Species);

                if (canOther && CHK_RandomShiny.Checked)
                    pk.Shiny = Util.Rand.Next(0, 100 + 1) < NUD_Shiny.Value;
                if (canOther && CHK_RandomAbilities.Checked)
                    pk.Ability = (int)Util.Random32() % 4;
                if (canOther && CHK_MaxDiffPKM.Checked)
                    pk.IVs = [31, 31, 31, 31, 31, 31];

                if (canMoves)
                {
                    pk.Moves = CB_Moves.SelectedIndex switch
                    {
                        // Random
                        1 => move.GetRandomMoveset(pk.Species, 4),
                        // Current LevelUp
                        2 => learn.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4),
                        // Metronome
                        3 => [118, 0, 0, 0],
                        // Otherwise
                        _ => (evolvedLine && pk.Moves.Any(m => m != 0))
                            ? learn.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4)
                            : pk.Moves,
                    };

                    // high-power attacks
                    if (CHK_ForceHighPower.Checked && pk.Level >= NUD_ForceHighPower.Value)
                        pk.Moves = learn.GetHighPoweredMoves(pk.Species, pk.Form, 4);

                    // sanitize moves
                    if (CB_Moves.SelectedIndex > 1) // learn source
                    {
                        var moves = pk.Moves;
                        if (move.SanitizeMovesetForBannedMoves(moves, pk.Species))
                            pk.Moves = moves;
                    }
                }
            }

            if (rivalHandler != null && canSpecies)
            {
                rivalHandler.ApplyToGen7Trainer(
                    i,
                    tr,
                    originalTeamLen,
                    originalStarterHadMega,
                    move,
                    learn,
                    canMoves ? CB_Moves.SelectedIndex : 0,
                    canMoves && CHK_ForceHighPower.Checked,
                    (int)NUD_ForceHighPower.Value,
                    canItems);
            }

            // Apply Usable Z-Crystals and Held Items AFTER moves and rival starter are finalized.
            if (canItems)
            {
                if (heldItemOpts.RandomUsableZCrystals)
                {
                    foreach (var pk in tr.Pokemon)
                    {
                        bool needsUsableZ = SensibleHeldItemPicker.IsGenericZCrystal(pk.Item)
                            || (SensibleHeldItemPicker.IsSpeciesSpecificZCrystal(pk.Item)
                                && !SensibleHeldItemPicker.DoesSpeciesMatchSpecificZCrystal(pk.Species, pk.Form, pk.Item));
                        if (needsUsableZ)
                        {
                            int[] effMoves = pk.Moves.Any(m => m != 0)
                                ? pk.Moves
                                : learn.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4);
                            ushort zCrystal = SensibleHeldItemPicker.PickUsableZCrystal(Main.Config, effMoves, Util.Rand);
                            if (zCrystal > 0)
                                pk.Item = zCrystal;
                            else if (SensibleHeldItemPicker.IsSpeciesSpecificZCrystal(pk.Item)
                                && !SensibleHeldItemPicker.DoesSpeciesMatchSpecificZCrystal(pk.Species, pk.Form, pk.Item))
                                pk.Item = 0;
                        }
                    }
                }

                if (heldItemOpts.Mode != TrainerHeldItemMode.Unchanged && heldItemOpts.AppliesToTier(tier) && !noBuff)
                {
                    int highestIdx = -1;
                    if (heldItemOpts.HighestLevelOnly && tr.Pokemon.Count > 0)
                    {
                        int maxLvl = -1;
                        for (int idx = 0; idx < tr.Pokemon.Count; idx++)
                        {
                            if (tr.Pokemon[idx].Level >= maxLvl)
                            {
                                maxLvl = tr.Pokemon[idx].Level;
                                highestIdx = idx;
                            }
                        }
                    }

                    for (int p = 0; p < tr.Pokemon.Count; p++)
                    {
                        var pk = tr.Pokemon[p];
                        bool hasCompatibleZ = SensibleHeldItemPicker.IsGenericZCrystal(pk.Item)
                            || SensibleHeldItemPicker.DoesSpeciesMatchSpecificZCrystal(pk.Species, pk.Form, pk.Item);
                        if (hasCompatibleZ || RivalStarterHandler.DoesSpeciesMatchMegaStone(pk.Species, pk.Item))
                            continue;
                        if (heldItemOpts.HighestLevelOnly && p != highestIdx)
                            continue;

                        int[] effMoves = pk.Moves.Any(m => m != 0)
                            ? pk.Moves
                            : learn.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4);
                        pk.Item = SensibleHeldItemPicker.PickHeldItem(
                            Main.Config, evoValidator, pk.Species, pk.Form, pk.Level, pk.Ability, effMoves, heldItemOpts, Util.Rand);
                    }
                }
            }

            SaveData(tr, i);
        }
        int restoreIndex = prevIndex > 0 && prevIndex < CB_TrainerID.Items.Count ? prevIndex : 1;
        CB_TrainerID.SelectedIndex = restoreIndex;
        if (showAlerts)
            WinFormsUtil.Alert("Randomized all Trainers according to specification!", "Press the Dump to .TXT button to view the new Trainer information!");
    }

    private static int FindClosestBaseSpeciesByBST(int targetBST)
    {
        int maxSpecies = Math.Min(Main.Config.MaxSpeciesID, Main.SpeciesStat.Length - 1);
        int bestSpecies = 1;
        int bestDiff = int.MaxValue;
        for (int s = 1; s <= maxSpecies; s++)
        {
            int diff = Math.Abs(targetBST - Main.SpeciesStat[s].BST);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                bestSpecies = s;
            }
        }
        return bestSpecies;
    }

    private void B_HighAttack_Click(object sender, EventArgs e)
    {
        pkm.Species = CB_Species.SelectedIndex;
        pkm.Level = (int)NUD_Level.Value;
        pkm.Form = CB_Forme.SelectedIndex;
        var moves = learn.GetHighPoweredMoves(pkm.Species, pkm.Form, 4);
        SetMoves(moves);
    }

    private void B_CurrentAttack_Click(object sender, EventArgs e)
    {
        pkm.Species = CB_Species.SelectedIndex;
        pkm.Level = (int)NUD_Level.Value;
        pkm.Form = CB_Forme.SelectedIndex;
        var moves = learn.GetCurrentMoves(pkm.Species, pkm.Form, pkm.Level, 4);
        SetMoves(moves);
    }

    private void B_Clear_Click(object sender, EventArgs e) => SetMoves(new int[4]);

    private void SetMoves(IList<int> moves)
    {
        var mcb = new[] { CB_Move1, CB_Move2, CB_Move3, CB_Move4 };
        bool prevLoadingSlot = loadingSlot;
        loadingSlot = true;
        for (int i = 0; i < mcb.Length; i++)
            mcb[i].SelectedIndex = moves != null && i < moves.Count ? Math.Clamp(moves[i], 0, Math.Max(0, mcb[i].Items.Count - 1)) : 0;
        loadingSlot = prevLoadingSlot;
        MarkSlotDirtyAndCommit();
    }

    private void SyncRandomizerControlStates()
    {
        foreach (CheckBox c in new[] { CHK_G1, CHK_G2, CHK_G3, CHK_G4, CHK_G5, CHK_G6, CHK_G7, CHK_L, CHK_E, CHK_BST })
            c.Enabled = CHK_RandomPKM.Checked;
        UpdateMoveControlStates();
        CHK_IgnoreSpecialClass.Enabled = CHK_RandomClass.Checked;
        NUD_Shiny.Enabled = CHK_RandomShiny.Checked;
        NUD_LevelBoost.Enabled = CHK_Level.Checked;
        UpdateTeamRulesEnabled();
        UpdateHeldItemControls();
        UpdateProtectionControls();
    }

    private void UpdateMoveControlStates()
    {
        int mode = CB_Moves.SelectedIndex;
        CHK_Damage.Enabled = CHK_STAB.Enabled = mode == 1;
        NUD_Damage.Enabled = mode == 1 && CHK_Damage.Checked;
        NUD_STAB.Enabled = mode == 1 && CHK_STAB.Checked;

        bool hasLearnMoves = mode is 1 or 2;
        CHK_ForceHighPower.Enabled = hasLearnMoves;
        NUD_ForceHighPower.Enabled = hasLearnMoves && CHK_ForceHighPower.Checked;
        CHK_NoFixedDamage.Enabled = hasLearnMoves;
    }

    // Randomization UI
    private void CB_Moves_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (!loadingRandSettings)
        {
            CHK_Damage.Checked = CHK_STAB.Checked = CB_Moves.SelectedIndex == 1;
            CHK_ForceHighPower.Checked = CHK_NoFixedDamage.Checked = CB_Moves.SelectedIndex is 1 or 2;
        }
        UpdateMoveControlStates();
    }

    private void CHK_Damage_CheckedChanged(object sender, EventArgs e)
    {
        NUD_Damage.Enabled = CHK_Damage.Enabled && CHK_Damage.Checked;
    }

    private void CHK_STAB_CheckedChanged(object sender, EventArgs e)
    {
        NUD_STAB.Enabled = CHK_STAB.Enabled && CHK_STAB.Checked;
    }

    private void CHK_RandomPKM_CheckedChanged(object sender, EventArgs e)
    {
        if (loadingRandSettings)
            return;

        foreach (CheckBox c in new[] { CHK_G1, CHK_G2, CHK_G3, CHK_G4, CHK_G5, CHK_G6, CHK_G7, CHK_L, CHK_E, CHK_BST })
        {
            c.Enabled = CHK_RandomPKM.Checked;
            c.Checked = CHK_RandomPKM.Checked;
        }
        UpdateTeamRulesEnabled();
    }

    private void CHK_RandomClass_CheckedChanged(object sender, EventArgs e)
    {
        CHK_IgnoreSpecialClass.Enabled = CHK_RandomClass.Checked;
        if (!loadingRandSettings && !CHK_RandomClass.Checked)
            CHK_IgnoreSpecialClass.Checked = false;
    }

    private void CHK_RandomShiny_CheckedChanged(object sender, EventArgs e)
    {
        NUD_Shiny.Enabled = CHK_RandomShiny.Checked;
    }

    private void CHK_Level_CheckedChanged(object sender, EventArgs e)
    {
        NUD_LevelBoost.Enabled = CHK_Level.Checked;
    }

    private int[] GetRandomMega(out int species)
    {
        int rnd = Util.Rand.Next(0, MegaDictionary.Count);
        species = MegaDictionary.Keys.ElementAt(rnd);
        return MegaDictionary.Values.ElementAt(rnd);
    }
}