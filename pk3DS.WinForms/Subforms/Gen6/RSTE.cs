using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Windows.Forms;

using pk3DS.Core;
using pk3DS.Core.Randomizers;
using pk3DS.Core.Structures;

namespace pk3DS.WinForms;

public partial class RSTE : Form
{
    private readonly LearnsetRandomizer learn = new(Main.Config, Main.Config.Learnsets);

    public RSTE(byte[][] trd, byte[][] trp)
    {
        trdata = trd;
        trpoke = trp;
        Array.Resize(ref specieslist, Main.Config.MaxSpeciesID + 1);
        MegaDictionary = GiftEditor6.GetMegaDictionary(Main.Config);
        rModelRestricted = Main.Config.ORAS ? Legal.Model_AO : Legal.Model_XY;
        rFinalEvo = Legal.FinalEvolutions_6;

        InitializeComponent();

        AltForms = Main.Config.Personal.GetFormList(Main.Config.GetText(TextName.SpeciesNames), Main.Config.MaxSpeciesID);
        LoadProtectedTrainers();
        Setup();

        // Set fresh defaults, then load RandSettings (with migration from legacy TrainerRand section if needed)
        CB_Moves.SelectedIndex = 1;
        CB_HeldItemMode.SelectedIndex = 2; // Sensible (Competitive)
        CB_EvoMode.SelectedIndex = 0;

        LoadRandomizerSettings();
        UpdateProtectedSummaryText();
        InitToolTips();

        origTrdata = EditorSession.CloneFiles(trdata);
        origTrpoke = EditorSession.CloneFiles(trpoke);
        session = EditorSession.AttachBar(
            this,
            hasChanges: HasUnsavedChanges,
            onSave: WriteFile,
            onReset: ResetData,
            onDiscard: () =>
            {
                EditorSession.RestoreFiles(trdata, origTrdata);
                EditorSession.RestoreFiles(trpoke, origTrpoke);
            },
            onBeforeClose: () => RandSettings.SetFormSettings(this, Tab_Rand.Controls),
            saveTargetDescription: "Writes updated trainer teams, items, moves, AI, and rewards to the ROM.");
    }

    private readonly EditorSession session;
    private readonly byte[][] origTrdata;
    private readonly byte[][] origTrpoke;

    private bool HasUnsavedChanges()
    {
        WriteFile();
        return !EditorSession.FilesEqual(trdata, origTrdata) || !EditorSession.FilesEqual(trpoke, origTrpoke);
    }

    private void ResetData()
    {
        EditorSession.RestoreFiles(trdata, origTrdata);
        EditorSession.RestoreFiles(trpoke, origTrpoke);
        index = -1;
        ReadFile();
    }

    private ToolTip rulesToolTip;

    private void InitToolTips()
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
        rulesToolTip.SetToolTip(CHK_Level, "Multiplies every trainer Pokémon's level by the chosen factor (clamped to 1-100).");
        rulesToolTip.SetToolTip(CHK_ForceHighPower, "Replaces trainer movesets with high-powered level-up moves once a Pokémon reaches the threshold level.");
        rulesToolTip.SetToolTip(CHK_OnlySingles, "Restricts Trainer Class randomization to Single Battles only.");
        rulesToolTip.SetToolTip(CHK_TypeTheme, "Assigns one coherent Type theme to each trainer's team.");
        rulesToolTip.SetToolTip(CHK_GymTrainers, "Applies the Gym Leader's type theme to trainers inside each Gym.");
        rulesToolTip.SetToolTip(CHK_GymE4Only, "Restricts Type theming to Gym Leaders, Elite Four, and Champion only.");
        rulesToolTip.SetToolTip(CHK_RandomMegaForm, "Allows trainer Pokémon to spawn directly in Mega or alternate forms when randomized.");
        rulesToolTip.SetToolTip(CHK_StoryMEvos, "Guarantees story/post-game key trainers retain a Mega-capable ace with its matching Mega Stone.");
        rulesToolTip.SetToolTip(CHK_RandomGift, "Gives trainers the configured % chance to award a random after-battle Prize item.");
        rulesToolTip.SetToolTip(NUD_GiftPercent, "Percentage chance for trainers to award a random Prize item after battle.");
        rulesToolTip.SetToolTip(CHK_RivalCarriesStarter, "Mirrors the player/rival starter evolutionary line on rival fights.");
        rulesToolTip.SetToolTip(CB_HeldItemMode, "Unchanged: keep vanilla held items.\nRandom (All): any random item.\nSensible (Competitive): curated battle items matching species/moves.");
        rulesToolTip.SetToolTip(checkBox_Moves, "Enables custom per-Pokémon movesets on this trainer; otherwise Pokémon use default level-up moves.");
        rulesToolTip.SetToolTip(checkBox_Item, "Enables held items on this trainer's Pokémon.");
        rulesToolTip.SetToolTip(checkBox_Healer, "Trainer heals the player's party after battle.");
        rulesToolTip.SetToolTip(CHK_ProtectTrainer, "Excludes this trainer from randomization according to the fields checked under Protect.");
        rulesToolTip.SetToolTip(B_ProtectedList, "Opens the full Protected Trainers manager and per-field protection options.");
        rulesToolTip.SetToolTip(B_ConfigProtected, "Opens the full Protected Trainers manager.");

        foreach (PictureBox pb in pba)
            rulesToolTip.SetToolTip(pb, tipTeamSlot);
    }

    private void LoadRandomizerSettings()
    {
        loadingRandSettings = true;
        try
        {
            if (RandSettings.HasSection(Name))
            {
                RandSettings.GetFormSettings(this, Tab_Rand.Controls);
            }
            else if (RandSettings.HasSection("TrainerRand"))
            {
                RandSettings.GetFormSettings("TrainerRand", Tab_Rand.Controls);
                string rawLevel = RandSettings.GetRawSetting("TrainerRand", "NUD_Level");
                if (decimal.TryParse(rawLevel, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal lvlMult))
                    NUD_LevelBoost.Value = Math.Clamp(lvlMult, NUD_LevelBoost.Minimum, NUD_LevelBoost.Maximum);
                string rawMaxAi = RandSettings.GetRawSetting("TrainerRand", "CHK_MaxDiffAI");
                if (bool.TryParse(rawMaxAi, out bool maxAi))
                    CHK_MaxAI.Checked = maxAi;
            }
        }
        finally
        {
            loadingRandSettings = false;
        }

        SyncRandomizerControlStates();
    }

    private void SyncRandomizerControlStates()
    {
        UpdateRandomPkmControlsEnabled();
        NUD_LevelBoost.Enabled = CHK_Level.Checked;
        UpdateMoveControlStates();
        UpdateTrainerClassControlsEnabled();
        UpdateTypeThemeControlsEnabled();
        NUD_GiftPercent.Enabled = CHK_RandomGift.Checked;
        UpdateTeamRulesEnabled();
        UpdateHeldItemControls();
        UpdateProtectionControls();
    }

    private HashSet<int> protectedTrainers = [];
    private byte[] loadedTrdSnapshot, loadedTrpSnapshot;

    private string ProtectedTrainersDirectory => Path.Combine(Application.StartupPath, "ProtectedTrainers");
    private string LastProtectedPath => TrainerProtectionStore.GetDefaultPath(ProtectedTrainersDirectory, Main.Config);

    private void LoadProtectedTrainers()
    {
        protectedTrainers = TrainerProtectionStore.ReadProtectedFile(LastProtectedPath, trdata.Length - 1);
    }

    private void SaveProtectedTrainers()
    {
        var labels = BuildTrainerLabels();
        TrainerProtectionStore.WriteProtectedFile(LastProtectedPath, protectedTrainers, labels);
        UpdateProtectedSummaryText();
    }

    private string[] BuildTrainerLabels()
    {
        var labels = new string[trdata.Length];
        for (int i = 1; i < trdata.Length; i++)
        {
            var td = new TrainerData6(trdata[i], trpoke[i], Main.Config.ORAS);
            string cls = td.Class >= 0 && td.Class < trClass.Length ? trClass[td.Class] : $"Class {td.Class}";
            string name = i < trName.Length ? (trName[i] ?? $"Trainer {i}") : $"Trainer {i}";
            labels[i] = $"{cls} {name}".Trim();
        }
        return labels;
    }

    private List<(int Id, string DisplayName, TrainerTier Tier)> BuildTrainerList()
    {
        var list = new List<(int, string, TrainerTier)>(trdata.Length);
        var labels = BuildTrainerLabels();
        for (int i = 1; i < trdata.Length; i++)
            list.Add((i, labels[i], TrainerTierClassifier.GetTier(Main.Config, i)));
        return list;
    }

    private void UpdateProtectedSummaryText()
    {
        if (CHK_ProtectEnabled != null)
            CHK_ProtectEnabled.Text = $"Protect Locked ({protectedTrainers.Count})";
        if (B_ProtectedList != null)
            B_ProtectedList.Text = $"Protected ({protectedTrainers.Count})";
    }

    private void CHK_ProtectTrainer_CheckedChanged(object sender, EventArgs e)
    {
        if (loading || start || index <= 0)
            return;

        if (CHK_ProtectTrainer.Checked)
            protectedTrainers.Add(index);
        else
            protectedTrainers.Remove(index);

        SaveProtectedTrainers();
    }

    private void B_ProtectedList_Click(object sender, EventArgs e)
    {
        WriteFile();
        OpenProtectedTrainersDialog(GetProtectionOptionsFromUI());
    }

    private TrainerProtectionOptions OpenProtectedTrainersDialog(TrainerProtectionOptions currentOpts)
    {
        using var dlg = new ProtectedTrainersForm(
            Main.Config,
            BuildTrainerList(),
            protectedTrainers,
            currentOpts ?? GetProtectionOptionsFromUI(),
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
                bool prevLoading = loading;
                loading = true;
                CHK_ProtectTrainer.Checked = protectedTrainers.Contains(index);
                loading = prevLoading;
            }
        }
        return GetProtectionOptionsFromUI();
    }

    private readonly string[][] AltForms;
    internal static uint Rand() => Util.Random32();
    private bool start = true;
    private bool loading = true;
    private bool loadingSlot;
    private bool loadingRandSettings;
    private bool activeSlotDirty;
    private int index = -1;
    private int activeSlot = -1;

    private PictureBox[] pba;

    #region Global Variables
    private readonly byte[][] trdata;
    private readonly byte[][] trpoke;
    private readonly string[] abilitylist = Main.Config.GetText(TextName.AbilityNames);
    private readonly string[] movelist = Main.Config.GetText(TextName.MoveNames);
    private readonly string[] itemlist = Main.Config.GetText(TextName.ItemNames);
    private readonly string[] specieslist = Main.Config.GetText(TextName.SpeciesNames);
    private readonly string[] types = Main.Config.GetText(TextName.Types);
    private string[] trName = Main.Config.GetText(TextName.TrainerNames);
    private readonly string[] trClass = Main.Config.GetText(TextName.TrainerClasses);
    private static readonly int[] Legendary = Legal.Legendary_6;
    private static readonly int[] Mythical = Legal.Mythical_6;
    #endregion

    private void OnPokemonFieldChanged(object sender, EventArgs e) => MarkSlotDirtyAndCommit();

    private void MarkSlotDirtyAndCommit()
    {
        if (start || loading || loadingSlot || index <= 0 || activeSlot < 0)
            return;
        activeSlotDirty = true;
        CommitActiveSlot();
    }

    private void CommitActiveSlot()
    {
        if (!activeSlotDirty || start || loading || loadingSlot || index <= 0 || activeSlot < 0 || tr?.Team == null)
            return;

        if (activeSlot >= tr.Team.Length)
        {
            activeSlotDirty = false;
            return;
        }
        if (CB_Species.SelectedIndex <= 0)
            return;

        var updated = PrepareTP6(tr.Team[activeSlot]);
        tr.Team[activeSlot] = updated;
        ShowTeams(activeSlot);
        activeSlotDirty = false;
    }

    private void SelectSlot(int slot, Image highlight = null)
    {
        if (index <= 0 || tr?.Team == null || slot < 0 || slot >= tr.Team.Length)
        {
            activeSlot = -1;
            activeSlotDirty = false;
            foreach (PictureBox t in pba)
                t.BackgroundImage = null;
            loadingSlot = true;
            PopulateFieldsTP6(null);
            loadingSlot = false;
            return;
        }

        loadingSlot = true;
        activeSlot = slot;
        activeSlotDirty = false;
        PopulateFieldsTP6(tr.Team[slot]);
        loadingSlot = false;
        GetSlotColor(slot, highlight ?? Properties.Resources.slotView);
    }

    private int GetSlot(object sender)
    {
        var send = ((sender as ToolStripItem)?.Owner as ContextMenuStrip)?.SourceControl ?? sender as PictureBox;
        return Array.IndexOf(pba, send);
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
                if (index > 0 && tr?.Team != null && slot >= 0 && slot < tr.Team.Length)
                    ClickView(sender, e);
                break;
        }
    }

    private void ClickView(object sender, EventArgs e)
    {
        int slot = GetSlot(sender);
        if (index <= 0 || tr?.Team == null || slot < 0 || slot >= tr.Team.Length)
        { SystemSounds.Exclamation.Play(); return; }

        if (activeSlot != slot)
            CommitActiveSlot();

        if (tr.Team[slot].Species != 0)
            SelectSlot(slot, Properties.Resources.slotView);
        else
            SystemSounds.Exclamation.Play();
    }

    private void ClickSet(object sender, EventArgs e)
    {
        if (index <= 0 || tr == null)
        { SystemSounds.Exclamation.Play(); return; }

        int slot = GetSlot(sender);
        if (slot < 0)
            return;
        if (CB_Species.SelectedIndex <= 0)
        { WinFormsUtil.Alert("Can't set empty slot."); return; }

        if (slot < tr.Team.Length)
        {
            var pk = PrepareTP6(tr.Team[slot]);
            tr.Team[slot] = pk;
        }
        else
        {
            var template = tr.Team.Length > 0 ? tr.Team[^1] : null;
            var pk = PrepareTP6(template);
            var teamList = tr.Team.ToList();
            teamList.Add(pk);
            slot = teamList.Count - 1;
            tr.Team = [.. teamList];
            tr.NumPokemon = (byte)tr.Team.Length;
        }

        activeSlot = slot;
        activeSlotDirty = false;
        PopulateTeam(tr);
        GetSlotColor(slot, Properties.Resources.slotSet);
    }

    private void ClickDelete(object sender, EventArgs e)
    {
        if (index <= 0 || tr?.Team == null)
        { SystemSounds.Exclamation.Play(); return; }

        int slot = GetSlot(sender);
        if (slot < 0 || slot >= tr.Team.Length)
            return;

        if (tr.Team.Length <= 1)
        {
            WinFormsUtil.Alert("A Gen 6 trainer must have at least 1 Pokémon.");
            return;
        }

        var teamList = tr.Team.ToList();
        teamList.RemoveAt(slot);
        tr.Team = [.. teamList];
        tr.NumPokemon = (byte)tr.Team.Length;

        PopulateTeam(tr);
        SelectSlot(Math.Min(slot, tr.Team.Length - 1), Properties.Resources.slotDel);
    }

    private void GetSlotColor(int slot, Image color)
    {
        foreach (PictureBox t in pba)
            t.BackgroundImage = null;

        if (slot >= 0 && slot < pba.Length)
            pba[slot].BackgroundImage = color;
    }

    // Ability Loading
    private void RefreshFormAbility(object sender, EventArgs e)
    {
        if (start || index < 0)
            return;
        RefreshPKMSlotAbility();
        MarkSlotDirtyAndCommit();
    }

    private void RefreshSpeciesAbility(object sender, EventArgs e)
    {
        if (start || index < 0)
            return;
        FormUtil.SetForms(CB_Species.SelectedIndex, CB_Forme, AltForms);
        RefreshPKMSlotAbility();
        MarkSlotDirtyAndCommit();
    }

    private void RefreshPKMSlotAbility()
    {
        int previousAbility = CB_Ability.SelectedIndex;

        int species = Math.Max(0, CB_Species.SelectedIndex);
        int formnum = Math.Max(0, CB_Forme.SelectedIndex);
        int entry = Main.Config.Personal.GetFormIndex(species, formnum);

        CB_Ability.Items.Clear();
        CB_Ability.Items.Add("Any (1 or 2)");
        CB_Ability.Items.Add(abilitylist[Main.SpeciesStat[entry].Abilities[0]] + " (1)");
        CB_Ability.Items.Add(abilitylist[Main.SpeciesStat[entry].Abilities[1]] + " (2)");
        CB_Ability.Items.Add(abilitylist[Main.SpeciesStat[entry].Abilities[2]] + " (H)");

        CB_Ability.SelectedIndex = previousAbility >= 0 && previousAbility < CB_Ability.Items.Count
            ? previousAbility
            : 0;
    }

    private void CheckBoxFlags_CheckedChanged(object sender, EventArgs e)
    {
        if (start || loading)
            return;
        UpdateGen6FlagControls();
    }

    private void UpdateGen6FlagControls()
    {
        bool hasItem = index > 0 && checkBox_Item.Checked;
        CB_Item.Enabled = hasItem;
        L_ItemDisabledNote.Visible = index > 0 && !checkBox_Item.Checked;

        bool hasMoves = index > 0 && checkBox_Moves.Checked;
        GB_Moves.Enabled = B_Clear.Enabled = B_CurrentAttack.Enabled = B_HighAttack.Enabled = hasMoves;
        L_MovesDisabledNote.Visible = index > 0 && !checkBox_Moves.Checked;
    }

    private void B_HighAttack_Click(object sender, EventArgs e)
    {
        if (!checkBox_Moves.Checked || index <= 0 || activeSlot < 0)
            return;
        var moves = learn.GetHighPoweredMoves(Math.Max(0, CB_Species.SelectedIndex), Math.Max(0, CB_Forme.SelectedIndex), 4);
        SetMoves(moves);
    }

    private void B_CurrentAttack_Click(object sender, EventArgs e)
    {
        if (!checkBox_Moves.Checked || index <= 0 || activeSlot < 0)
            return;
        var moves = learn.GetCurrentMoves(Math.Max(0, CB_Species.SelectedIndex), Math.Max(0, CB_Forme.SelectedIndex), (int)NUD_Level.Value, 4);
        SetMoves(moves);
    }

    private void B_Clear_Click(object sender, EventArgs e)
    {
        if (!checkBox_Moves.Checked || index <= 0 || activeSlot < 0)
            return;
        SetMoves([0, 0, 0, 0]);
    }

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

    // Dumping
    private string GetTRSummary(int trainerId, TrainerData6 td)
    {
        var sb = new StringBuilder();
        sb.AppendLine("======");
        string clsName = td.Class >= 0 && td.Class < trClass.Length ? trClass[td.Class] : $"Class {td.Class}";
        string name = trainerId >= 0 && trainerId < trName.Length ? (trName[trainerId] ?? $"Trainer {trainerId}") : $"Trainer {trainerId}";
        sb.AppendLine($"{trainerId} - {clsName} {name}");
        sb.AppendLine("======");
        sb.AppendLine($"Pokemon: {td.NumPokemon}");
        for (int i = 0; i < td.Team.Length; i++)
        {
            var pk = td.Team[i];
            string sp = pk.Species < specieslist.Length ? specieslist[pk.Species] : $"#{pk.Species}";
            sb.Append($"{sp} (Lv. {pk.Level}) ");
            if (td.Item && pk.Item > 0 && pk.Item < itemlist.Length)
                sb.Append($"@{itemlist[pk.Item]}");
            if (pk.Ability != 0)
            {
                int entry = Main.Config.Personal.GetFormIndex(pk.Species, pk.Form);
                var abils = Main.SpeciesStat[entry].Abilities;
                int abilIdx = Math.Clamp(pk.Ability - 1, 0, abils.Length - 1);
                int abilId = abils[abilIdx];
                string abilName = abilId < abilitylist.Length ? abilitylist[abilId] : $"Ability {abilId}";
                sb.Append($" (Ability: {abilName})");
            }
            if (td.Moves)
            {
                sb.Append(" (Moves: ");
                sb.Append(string.Join(" / ", pk.Moves.Where(m => m > 0).Select(m => m < movelist.Length ? movelist[m] : $"Move {m}")));
                sb.Append(')');
            }
            sb.Append($" IVs: All {pk.IVs / 8}");
            sb.AppendLine();
        }
        sb.AppendLine();
        return sb.ToString();
    }

    private void B_Dump_Click(object sender, EventArgs e)
    {
        WriteFile();
        var sb = new StringBuilder();
        for (int i = 1; i < trdata.Length; i++)
        {
            var td = new TrainerData6(trdata[i], trpoke[i], Main.Config.ORAS);
            sb.Append(GetTRSummary(i, td));
        }

        using var sfd = new SaveFileDialog { FileName = "Battles.txt", Filter = "Text File|*.txt" };
        SystemSounds.Asterisk.Play();
        if (sfd.ShowDialog() == DialogResult.OK)
            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.Unicode);
    }

    // Change Read/Write
    private TrainerData6 tr;

    private void ChangeTrainerIndex(object sender, EventArgs e)
    {
        if (start)
            return;
        if (index > 0)
            WriteFile();
        ReadFile();
        if (TC_trdata.SelectedIndex == TC_trdata.TabCount - 1)
            TC_trdata.SelectedIndex = 0;
    }

    private void ReadFile()
    {
        if (start) return;
        index = CB_TrainerID.SelectedIndex;
        loading = true;

        if (index <= 0)
        {
            tr = null;
            loadedTrdSnapshot = null;
            loadedTrpSnapshot = null;
            Tab_Trainer.Enabled = false;
            TC_trpoke.Enabled = false;
            CHK_ProtectTrainer.Checked = false;
            for (int i = 0; i < 6; i++)
                pba[i].Image = null;
            loading = false;
            UpdateGen6FlagControls();
            SelectSlot(-1);
            return;
        }

        Tab_Trainer.Enabled = true;
        TC_trpoke.Enabled = true;
        byte[] trd = trdata[index];
        byte[] trp = trpoke[index];
        tr = new TrainerData6(trd, trp, Main.Config.ORAS);

        // Load Trainer Data
        CB_Trainer_Class.SelectedIndex = Math.Clamp(tr.Class, 0, Math.Max(0, CB_Trainer_Class.Items.Count - 1));
        checkBox_Item.Checked = tr.Item;
        checkBox_Moves.Checked = tr.Moves;
        CB_Battle_Type.SelectedIndex = Math.Clamp(tr.BattleType, 0, Math.Max(0, CB_Battle_Type.Items.Count - 1));
        CB_Item_1.SelectedIndex = Math.Clamp(tr.Items[0], 0, Math.Max(0, CB_Item_1.Items.Count - 1));
        CB_Item_2.SelectedIndex = Math.Clamp(tr.Items[1], 0, Math.Max(0, CB_Item_2.Items.Count - 1));
        CB_Item_3.SelectedIndex = Math.Clamp(tr.Items[2], 0, Math.Max(0, CB_Item_3.Items.Count - 1));
        CB_Item_4.SelectedIndex = Math.Clamp(tr.Items[3], 0, Math.Max(0, CB_Item_4.Items.Count - 1));
        CB_AI.SelectedIndex = Math.Clamp(tr.AI, 0, Math.Max(0, CB_AI.Items.Count - 1));
        checkBox_Healer.Checked = tr.Healer;
        CB_Money.SelectedIndex = Math.Clamp(tr.Money, 0, Math.Max(0, CB_Money.Items.Count - 1));
        CB_Prize.SelectedIndex = Math.Clamp(tr.Prize, 0, Math.Max(0, CB_Prize.Items.Count - 1));
        CHK_ProtectTrainer.Checked = protectedTrainers.Contains(index);
        loading = false;

        loadedTrdSnapshot = tr.Write();
        loadedTrpSnapshot = tr.WriteTeam();

        PopulateTeam(tr);
        UpdateGen6FlagControls();
        SelectSlot(tr.Team.Length > 0 ? 0 : -1);
    }

    private void PopulateFieldsTP6(TrainerData6.Pokemon pk)
    {
        if (pk == null)
        {
            CB_Species.SelectedIndex = 0;
            FormUtil.SetForms(0, CB_Forme, AltForms);
            if (CB_Forme.Items.Count > 0)
                CB_Forme.SelectedIndex = 0;
            NUD_Level.Value = 0;
            RefreshPKMSlotAbility();
            CB_Ability.SelectedIndex = 0;
            CB_Item.SelectedIndex = 0;
            NUD_IVs.Value = 0;
            CB_Gender.SelectedIndex = 0;
            CB_Move1.SelectedIndex = CB_Move2.SelectedIndex = CB_Move3.SelectedIndex = CB_Move4.SelectedIndex = 0;
            return;
        }

        CB_Species.SelectedIndex = Math.Clamp(pk.Species, 0, Math.Max(0, CB_Species.Items.Count - 1));
        FormUtil.SetForms(pk.Species, CB_Forme, AltForms);
        if (CB_Forme.Items.Count > 0)
            CB_Forme.SelectedIndex = pk.Form % CB_Forme.Items.Count; // edge-case wrap (e.g. X/Y 220/222)
        NUD_Level.Value = Math.Clamp(pk.Level, NUD_Level.Minimum, NUD_Level.Maximum);
        RefreshPKMSlotAbility();
        if (CB_Ability.Items.Count > 0)
            CB_Ability.SelectedIndex = Math.Clamp(pk.Ability, 0, CB_Ability.Items.Count - 1);
        CB_Item.SelectedIndex = Math.Clamp(pk.Item, 0, Math.Max(0, CB_Item.Items.Count - 1));
        NUD_IVs.Value = Math.Clamp(pk.IVs, NUD_IVs.Minimum, NUD_IVs.Maximum);
        CB_Gender.SelectedIndex = Math.Clamp(pk.Gender, 0, Math.Max(0, CB_Gender.Items.Count - 1));

        CB_Move1.SelectedIndex = Math.Clamp(pk.Moves[0], 0, Math.Max(0, CB_Move1.Items.Count - 1));
        CB_Move2.SelectedIndex = Math.Clamp(pk.Moves[1], 0, Math.Max(0, CB_Move2.Items.Count - 1));
        CB_Move3.SelectedIndex = Math.Clamp(pk.Moves[2], 0, Math.Max(0, CB_Move3.Items.Count - 1));
        CB_Move4.SelectedIndex = Math.Clamp(pk.Moves[3], 0, Math.Max(0, CB_Move4.Items.Count - 1));
    }

    private TrainerData6.Pokemon PrepareTP6(TrainerData6.Pokemon template = null)
    {
        bool hasItem = tr?.Item ?? checkBox_Item.Checked;
        bool hasMoves = tr?.Moves ?? checkBox_Moves.Checked;
        byte[] seed = template != null
            ? template.Write(hasItem, hasMoves)
            : new byte[16];
        return new TrainerData6.Pokemon(seed, hasItem, hasMoves)
        {
            Species = (ushort)Math.Max(0, CB_Species.SelectedIndex),
            Form = (ushort)Math.Max(0, CB_Forme.SelectedIndex),
            Level = (ushort)NUD_Level.Value,
            Ability = Math.Max(0, CB_Ability.SelectedIndex),
            Item = (ushort)Math.Max(0, CB_Item.SelectedIndex),
            IVs = (byte)NUD_IVs.Value,
            Gender = Math.Max(0, CB_Gender.SelectedIndex),
            Moves =
            [
                (ushort)Math.Max(0, CB_Move1.SelectedIndex),
                (ushort)Math.Max(0, CB_Move2.SelectedIndex),
                (ushort)Math.Max(0, CB_Move3.SelectedIndex),
                (ushort)Math.Max(0, CB_Move4.SelectedIndex),
            ],
        };
    }

    private void WriteFile()
    {
        if (index <= 0 || tr == null)
            return;

        CommitActiveSlot();

        // Set Trainer Data
        tr.Moves = checkBox_Moves.Checked;
        tr.Item = checkBox_Item.Checked;
        tr.Class = CB_Trainer_Class.SelectedIndex;
        tr.BattleType = (byte)Math.Max(0, CB_Battle_Type.SelectedIndex);
        tr.NumPokemon = (byte)Math.Max(1, tr.Team.Length); // No empty teams!
        tr.Items[0] = (ushort)Math.Max(0, CB_Item_1.SelectedIndex);
        tr.Items[1] = (ushort)Math.Max(0, CB_Item_2.SelectedIndex);
        tr.Items[2] = (ushort)Math.Max(0, CB_Item_3.SelectedIndex);
        tr.Items[3] = (ushort)Math.Max(0, CB_Item_4.SelectedIndex);
        tr.AI = (byte)Math.Max(0, CB_AI.SelectedIndex);
        tr.Healer = checkBox_Healer.Checked;
        tr.Money = (byte)Math.Max(0, CB_Money.SelectedIndex);
        tr.Prize = (ushort)Math.Max(0, CB_Prize.SelectedIndex);

        trdata[index] = tr.Write();
        trpoke[index] = tr.WriteTeam();

        if (loadedTrdSnapshot != null && loadedTrpSnapshot != null &&
            (!trdata[index].AsSpan().SequenceEqual(loadedTrdSnapshot) || !trpoke[index].AsSpan().SequenceEqual(loadedTrpSnapshot)))
        {
            if (protectedTrainers.Add(index))
            {
                SaveProtectedTrainers();
                bool prevLoading = loading;
                loading = true;
                CHK_ProtectTrainer.Checked = true;
                loading = prevLoading;
            }
        }
    }

    private void PopulateTeam(TrainerData6 td)
    {
        for (int i = 0; i < 6; i++)
        {
            if (td != null && i < td.Team.Length)
            {
                Bitmap rawImg = WinFormsUtil.GetSprite(td.Team[i].Species, td.Team[i].Form, td.Team[i].Gender, td.Team[i].Item, Main.Config);
                pba[i].Image = WinFormsUtil.ScaleImage(rawImg, 2);
            }
            else
            {
                pba[i].Image = null;
            }
        }
    }

    private void ShowTeams(int i)
    {
        if (tr == null || i < 0 || i >= pba.Length) return;
        if (i >= tr.Team.Length) { pba[i].Image = null; return; }
        Bitmap rawImg = WinFormsUtil.GetSprite(tr.Team[i].Species, tr.Team[i].Form, tr.Team[i].Gender, tr.Team[i].Item, Main.Config);
        pba[i].Image = WinFormsUtil.ScaleImage(rawImg, 2);
    }

    private void Setup()
    {
        start = true;

        Array.Resize(ref trName, trdata.Length);
        CB_TrainerID.Items.Clear();
        for (int i = 0; i < trdata.Length; i++)
            CB_TrainerID.Items.Add($"{trName[i] ?? "UNKNOWN"} - {i:000}");

        CB_Trainer_Class.Items.Clear();
        for (int i = 0; i < trClass.Length; i++)
            CB_Trainer_Class.Items.Add($"{trClass[i]} - {i:000}");

        specieslist[0] = "---";
        abilitylist[0] = itemlist[0] = movelist[0] = "(None)";
        pba = [PB_Team1, PB_Team2, PB_Team3, PB_Team4, PB_Team5, PB_Team6];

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

        CB_Item.Items.Clear();
        CB_Item.Items.AddRange(itemlist);

        CB_Gender.Items.Clear();
        CB_Gender.Items.Add("- / Genderless/Random");
        CB_Gender.Items.Add("♂ / Male");
        CB_Gender.Items.Add("♀ / Female");

        CB_Forme.Items.Clear();
        CB_Forme.Items.Add("");
        CB_Species.SelectedIndex = 0;

        CB_Item_1.Items.Clear();
        CB_Item_2.Items.Clear();
        CB_Item_3.Items.Clear();
        CB_Item_4.Items.Clear();
        CB_Prize.Items.Clear();
        foreach (string s in itemlist)
        {
            CB_Item_1.Items.Add(s);
            CB_Item_2.Items.Add(s);
            CB_Item_3.Items.Add(s);
            CB_Item_4.Items.Add(s);
            CB_Prize.Items.Add(s);
        }

        CB_AI.Items.Clear(); CB_Money.Items.Clear();
        for (int i = 0; i < 256; i++)
        { CB_AI.Items.Add(i.ToString()); CB_Money.Items.Add(i.ToString()); }

        CB_Battle_Type.Items.Clear();
        CB_Battle_Type.Items.Add("Single");
        CB_Battle_Type.Items.Add("Double");
        CB_Battle_Type.Items.Add("Triple");
        CB_Battle_Type.Items.Add("Rotation");
        if (Main.Config.ORAS) CB_Battle_Type.Items.Add("Horde");
        megaEvos = Main.Config.ORAS
            ? [15, 18, 80, 208, 254, 260, 302, 319, 323, 334, 362, 373, 376, 380, 381, 428, 475, 531, 719, 3, 6, 9, 65, 94, 115, 127, 130, 142, 150, 181, 212, 214, 229, 248, 257, 282, 303, 306, 308, 310, 354, 359, 445, 448, 460]
            : [3, 6, 9, 65, 94, 115, 127, 130, 142, 150, 181, 212, 214, 229, 248, 257, 282, 303, 306, 308, 310, 354, 359, 445, 448, 460];

        CB_TrainerID.SelectedIndex = Math.Min(1, CB_TrainerID.Items.Count - 1);
        start = false;
        ReadFile();
    }

    // Randomizer configuration fields
    private bool rPKM, rSmart, rLevel, rMove, rMetronome, rNoMove, rForceHighPower, rAbility, rDiffAI,
        rDiffIV, rClass, rGift, rRandomMegas, rGymE4Only,
        rTypeTheme, rTypeGymTrainers, rOnlySingles, rDMG, rSTAB, rRivalCarriesStarter;
    private bool rNoFixedDamage;
    private TrainerProtectionOptions rProtectionOptions = new();
    private TrainerHeldItemOptions rHeldItemOptions = new();
    private TrainerTeamRulesOptions rTeamRules = new();
    private string[] rTags;
    private static int[] megaEvos;
    private int[] rIgnoreClass, rEnsureMEvo;
    private int rDMGCount, rSTABCount;
    private int[] mEvoTypes;
    private static int[] rModelRestricted;
    private int[] rFinalEvo;
    private string[] rImportant;
    private readonly List<string> Tags = [];
    private readonly Dictionary<string, int> TagTypes = [];
    private SpeciesRandomizer rSpeciesRand;
    private decimal rGiftPercent, rLevelMultiplier, rMinPKM, rMaxPKM, rForceHighPowerLevel;

    // Randomizer UI Event Handlers
    private void UpdateRandomPkmControlsEnabled()
    {
        bool active = CHK_RandomPKM.Checked;
        foreach (CheckBox c in new[]
                 {
                     CHK_G1, CHK_G2, CHK_G3, CHK_G4, CHK_G5, CHK_G6,
                     CHK_L, CHK_E, CHK_BST, CHK_StoryMEvos, CHK_RandomMegaForm, CHK_TypeTheme,
                 })
        {
            c.Enabled = active;
        }
        CHK_GymTrainers.Enabled = active && CHK_TypeTheme.Checked;
        CHK_GymE4Only.Enabled = active && CHK_TypeTheme.Checked;
    }

    private void UpdateMoveControlStates()
    {
        int mode = CB_Moves.SelectedIndex;
        CHK_Damage.Enabled = CHK_STAB.Enabled = NUD_Damage.Enabled = NUD_STAB.Enabled = mode == 1;
        if (mode == 1)
        {
            NUD_Damage.Enabled = CHK_Damage.Checked;
            NUD_STAB.Enabled = CHK_STAB.Checked;
        }
        bool hasLearnMoves = mode is 1 or 2;
        CHK_ForceHighPower.Enabled = hasLearnMoves;
        NUD_ForceHighPower.Enabled = hasLearnMoves && CHK_ForceHighPower.Checked;
        CHK_NoFixedDamage.Enabled = hasLearnMoves;
    }

    private void UpdateTrainerClassControlsEnabled()
    {
        bool active = CHK_RandomClass.Checked;
        CHK_IgnoreSpecialClass.Enabled = active;
        CHK_OnlySingles.Enabled = active;
    }

    private void UpdateTypeThemeControlsEnabled()
    {
        bool active = CHK_RandomPKM.Checked && CHK_TypeTheme.Checked;
        CHK_GymTrainers.Enabled = active;
        CHK_GymE4Only.Enabled = active;
    }

    private void CHK_RandomPKM_CheckedChanged(object sender, EventArgs e)
    {
        if (loadingRandSettings)
            return;

        bool active = CHK_RandomPKM.Checked;
        CHK_G1.Checked = CHK_G2.Checked = CHK_G3.Checked =
            CHK_G4.Checked = CHK_G5.Checked = CHK_G6.Checked =
                CHK_L.Checked = CHK_E.Checked = CHK_StoryMEvos.Checked = active;

        if (!active)
            CHK_TypeTheme.Checked = CHK_GymTrainers.Checked = CHK_GymE4Only.Checked =
                CHK_BST.Checked = CHK_RandomMegaForm.Checked = false;

        UpdateRandomPkmControlsEnabled();
        UpdateTeamRulesEnabled();
    }

    private void CHK_Level_CheckedChanged(object sender, EventArgs e)
    {
        NUD_LevelBoost.Enabled = CHK_Level.Checked;
    }

    private void CB_Moves_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (!loadingRandSettings)
        {
            CHK_Damage.Checked = CHK_STAB.Checked = CB_Moves.SelectedIndex == 1;
            CHK_ForceHighPower.Checked = CHK_NoFixedDamage.Checked = CB_Moves.SelectedIndex is 1 or 2;
        }
        UpdateMoveControlStates();
    }

    private void CHK_ForceHighPower_CheckedChanged(object sender, EventArgs e)
    {
        NUD_ForceHighPower.Enabled = CHK_ForceHighPower.Enabled && CHK_ForceHighPower.Checked;
    }

    private void CHK_Damage_CheckedChanged(object sender, EventArgs e)
    {
        NUD_Damage.Enabled = CHK_Damage.Enabled && CHK_Damage.Checked;
    }

    private void CHK_STAB_CheckedChanged(object sender, EventArgs e)
    {
        NUD_STAB.Enabled = CHK_STAB.Enabled && CHK_STAB.Checked;
    }

    private void CHK_RandomClass_CheckedChanged(object sender, EventArgs e)
    {
        if (!loadingRandSettings)
            CHK_IgnoreSpecialClass.Checked = CHK_OnlySingles.Checked = CHK_RandomClass.Checked;
        UpdateTrainerClassControlsEnabled();
    }

    private void CHK_TypeTheme_CheckedChanged(object sender, EventArgs e)
    {
        if (!loadingRandSettings)
        {
            CHK_GymTrainers.Checked = CHK_TypeTheme.Checked;
            if (!CHK_TypeTheme.Checked)
                CHK_GymE4Only.Checked = false;
        }
        UpdateTypeThemeControlsEnabled();
    }

    private void CHK_RandomGift_CheckedChanged(object sender, EventArgs e)
    {
        NUD_GiftPercent.Enabled = CHK_RandomGift.Checked;
        if (!loadingRandSettings)
            NUD_GiftPercent.Value = Convert.ToDecimal(CHK_RandomGift.Checked) * 15;
    }

    private void ChangeGiftPercent(object sender, EventArgs e)
    {
        if (!loadingRandSettings)
            CHK_RandomGift.Checked = NUD_GiftPercent.Value != 0;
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

    private void B_Randomize_Click(object sender, EventArgs e)
    {
        ExecuteRandomization(showAlerts: false);
    }

    internal void ExecuteRandomization(bool showAlerts = false)
    {
        int prevIndex = index > 0 ? index : 1;
        WriteFile();
        RandSettings.SetFormSettings(this, Tab_Rand.Controls);

        // Apply UI controls to randomizer state
        rPKM = CHK_RandomPKM.Checked;
        rSmart = CHK_BST.Checked;
        rLevel = CHK_Level.Checked;
        rLevelMultiplier = NUD_LevelBoost.Value;
        rNoFixedDamage = CHK_NoFixedDamage.Checked;

        rMove = CB_Moves.SelectedIndex == 1;
        rNoMove = CB_Moves.SelectedIndex == 2;
        rMetronome = CB_Moves.SelectedIndex == 3;
        rDMG = rMove && CHK_Damage.Checked;
        rDMGCount = rDMG ? (int)NUD_Damage.Value : 0;
        rSTAB = rMove && CHK_STAB.Checked;
        rSTABCount = rSTAB ? (int)NUD_STAB.Value : 0;

        rHeldItemOptions = new TrainerHeldItemOptions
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
        rTeamRules = new TrainerTeamRulesOptions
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
        rProtectionOptions = GetProtectionOptionsFromUI();
        rAbility = CHK_RandomAbilities.Checked;
        rDiffIV = CHK_MaxDiffPKM.Checked;

        rClass = CHK_RandomClass.Checked;
        rIgnoreClass = rClass && CHK_IgnoreSpecialClass.Checked
            ? (Main.Config.ORAS ? Legal.SpecialClasses_ORAS : Legal.SpecialClasses_XY)
            : [];
        rOnlySingles = rClass && CHK_OnlySingles.Checked;

        rGift = CHK_RandomGift.Checked;
        rGiftPercent = NUD_GiftPercent.Value;
        rDiffAI = CHK_MaxAI.Checked;
        rTypeTheme = CHK_TypeTheme.Checked;
        rTypeGymTrainers = CHK_GymTrainers.Checked;
        rGymE4Only = CHK_GymE4Only.Checked;
        rMinPKM = NUD_RMin.Value;
        rMaxPKM = NUD_RMax.Value;
        rRandomMegas = CHK_RandomMegaForm.Checked;
        rRivalCarriesStarter = CHK_RivalCarriesStarter.Checked;
        rForceHighPower = CHK_ForceHighPower.Checked;
        rForceHighPowerLevel = NUD_ForceHighPower.Value;

        if (CHK_StoryMEvos.Checked)
        {
            rEnsureMEvo = Main.Config.ORAS
                ? [178, 235, 557, 583, 687, 698, 699, 700, 701, 713, 906, 907, 908, 909, 910, 911, 912, 913, 942, 944, 946]
                : [188, 263, 276, 277, 519, 520, 521, 526, 599, 600, 601];
        }
        else
        {
            rEnsureMEvo = [];
        }

        rSpeciesRand = new SpeciesRandomizer(Main.Config)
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
        rSpeciesRand.Initialize();

        // Add Legendary/Mythical to final evolutions if checked (fresh list per randomization)
        rFinalEvo = Legal.FinalEvolutions_6;
        if (CHK_L.Checked) rFinalEvo = [.. rFinalEvo, .. Legendary];
        if (CHK_E.Checked) rFinalEvo = [.. rFinalEvo, .. Mythical];

        Randomize(prevIndex, showAlerts);
    }

    private void Randomize(int restoreIndex, bool showAlerts)
    {
        Tags.Clear();
        TagTypes.Clear();

        List<int> banned = [165, 621]; // Struggle, Hyperspace Fury
        if (rNoFixedDamage)
            banned.AddRange(MoveRandomizer.FixedDamageMoves);
        var move = new MoveRandomizer(Main.Config)
        {
            rDMG = rDMG,
            rSTAB = rSTAB,
            rSTABCount = rSTABCount,
            rDMGCount = rDMGCount,
            BannedMoves = banned,
        };

        rImportant = new string[CB_TrainerID.Items.Count];
        rTags = Main.Config.ORAS ? GetTagsORAS() : GetTagsXY();
        mEvoTypes = GetMegaEvolvableTypes();
        List<int> GymE4Types = [];

        if (rEnsureMEvo.Length > 0)
        {
            if (mEvoTypes.Length < 13 && rTypeTheme)
            {
                WinFormsUtil.Alert("There are insufficient Types with at least one mega evolution to Guarantee story Mega Evos while keeping Type theming.",
                    "Re-Randomize Personal or don't choose both options."); return;
            }
            GymE4Types.AddRange(mEvoTypes);
        }
        else
        {
            GymE4Types.AddRange(Enumerable.Range(0, types.Length).ToArray());
        }

        foreach (int t1 in rEnsureMEvo.Where(t1 => t1 < rTags.Length && rTags[t1].Length != 0 && !TagTypes.ContainsKey(rTags[t1])))
        {
            int t;
            if (rTags[t1].Contains("GYM") || rTags[t1].Contains("ELITE") || rTags[t1].Contains("CHAMPION"))
            {
                t = GymE4Types[(int)(Rand() % GymE4Types.Count)];
                GymE4Types.Remove(t);
            }
            else
            {
                t = mEvoTypes[Rand() % mEvoTypes.Length];
            }

            TagTypes[rTags[t1]] = t;
        }
        foreach (string t1 in Tags)
        {
            if (!TagTypes.ContainsKey(t1) && t1.Length != 0)
            {
                int t;
                if (t1.Contains("GYM") || t1.Contains("ELITE") || t1.Contains("CHAMPION"))
                {
                    t = GymE4Types[(int)(Rand() % GymE4Types.Count)];
                    GymE4Types.Remove(t);
                }
                else
                {
                    t = (int)(Rand() % types.Length);
                }

                TagTypes[t1] = t;
            }
            Console.WriteLine(t1 + ": " + types[TagTypes[t1]]);
        }

        // Prevent ChangeTrainerIndex from writing back stale in-memory trainer data when reloading below.
        tr = null;
        index = 0;

        RivalStarterHandler rivalHandler = rRivalCarriesStarter ? new RivalStarterHandler(Main.Config, Main.RomFSPath) : null;

        var evoValidator = new TrainerEvolutionValidator(Main.Config);
        var speciesSelector = new TrainerSpeciesSelector(Main.Config, rSpeciesRand.GetAllowedSpecies(), evoValidator);
        var finalEvoSet = new HashSet<int>(rFinalEvo ?? Legal.FinalEvolutions_6);
        var e4Indices = TrainerTierClassifier.GetEliteFourIndices(Main.Config);
        var e4ReservedSpecies = new HashSet<int>();

        // Process Elite Four first when reserving exclusive E4 Pokemon.
        var processingOrder = new List<int>(CB_TrainerID.Items.Count - 1);
        if (rTeamRules.EliteFourUniqueCount > 0)
        {
            for (int i = 1; i < CB_TrainerID.Items.Count; i++)
            {
                if (e4Indices.Contains(i))
                    processingOrder.Add(i);
            }
            for (int i = 1; i < CB_TrainerID.Items.Count; i++)
            {
                if (!e4Indices.Contains(i))
                    processingOrder.Add(i);
            }
        }
        else
        {
            for (int i = 1; i < CB_TrainerID.Items.Count; i++)
                processingOrder.Add(i);
        }

        var starterFamiliesBannedFromE4 = new HashSet<int>();
        if (rivalHandler != null)
        {
            foreach (var (sp, _) in rivalHandler.Starters)
            {
                if (sp > 0)
                    starterFamiliesBannedFromE4.Add(sp);
            }
        }

        foreach (int i in processingOrder)
        {
            bool isLocked = rProtectionOptions.Enabled && protectedTrainers.Contains(i);
            if (isLocked && rProtectionOptions.IsFullyProtected)
                continue;

            bool canSpecies = !isLocked || !rProtectionOptions.ProtectSpecies;
            bool canMoves = !isLocked || !rProtectionOptions.ProtectMoves;
            bool canItems = !isLocked || !rProtectionOptions.ProtectItems;
            bool canLevels = !isLocked || !rProtectionOptions.ProtectLevels;
            bool canTeamSize = !isLocked || !rProtectionOptions.ProtectTeamSize;
            bool canOther = !isLocked || !rProtectionOptions.ProtectOther;

            TrainerTier tier = TrainerTierClassifier.GetTier(Main.Config, i);
            bool noBuff = TrainerTierClassifier.IsNoBuffTrainer(Main.Config, i);
            int teamCap = TrainerTierClassifier.IsMultiBattleTrainer(Main.Config, i) ? 3 : 6;

            int type = GetRandomType(i);
            bool mevo = rEnsureMEvo.Contains(i);
            bool isImportantClass = rImportant[i] != null && (rImportant[i].Contains("GYM") || rImportant[i].Contains("ELITE") || rImportant[i].Contains("CHAMPION"));
            bool typerand = (rTypeTheme && !rGymE4Only) || (rTypeTheme && isImportantClass);

            rSpeciesRand.rType = typerand;

            byte[] trd = trdata[i];
            byte[] trp = trpoke[i];
            var t = new TrainerData6(trd, trp, Main.Config.ORAS);
            if (canMoves && (rMove || rNoMove || rMetronome || rForceHighPower))
                t.Moves = true;
            if (canItems && rHeldItemOptions.Mode != TrainerHeldItemMode.Unchanged && rHeldItemOptions.AppliesToTier(tier) && !noBuff)
                t.Item = true;

            int originalTeamLen = t.Team.Length;
            bool originalStarterHadMega = mevo || (originalTeamLen > 0 && RivalStarterHandler.IsMegaStone(t.Team[originalTeamLen - 1].Item));

            if (canTeamSize)
            {
                AddIndependentPokemonGen6(t, rTeamRules.GetAdditionalCount(tier), teamCap, noBuff, speciesSelector, evoValidator, typerand ? type : -1);
                SetMinMaxPKM(t, teamCap);
            }
            if (canOther)
            {
                RandomizeTrainerAIClass(t, trClass);
                RandomizeTrainerPrizeItem(t);
            }

            bool isE4 = e4Indices.Contains(i);
            RandomizeTeam(
                t, i, tier, isE4, noBuff,
                canSpecies, canMoves, canItems, canLevels, canOther,
                move, learn, type, mevo, typerand,
                evoValidator, speciesSelector, finalEvoSet,
                e4ReservedSpecies, starterFamiliesBannedFromE4);

            if (rivalHandler != null && canSpecies)
            {
                rivalHandler.ApplyToGen6Trainer(
                    i,
                    t,
                    originalTeamLen,
                    originalStarterHadMega,
                    move,
                    learn,
                    canMoves && rMove,
                    canMoves && rNoMove,
                    canMoves && rMetronome,
                    canMoves && rForceHighPower,
                    (int)rForceHighPowerLevel,
                    canItems);
            }

            // Apply Held Items after movesets AND rival starter are finalized so Sensible items match actual species/moves.
            if (canItems && rHeldItemOptions.Mode != TrainerHeldItemMode.Unchanged && rHeldItemOptions.AppliesToTier(tier) && !noBuff)
            {
                t.Item = true;
                int highestIdx = -1;
                if (rHeldItemOptions.HighestLevelOnly && t.Team.Length > 0)
                {
                    int maxLvl = -1;
                    for (int idx = 0; idx < t.Team.Length; idx++)
                    {
                        if (t.Team[idx].Level >= maxLvl)
                        {
                            maxLvl = t.Team[idx].Level;
                            highestIdx = idx;
                        }
                    }
                }

                for (int p = 0; p < t.Team.Length; p++)
                {
                    var pk = t.Team[p];
                    if (RivalStarterHandler.DoesSpeciesMatchMegaStone(pk.Species, pk.Item))
                        continue;
                    if (rHeldItemOptions.HighestLevelOnly && p != highestIdx)
                        continue;

                    int[] pkMoves = (t.Moves && pk.Moves.Any(m => m != 0))
                        ? pk.Moves.Select(m => (int)m).ToArray()
                        : learn.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4);
                    pk.Item = SensibleHeldItemPicker.PickHeldItem(
                        Main.Config, evoValidator, pk.Species, pk.Form, pk.Level, pk.Ability, pkMoves, rHeldItemOptions, Util.Rand);
                }
            }

            trdata[i] = t.Write();
            trpoke[i] = t.WriteTeam();
        }

        int targetIdx = Math.Clamp(restoreIndex, 1, Math.Max(1, CB_TrainerID.Items.Count - 1));
        if (CB_TrainerID.SelectedIndex != targetIdx)
            CB_TrainerID.SelectedIndex = targetIdx;
        else
            ReadFile();

        if (showAlerts)
            WinFormsUtil.Alert("Randomized all Trainers according to specification!", "Press the Dump to .TXT button to view the new Trainer information!");
    }

    private void AddIndependentPokemonGen6(
        TrainerData6 t,
        int additional,
        int teamCap,
        bool noBuff,
        TrainerSpeciesSelector speciesSelector,
        TrainerEvolutionValidator evoValidator,
        int requiredType)
    {
        if (additional <= 0 || noBuff || t.BattleType == 4 || t.NumPokemon == 0 || t.Team.Length >= teamCap)
            return;

        int lowest = 100;
        int highest = 1;
        bool duplicateHighest = false;
        foreach (var pk in t.Team)
        {
            if (pk.Level == highest) duplicateHighest = true;
            if (pk.Level < lowest) lowest = pk.Level;
            if (pk.Level > highest) { highest = pk.Level; duplicateHighest = false; }
        }

        int avgBST = (int)t.Team.Average(pk => Main.SpeciesStat[pk.Species].BST);
        int avgSpec = FindClosestBaseSpeciesByBST(avgBST);
        int upperBound = duplicateHighest ? highest : Math.Max(lowest, highest - 1);

        var teamList = t.Team.ToList();
        for (int a = 0; a < additional && teamList.Count < teamCap; a++)
        {
            int insertIdx = Math.Max(0, teamList.Count - 1); // preserve ace / starter at last slot
            int newLvl = Util.Rand.Next(lowest, Math.Max(lowest, upperBound) + 1);
            int pickedSpecies = rPKM
                ? speciesSelector.PickSpecies(
                    avgSpec, newLvl, rSmart, requiredType,
                    false,
                    new HashSet<int>(rFinalEvo ?? Legal.FinalEvolutions_6),
                    rTeamRules.NoPrematureEvolutions,
                    rTeamRules.NoEarlyWonderGuard && newLvl < rTeamRules.EarlyWonderGuardMaxLevel,
                    null, null, null, Util.Rand)
                : avgSpec;

            var cloned = new TrainerData6.Pokemon(teamList[insertIdx].Write(t.Item, t.Moves), t.Item, t.Moves)
            {
                Species = (ushort)pickedSpecies,
                Form = 0,
                Level = (ushort)newLvl,
                Item = 0,
                Moves = [0, 0, 0, 0],
            };
            teamList.Insert(insertIdx, cloned);
        }

        t.Team = [.. teamList];
        t.NumPokemon = (byte)t.Team.Length;
    }

    private void RandomizeTeam(
        TrainerData6 t,
        int trainerId,
        TrainerTier tier,
        bool isE4,
        bool noBuff,
        bool canSpecies,
        bool canMoves,
        bool canItems,
        bool canLevels,
        bool canOther,
        MoveRandomizer move,
        LearnsetRandomizer learn,
        int type,
        bool mevo,
        bool typerand,
        TrainerEvolutionValidator evoValidator,
        TrainerSpeciesSelector speciesSelector,
        HashSet<int> finalEvoSet,
        HashSet<int> e4ReservedSpecies,
        HashSet<int> starterFamiliesBannedFromE4)
    {
        int last = t.Team.Length - 1;
        bool reserveE4 = isE4 && rTeamRules.EliteFourUniqueCount > 0;

        // Order slots descending by level for E4 reservation priority while updating t.Team[p] in place.
        var slotOrder = Enumerable.Range(0, t.Team.Length).ToList();
        if (reserveE4)
            slotOrder = slotOrder.OrderByDescending(idx => t.Team[idx].Level).ThenByDescending(idx => idx).ToList();

        var e4UniqueSlots = reserveE4
            ? new HashSet<int>(slotOrder.Take(rTeamRules.EliteFourUniqueCount))
            : [];

        var alreadyPlaced = new HashSet<int>();
        var usedTypes = new HashSet<int>();

        foreach (int p in slotOrder)
        {
            var pk = t.Team[p];

            if (rLevel && canLevels)
                pk.Level = (ushort)Randomizer.GetModifiedLevel(pk.Level, rLevelMultiplier);

            int[] stones = null;
            bool allowMegaHere = mevo && p == last && !noBuff;
            if (rPKM && canSpecies)
            {
                bool isE4UniqueSlot = e4UniqueSlots.Contains(p);
                var bannedSpecies = new HashSet<int>(e4ReservedSpecies);
                if (isE4UniqueSlot)
                {
                    foreach (int s in starterFamiliesBannedFromE4)
                        bannedSpecies.Add(s);
                }

                bool blockWG = rTeamRules.NoEarlyWonderGuard && pk.Level < rTeamRules.EarlyWonderGuardMaxLevel;
                HashSet<int> avoidDup = rTeamRules.AvoidDuplicates ? alreadyPlaced : null;
                HashSet<int> bannedTypes = (!typerand && rTeamRules.DiverseTypes) ? usedTypes : null;

                int species;
                if (allowMegaHere)
                {
                    int tries = 0;
                    do
                    {
                        stones = GetRandomMega(out species);
                        tries++;
                    }
                    while (tries < 150 &&
                           ((typerand && Main.Config.Personal[species].Types.All(z => z != type)) ||
                            (rTeamRules.AvoidDuplicates && alreadyPlaced.Contains(species)) ||
                            (e4ReservedSpecies.Contains(species))));
                }
                else
                {
                    species = speciesSelector.PickSpecies(
                        pk.Species,
                        pk.Level,
                        rSmart,
                        typerand ? type : -1,
                        false,
                        finalEvoSet,
                        rTeamRules.NoPrematureEvolutions,
                        blockWG,
                        bannedSpecies,
                        avoidDup,
                        bannedTypes,
                        Util.Rand);
                }

                pk.Species = (ushort)species;
                pk.Gender = 0;
                bool mega = rRandomMegas && !allowMegaHere;
                pk.Form = (ushort)Randomizer.GetRandomForme(pk.Species, mega, true, Main.SpeciesStat);
                if (canItems && !allowMegaHere && RivalStarterHandler.IsMegaStone(pk.Item) && !RivalStarterHandler.DoesSpeciesMatchMegaStone(pk.Species, pk.Item))
                    pk.Item = 0;
            }

            if (canSpecies && !allowMegaHere && rTeamRules.EvolutionMode != TrainerEvolutionMode.Unchanged)
            {
                var (evoSpecies, evoForm) = evoValidator.EvolveTeamPokemon(
                    pk.Species, pk.Form, pk.Level, rTeamRules.EvolutionMode, rTeamRules.ForceFullyEvolvedLevel, Util.Rand);
                if (evoSpecies != pk.Species || evoForm != pk.Form)
                {
                    pk.Species = (ushort)evoSpecies;
                    pk.Form = (ushort)evoForm;
                    if (!rMove && !rNoMove && !rMetronome && !rForceHighPower && canMoves && t.Moves)
                    {
                        var refreshedMoves = learn.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4);
                        for (int m = 0; m < 4; m++)
                            pk.Moves[m] = (ushort)refreshedMoves[m];
                    }
                }
            }

            if (rTeamRules.AvoidDuplicates)
                alreadyPlaced.Add(pk.Species);

            if (!typerand && rTeamRules.DiverseTypes && pk.Species > 0 && pk.Species < Main.SpeciesStat.Length)
            {
                var spTypes = Main.SpeciesStat[pk.Species].Types;
                usedTypes.Add(spTypes[0]);
                usedTypes.Add(spTypes[1]);
            }

            if (e4UniqueSlots.Contains(p))
                e4ReservedSpecies.Add(pk.Species);

            if (rAbility && canOther)
                pk.Ability = (int)(1 + (Rand() % 3));
            if (rDiffIV && canOther)
                pk.IVs = 255;

            if (allowMegaHere && stones != null && canItems)
            {
                t.Item = true;
                pk.Item = (ushort)stones[Rand() % stones.Length];
            }

            if (canMoves)
            {
                if (rMove)
                {
                    var pkMoves = move.GetRandomMoveset(pk.Species, 4);
                    for (int m = 0; m < 4; m++)
                        pk.Moves[m] = (ushort)pkMoves[m];
                }

                if (rNoMove)
                {
                    t.Moves = true;
                    var pkMoves = learn.GetCurrentMoves(pk.Species, pk.Form, pk.Level, 4);
                    for (int m = 0; m < 4; m++)
                        pk.Moves[m] = (ushort)pkMoves[m];
                }

                if (rMetronome)
                {
                    t.Moves = true;
                    var pkMoves = new[] { 118, 0, 0, 0 };
                    for (int m = 0; m < 4; m++)
                        pk.Moves[m] = (ushort)pkMoves[m];
                }

                if (rForceHighPower && pk.Level >= rForceHighPowerLevel)
                {
                    t.Moves = true;
                    var pkMoves = learn.GetHighPoweredMoves(pk.Species, pk.Form, 4);
                    for (int m = 0; m < 4; m++)
                        pk.Moves[m] = (ushort)pkMoves[m];
                }
            }
        }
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

    private void SetMinMaxPKM(TrainerData6 t, int teamCap)
    {
        int lastPKM = Math.Max(t.NumPokemon - 1, 0);
        var avgBST = (int)t.Team.Average(pk => Main.SpeciesStat[pk.Species].BST);
        int avgLevel = (int)t.Team.Average(pk => pk.Level);
        int avgSpec = FindClosestBaseSpeciesByBST(avgBST);

        // set minimum pkm, don't modify hordes, respect multi-battle cap, preserve ace/starter at last slot
        int effectiveMin = Math.Min((int)rMinPKM, teamCap);
        if (t.NumPokemon < effectiveMin && t.BattleType != 4)
        {
            var teamList = t.Team.ToList();
            byte[] template = t.Team[lastPKM].Write(t.Item, t.Moves);
            while (teamList.Count < effectiveMin)
            {
                int insertIdx = Math.Max(0, teamList.Count - 1);
                teamList.Insert(insertIdx, new TrainerData6.Pokemon(template, t.Item, t.Moves)
                {
                    Species = (ushort)rSpeciesRand.GetRandomSpecies(avgSpec),
                    Level = (ushort)avgLevel,
                    Item = 0,
                    Moves = [0, 0, 0, 0],
                });
            }
            t.Team = [.. teamList];
            t.NumPokemon = (byte)t.Team.Length;
        }

        // set maximum pkm, don't modify hordes
        if (t.NumPokemon > rMaxPKM && t.BattleType != 4)
        {
            Array.Resize(ref t.Team, (int)rMaxPKM);
            t.NumPokemon = (byte)rMaxPKM;
        }
    }

    private void RandomizeTrainerAIClass(TrainerData6 t, string[] trClass)
    {
        if (rDiffAI)
            t.AI |= 7; // Set first 3 bits, keep any other flag if present

        if (rClass && rModelRestricted.Contains(t.Class) && !rIgnoreClass.Contains(t.Class)) // shuffle classes with 3D models
        {
            int randClass() => (int)(Rand() % rModelRestricted.Length);
            t.Class = rModelRestricted[randClass()];
        }
        else if (
            rClass // Classes selected to be randomized
            && (!rOnlySingles || t.BattleType == 0) // Nonsingles only get changed if rOnlySingles
            && !rIgnoreClass.Contains(t.Class) // Current class isn't a special class
        )
        {
            int randClass() => (int)(Rand() % trClass.Length);
            int rv; do { rv = randClass(); }
            while (rIgnoreClass.Contains(rv) || trClass[rv].StartsWith("[~") || (Main.Config.ORAS && rv is >= 0 and <= 63) || rv is >= 68 and <= 126); // don't allow disallowed classes
            t.Class = rv;
        }
    }

    private void RandomizeTrainerPrizeItem(TrainerData6 t)
    {
        if (rGift && Rand() % 100 < rGiftPercent)
        {
            ushort[] items;
            uint rnd = Rand() % 10;
            if (rnd < 2) // held item
                items = Main.Config.ORAS ? Legal.Pouch_Items_AO : Legal.Pouch_Items_XY;
            else if (rnd < 5) // medicine
                items = Main.Config.ORAS ? Legal.Pouch_Medicine_AO : Legal.Pouch_Medicine_XY;
            else // berry
                items = Legal.Pouch_Berry_XY;
            t.Prize = items[Rand() % items.Length];
        }
        else if (rGift)
        {
            t.Prize = 0;
        }
    }

    private string[] GetTagsORAS()
    {
        string[] tags = Enumerable.Repeat("", trdata.Length).ToArray();
        ImportantTrainers = true;

        // Rival Battles
        TagTrainer(tags, "RIVAL1", 289, 292, 295, 298, 527, 530, 674, 677, 699, 906); // Rival w/ Grass Starter
        TagTrainer(tags, "RIVAL2", 290, 293, 296, 299, 528, 531, 675, 678, 700, 907); // Rival w/ Fire Starter
        TagTrainer(tags, "RIVAL3", 291, 294, 297, 300, 529, 532, 676, 679, 701, 908); // Rival w/ Water Starter

        // Aqua Admins
        TagTrainer(tags, "AQUA1", 178, 231, 266);           // Archie
        TagTrainer(tags, "AQUA2", 683, 684, 685, 686, 687); // Matt
        TagTrainer(tags, "AQUA3", 688, 689, 690);           // Shelly

        // Magma Admins
        TagTrainer(tags, "MAGMA1", 235, 236, 271);           // Maxie
        TagTrainer(tags, "MAGMA2", 694, 695, 696, 697, 698); // Courtney
        TagTrainer(tags, "MAGMA3", 691, 692, 693);           // Tabitha

        // Gym Leaders
        TagTrainer(tags, "GYM1", 561);      // Roxanne
        TagTrainer(tags, "GYM2", 563);      // Brawly
        TagTrainer(tags, "GYM3", 567);      // Wattson
        TagTrainer(tags, "GYM4", 569);      // Flannery
        TagTrainer(tags, "GYM5", 570);      // Norman
        TagTrainer(tags, "GYM6", 571);      // Winona
        TagTrainer(tags, "GYM7", 552);      // Liza & Tate
        TagTrainer(tags, "GYM8", 572, 943); // Wallace

        // Elite Four
        TagTrainer(tags, "ELITE1", 553, 909);             // Sidney
        TagTrainer(tags, "ELITE2", 554, 910);             // Phoebe
        TagTrainer(tags, "ELITE3", 555, 911);             // Glacia
        TagTrainer(tags, "ELITE4", 556, 912);             // Drake
        TagTrainer(tags, "CHAMPION", 557, 680, 913, 942); // Champion Steven

        // Wally
        TagTrainer(tags, "WALLY", 518, 583, 944, 945, 946, 947);

        // Zinnia
        TagTrainer(tags, "LOREKEEPER", 713, 898);

        // Aarune
        TagTrainer(tags, "EXPERT", 856, 857);

        ImportantTrainers = false;
        TagTrainer(tags, "RIVAL1", 1, 4); // Rival w/ Grass Starter
        TagTrainer(tags, "RIVAL2", 2, 5); // Rival w/ Fire Starter
        TagTrainer(tags, "RIVAL3", 3, 6); // Rival w/ Water Starter

        // Gym Trainers (Tagged in order of appearance on Bulbapedia's lists)
        if (rTypeGymTrainers)
        {
            TagTrainer(tags, "GYM1", 562, 22, 667);
            TagTrainer(tags, "GYM2", 60, 56, 59);
            TagTrainer(tags, "GYM3", 34, 568, 614, 35);
            TagTrainer(tags, "GYM4", 81, 824, 83, 615, 823, 613, 85);
            TagTrainer(tags, "GYM5", 63, 67, 64, 68, 65, 69, 66);
            TagTrainer(tags, "GYM6", 115, 517, 516, 118, 730);
            TagTrainer(tags, "GYM7", 157, 226, 320, 159, 225, 158);
            TagTrainer(tags, "GYM8", 647, 342, 594, 646, 338, 339, 340, 341);
        }
        return tags;
    }

    private string[] GetTagsXY()
    {
        string[] tags = Enumerable.Repeat("", trdata.Length).ToArray();
        ImportantTrainers = true;

        // Rival Battles
        TagTrainer(tags, "RIVAL1", 130, 184, 329, 332, 335, 338, 341, 435, 519, 604, 575, 578, 581, 584, 587, 590, 593, 596, 599, 607); // Rival w/ Fire Starter
        TagTrainer(tags, "RIVAL2", 131, 185, 330, 333, 336, 339, 342, 436, 520, 605, 576, 579, 582, 585, 588, 591, 594, 597, 600, 608); // Rival w/ Water Starter
        TagTrainer(tags, "RIVAL3", 132, 186, 331, 334, 337, 340, 343, 437, 521, 606, 577, 580, 583, 586, 589, 592, 595, 598, 601, 609); // Rival w/ Grass Starter

        // Team Flare Admins
        TagTrainer(tags, "FLAREBOSS", 303, 525, 526); // Lysandre
        TagTrainer(tags, "FLARE1", 175, 344);         // Aliana
        TagTrainer(tags, "FLARE2", 350, 351);         // Bryony
        TagTrainer(tags, "FLARE3", 348, 349);         // Celosia
        TagTrainer(tags, "FLARE4", 346, 347);         // Mable
        TagTrainer(tags, "FLARE5", 345);              // Xerosic

        // Gym Leaders
        TagTrainer(tags, "GYM1", 6, 254, 262);       // Viola
        TagTrainer(tags, "GYM2", 76, 261, 279);      // Grant
        TagTrainer(tags, "GYM3", 21, 255, 263, 613); // Korrina
        TagTrainer(tags, "GYM4", 22, 256, 264);      // Ramos
        TagTrainer(tags, "GYM5", 23, 257, 265);      // Clemont
        TagTrainer(tags, "GYM6", 24, 258, 266);      // Valerie
        TagTrainer(tags, "GYM7", 25, 259, 267);      // Olympia
        TagTrainer(tags, "GYM8", 26, 260, 268);      // Wulfric

        // Elite Four
        TagTrainer(tags, "ELITE1", 269, 273, 507); // Malva
        TagTrainer(tags, "ELITE2", 271, 275);      // Siebold
        TagTrainer(tags, "ELITE3", 187, 272);      // Wikstrom
        TagTrainer(tags, "ELITE4", 270, 274);      // Drasna
        TagTrainer(tags, "CHAMPION", 276, 277);    // Champion Diantha

        // Friends
        TagTrainer(tags, "SHAUNA", 321, 322, 323);
        TagTrainer(tags, "TREVOR", 325, 439);
        TagTrainer(tags, "TIERNO", 324, 438, 573);

        // Professor
        TagTrainer(tags, "PROFESSOR", 327, 328);

        // Suspicious Trainer ???
        TagTrainer(tags, "ESSENTIA", 503, 504, 505, 511, 512, 513, 514, 515); // Emma

        // AZ
        TagTrainer(tags, "AZ", 602);

        // Battle Chatelaines
        TagTrainer(tags, "CHATELAINE1", 559); // Nita
        TagTrainer(tags, "CHATELAINE2", 560); // Evelyn
        TagTrainer(tags, "CHATELAINE3", 561); // Dana
        TagTrainer(tags, "CHATELAINE4", 562); // Morgan

        ImportantTrainers = false;
        TagTrainer(tags, "SHAUNA", 137, 138, 139);
        TagTrainer(tags, "GYM3", 188);

        // Gym Trainers (Tagged in order of appearance on Bulbapedia's lists)
        if (rTypeGymTrainers)
        {
            TagTrainer(tags, "GYM1", 39, 40, 48);
            TagTrainer(tags, "GYM2", 64, 63, 106, 105);
            TagTrainer(tags, "GYM3", 83, 147, 84, 146);
            TagTrainer(tags, "GYM4", 123, 121, 124, 122);
            TagTrainer(tags, "GYM5", 461, 462, 463, 464, 465, 466, 28, 29, 30, 467, 468, 469);
            TagTrainer(tags, "GYM6", 245, 250, 248, 243);
            TagTrainer(tags, "GYM7", 170, 171, 172, 365, 366);
            TagTrainer(tags, "GYM8", 169, 32, 168, 31);
        }
        return tags;
    }

    private bool ImportantTrainers;

    // Theme Methods
    private void TagTrainer(string[] trTags, string tag, params int[] ids)
    {
        foreach (int id in ids.Where(id => id < trTags.Length))
            trTags[id] = tag;

        if (!Tags.Contains(tag))
            Tags.Add(tag);

        if (!ImportantTrainers) return;
        foreach (int id in ids)
            rImportant[id] = tag;
    }

    private static Dictionary<int, int[]> MegaDictionary;

    private static int[] GetRandomMega(out int species)
    {
        int rnd = Util.Rand.Next(0, MegaDictionary.Count);
        species = MegaDictionary.Keys.ElementAt(rnd);
        return MegaDictionary.Values.ElementAt(rnd);
    }

    private int GetRandomType(int trainer)
    {
        if (trainer >= 0 && trainer < rTags.Length && rTags[trainer].Length != 0)
            return TagTypes[rTags[trainer]];
        if (!rEnsureMEvo.Contains(trainer))
            return (int)(Rand() % types.Length);
        return mEvoTypes[Rand() % mEvoTypes.Length];
    }

    private static int[] GetMegaEvolvableTypes()
    {
        List<int> MEvoTypes = [];
        foreach (int spec in megaEvos)
        {
            if (!MEvoTypes.Contains(Main.SpeciesStat[spec].Types[0]))
                MEvoTypes.Add(Main.SpeciesStat[spec].Types[0]);
            if (!MEvoTypes.Contains(Main.SpeciesStat[spec].Types[1]))
                MEvoTypes.Add(Main.SpeciesStat[spec].Types[1]);
        }
        MEvoTypes.Sort();
        Console.WriteLine("There are " + MEvoTypes.Count + " Types capable of Mega Evolution.");
        return [.. MEvoTypes];
    }

    private void IsFormClosing(object sender, FormClosingEventArgs e)
    {
        // Handled cleanly by EditorSession.
    }
}
