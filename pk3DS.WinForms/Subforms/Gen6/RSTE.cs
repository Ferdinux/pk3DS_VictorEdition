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

public partial class RSTE : Form
{
    private readonly LearnsetRandomizer learn = new(Main.Config, Main.Config.Learnsets);

    public RSTE(byte[][] trd, byte[][] trp)
    {
        //trclass = trc;
        trdata = trd;
        trpoke = trp;
        Array.Resize(ref specieslist, Main.Config.MaxSpeciesID + 1);
        MegaDictionary = GiftEditor6.GetMegaDictionary(Main.Config);
        rModelRestricted = Main.Config.ORAS ? Legal.Model_AO : Legal.Model_XY;
        rFinalEvo = Legal.FinalEvolutions_6;

        InitializeComponent();
        // String Fetching
        #region Combo Box Arrays
        trpk_pkm = [CB_Pokemon_1_Pokemon, CB_Pokemon_2_Pokemon, CB_Pokemon_3_Pokemon, CB_Pokemon_4_Pokemon, CB_Pokemon_5_Pokemon, CB_Pokemon_6_Pokemon,
        ];
        trpk_lvl = [CB_Pokemon_1_Level,   CB_Pokemon_2_Level,   CB_Pokemon_3_Level,   CB_Pokemon_4_Level,   CB_Pokemon_5_Level,   CB_Pokemon_6_Level,
        ];
        trpk_item = [CB_Pokemon_1_Item,    CB_Pokemon_2_Item,    CB_Pokemon_3_Item,    CB_Pokemon_4_Item,    CB_Pokemon_5_Item,    CB_Pokemon_6_Item,
        ];
        trpk_abil = [CB_Pokemon_1_Ability, CB_Pokemon_2_Ability, CB_Pokemon_3_Ability, CB_Pokemon_4_Ability, CB_Pokemon_5_Ability, CB_Pokemon_6_Ability,
        ];
        trpk_m1 = [CB_Pokemon_1_Move_1,  CB_Pokemon_2_Move_1,  CB_Pokemon_3_Move_1,  CB_Pokemon_4_Move_1,  CB_Pokemon_5_Move_1,  CB_Pokemon_6_Move_1,
        ];
        trpk_m2 = [CB_Pokemon_1_Move_2,  CB_Pokemon_2_Move_2,  CB_Pokemon_3_Move_2,  CB_Pokemon_4_Move_2,  CB_Pokemon_5_Move_2,  CB_Pokemon_6_Move_2,
        ];
        trpk_m3 = [CB_Pokemon_1_Move_3,  CB_Pokemon_2_Move_3,  CB_Pokemon_3_Move_3,  CB_Pokemon_4_Move_3,  CB_Pokemon_5_Move_3,  CB_Pokemon_6_Move_3,
        ];
        trpk_m4 = [CB_Pokemon_1_Move_4,  CB_Pokemon_2_Move_4,  CB_Pokemon_3_Move_4,  CB_Pokemon_4_Move_4,  CB_Pokemon_5_Move_4,  CB_Pokemon_6_Move_4,
        ];
        trpk_IV = [CB_Pokemon_1_IVs,     CB_Pokemon_2_IVs,     CB_Pokemon_3_IVs,     CB_Pokemon_4_IVs,     CB_Pokemon_5_IVs,     CB_Pokemon_6_IVs,
        ];
        trpk_form = [CB_Pokemon_1_Form,    CB_Pokemon_2_Form,    CB_Pokemon_3_Form,    CB_Pokemon_4_Form,    CB_Pokemon_5_Form,    CB_Pokemon_6_Form,
        ];
        trpk_gender = [CB_Pokemon_1_Gender,  CB_Pokemon_2_Gender,  CB_Pokemon_3_Gender,  CB_Pokemon_4_Gender,  CB_Pokemon_5_Gender,  CB_Pokemon_6_Gender,
        ];
        #endregion
        string[] species = Main.Config.GetText(TextName.SpeciesNames);
        AltForms = Main.Config.Personal.GetFormList(species, Main.Config.MaxSpeciesID);
        LoadProtectedTrainers();
        Setup();
    }

    private HashSet<int> protectedTrainers = [];
    private byte[] loadedTrdSnapshot, loadedTrpSnapshot;

    private string ProtectedTrainersDirectory => Path.Combine(Application.StartupPath, "ProtectedTrainers");
    private string LastProtectedPath => TrainerProtectionStore.GetDefaultPath(ProtectedTrainersDirectory, Main.Config);

    private void LoadProtectedTrainers()
    {
        protectedTrainers = TrainerProtectionStore.ReadProtectedFile(LastProtectedPath, trdata.Length - 1);
        UpdateProtectedCountButton();
    }

    private void SaveProtectedTrainers()
    {
        var labels = BuildTrainerLabels();
        TrainerProtectionStore.WriteProtectedFile(LastProtectedPath, protectedTrainers, labels);
        UpdateProtectedCountButton();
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

    private void UpdateProtectedCountButton()
    {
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
        OpenProtectedTrainersDialog(rProtectionOptions);
    }

    internal TrainerProtectionOptions OpenProtectedTrainersDialog(TrainerProtectionOptions currentOpts)
    {
        using var dlg = new ProtectedTrainersForm(
            Main.Config,
            BuildTrainerList(),
            protectedTrainers,
            currentOpts ?? rProtectionOptions,
            trdata,
            trpoke,
            ProtectedTrainersDirectory);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            protectedTrainers = dlg.ProtectedIds;
            rProtectionOptions = dlg.ProtectionOptions.Clone();
            SaveProtectedTrainers();
            if (index > 0)
            {
                bool prevLoading = loading;
                loading = true;
                CHK_ProtectTrainer.Checked = protectedTrainers.Contains(index);
                loading = prevLoading;
            }
        }
        return rProtectionOptions;
    }

    private readonly string[][] AltForms;
    internal static uint Rand() => Util.Random32();
    private bool start = true;
    private bool loading = true;
    private int index = -1;
    #region Global Variables
    private readonly ComboBox[] trpk_pkm;
    private readonly ComboBox[] trpk_lvl;
    private readonly ComboBox[] trpk_item;
    private readonly ComboBox[] trpk_abil;
    private readonly ComboBox[] trpk_m1, trpk_m2, trpk_m3, trpk_m4;
    private readonly ComboBox[] trpk_IV;
    private readonly ComboBox[] trpk_form;
    private readonly ComboBox[] trpk_gender;

    private PictureBox[] pba;

    // Top Level Functions
    //private readonly byte[][] trclass;
    private readonly byte[][] trdata;
    private readonly byte[][] trpoke;
    private readonly string[] abilitylist = Main.Config.GetText(TextName.AbilityNames);
    private readonly string[] movelist = Main.Config.GetText(TextName.MoveNames);
    private readonly string[] itemlist = Main.Config.GetText(TextName.ItemNames);
    private readonly string[] specieslist = Main.Config.GetText(TextName.SpeciesNames);
    private readonly string[] types = Main.Config.GetText(TextName.Types);
    //private readonly string[] forms = Main.Config.GetText(TextName.Forms);
    private string[] trName = Main.Config.GetText(TextName.TrainerNames);
    private readonly string[] trClass = Main.Config.GetText(TextName.TrainerClasses);
    //private readonly string[] trText = Main.Config.GetText(TextName.TrainerText);
    #endregion

    // Ability Loading
    private void RefreshFormAbility(object sender, EventArgs e)
    {
        int i = Array.IndexOf(trpk_form, sender as ComboBox);
        RefreshPKMSlotAbility(i);
    }

    private void RefreshSpeciesAbility(object sender, EventArgs e)
    {
        int i = Array.IndexOf(trpk_pkm, sender as ComboBox);
        FormUtil.SetForms(trpk_pkm[i].SelectedIndex, trpk_form[i], AltForms);
        RefreshPKMSlotAbility(i);
    }

    private void RefreshPKMSlotAbility(int slot)
    {
        int previousAbility = trpk_abil[slot].SelectedIndex;

        int species = trpk_pkm[slot].SelectedIndex;
        int formnum = trpk_form[slot].SelectedIndex;

        int entry = Main.Config.Personal.GetFormIndex(species, formnum);

        trpk_abil[slot].Items.Clear();
        trpk_abil[slot].Items.Add("Any (1 or 2)");
        trpk_abil[slot].Items.Add(abilitylist[Main.SpeciesStat[entry].Abilities[0]] + " (1)");
        trpk_abil[slot].Items.Add(abilitylist[Main.SpeciesStat[entry].Abilities[1]] + " (2)");
        trpk_abil[slot].Items.Add(abilitylist[Main.SpeciesStat[entry].Abilities[2]] + " (H)");

        trpk_abil[slot].SelectedIndex = previousAbility;

        ShowTeams(slot);
    }
    // Set Loading
    private void ChangeTrainerType(object sender, EventArgs e)
    {
        if (start || loading) return;
        int pkm = CB_numPokemon.SelectedIndex;
        {
            for (int i = 0; i < 6; i++) // enable all if the pkm exists
            {
                trpk_pkm[i].Enabled =
                    trpk_gender[i].Enabled =
                        trpk_abil[i].Enabled =
                            trpk_IV[i].Enabled =
                                trpk_lvl[i].Enabled = i < pkm;

                trpk_item[i].Enabled = i < pkm && checkBox_Item.Checked;

                trpk_m1[i].Enabled =
                    trpk_m2[i].Enabled =
                        trpk_m3[i].Enabled =
                            trpk_m4[i].Enabled = i < pkm && checkBox_Moves.Checked;

                if (!trpk_pkm[i].Enabled)
                {
                    trpk_pkm[i].SelectedIndex =
                        trpk_gender[i].SelectedIndex =
                            trpk_form[i].SelectedIndex =
                                trpk_abil[i].SelectedIndex =
                                    trpk_IV[i].SelectedIndex =
                                        trpk_lvl[i].SelectedIndex = 0;
                }
                if (!trpk_item[i].Enabled)
                {
                    trpk_item[i].SelectedIndex = 0;
                }
                if (!trpk_m1[i].Enabled)
                {
                    trpk_m1[i].SelectedIndex =
                        trpk_m2[i].SelectedIndex =
                            trpk_m3[i].SelectedIndex =
                                trpk_m4[i].SelectedIndex = 0;
                }
            }
            for (int i = pkm; i < 6; i++)
                trpk_form[i].Enabled = false;
        }
    }

    // Dumping
    private string GetTRSummary()
    {
        string toret = "======" + Environment.NewLine;

        toret += CB_TrainerID.SelectedIndex + " - " + CB_Trainer_Class.Text[..^6] + " " + CB_TrainerID.Text[..^6] + Environment.NewLine;
        toret += "======" + Environment.NewLine;
        int pkm = CB_numPokemon.SelectedIndex;
        toret += "Pokemon: " + pkm + Environment.NewLine;
        for (int i = 0; i < pkm; i++)
        {
            toret += trpk_pkm[i].Text + " (Lv. " + trpk_lvl[i].SelectedIndex + ") ";
            if (trpk_item[i].SelectedIndex > 0)
                toret += "@" + trpk_item[i].Text;
            if (trpk_abil[i].SelectedIndex != 0)
            {
                string abil = trpk_abil[i].Text;
                abil = abil[..^4];
                toret += " (Ability: " + abil + ")";
            }
            if (checkBox_Moves.Checked)
            {
                toret += " (Moves: ";
                if (trpk_m1[i].SelectedIndex > 0) toret += trpk_m1[i].Text;
                if (trpk_m2[i].SelectedIndex > 0) toret += " / " + trpk_m2[i].Text;
                if (trpk_m3[i].SelectedIndex > 0) toret += " / " + trpk_m3[i].Text;
                if (trpk_m4[i].SelectedIndex > 0) toret += " / " + trpk_m4[i].Text;
                toret += ")";
            }
            toret += " IVs: All " + (Convert.ToInt32(trpk_IV[i].SelectedIndex) / 8);
            toret += Environment.NewLine;
        }
        toret += Environment.NewLine;
        return toret;
    }

    private bool dumping;

    private void B_Dump_Click(object sender, EventArgs e)
    {
        string toret = ""; dumping = true;
        for (int i = 1; i < CB_TrainerID.Items.Count; i++)
        {
            CB_TrainerID.SelectedIndex = i;
            string tdata = GetTRSummary();
            toret += tdata;
        }
        var sfd = new SaveFileDialog { FileName = "Battles.txt", Filter = "Text File|*.txt" };

        SystemSounds.Asterisk.Play();
        if (sfd.ShowDialog() == DialogResult.OK)
        {
            string path = sfd.FileName;
            File.WriteAllText(path, toret, Encoding.Unicode);
        }
        dumping = false;
    }

    // Change Read/Write
    private TrainerData6 tr;

    private void ChangeTrainerIndex(object sender, EventArgs e)
    {
        if (!dumping && index > -1) WriteFile();
        ReadFile(); // Load the new file.
    }

    private void ReadFile()
    {
        if (start) return;
        index = CB_TrainerID.SelectedIndex;
        loading = true;

        if (index == 0) return;

        tabControl1.Enabled = true;
        byte[] trd = trdata[index];
        byte[] trp = trpoke[index];
        tr = new TrainerData6(trd, trp, Main.Config.ORAS);

        // Load Trainer Data
        CB_Trainer_Class.SelectedIndex = tr.Class;
        checkBox_Item.Checked = tr.Item;
        checkBox_Moves.Checked = tr.Moves;
        CB_Battle_Type.SelectedIndex = tr.BattleType;
        CB_numPokemon.SelectedIndex = tr.NumPokemon;
        CB_Item_1.SelectedIndex = tr.Items[0];
        CB_Item_2.SelectedIndex = tr.Items[1];
        CB_Item_3.SelectedIndex = tr.Items[2];
        CB_Item_4.SelectedIndex = tr.Items[3];
        CB_AI.SelectedIndex = tr.AI;
        checkBox_Healer.Checked = tr.Healer;
        CB_Money.SelectedIndex = tr.Money;
        CB_Prize.SelectedIndex = tr.Prize;

        // Load Pokemon Data
        for (int i = 0; i < tr.NumPokemon; i++)
        {
            trpk_IV[i].SelectedIndex = tr.Team[i].IVs;
            trpk_lvl[i].SelectedIndex = tr.Team[i].Level;
            trpk_pkm[i].SelectedIndex = tr.Team[i].Species;
            FormUtil.SetForms(tr.Team[i].Species, trpk_form[i], AltForms);
            trpk_form[i].SelectedIndex = tr.Team[i].Form % trpk_form[i].Items.Count; // stupid X/Y buggy edge cases (220 / 222)
            RefreshPKMSlotAbility(i); // Repopulate Abilities

            trpk_abil[i].SelectedIndex = tr.Team[i].Ability;
            trpk_gender[i].SelectedIndex = tr.Team[i].Gender;

            trpk_item[i].SelectedIndex = tr.Team[i].Item;
            trpk_m1[i].SelectedIndex = tr.Team[i].Moves[0];
            trpk_m2[i].SelectedIndex = tr.Team[i].Moves[1];
            trpk_m3[i].SelectedIndex = tr.Team[i].Moves[2];
            trpk_m4[i].SelectedIndex = tr.Team[i].Moves[3];
        }
        loading = false;
        ChangeTrainerType(null, null); // Prompt cleaning update of PKM fields

        // Refresh Team View
        loading = true;
        CHK_ProtectTrainer.Checked = protectedTrainers.Contains(index);
        loading = false;
        loadedTrdSnapshot = tr.Write();
        loadedTrpSnapshot = tr.WriteTeam();

        if (!loading)
        {
            for (int i = 0; i < 6; i++) ShowTeams(i);
            // showText(); // Commented out for now, have to figure out how text is assigned.
        }
    }

    private void WriteFile()
    {
        if (index <= 0 || tr == null)
            return;
        // Set Trainer Data
        tr.Moves = checkBox_Moves.Checked;
        tr.Item = checkBox_Item.Checked;
        tr.Class = CB_Trainer_Class.SelectedIndex;
        tr.BattleType = (byte)CB_Battle_Type.SelectedIndex;
        tr.NumPokemon = (byte)CB_numPokemon.SelectedIndex;
        if (tr.NumPokemon == 0)
            tr.NumPokemon = 1; // No empty teams!
        tr.Items[0] = (ushort)CB_Item_1.SelectedIndex;
        tr.Items[1] = (ushort)CB_Item_2.SelectedIndex;
        tr.Items[2] = (ushort)CB_Item_3.SelectedIndex;
        tr.Items[3] = (ushort)CB_Item_4.SelectedIndex;
        tr.AI = (byte)CB_AI.SelectedIndex;
        tr.Healer = checkBox_Healer.Checked;
        tr.Money = (byte)CB_Money.SelectedIndex;
        tr.Prize = (ushort)CB_Prize.SelectedIndex;

        // Set Pokemon Data
        Array.Resize(ref tr.Team, tr.NumPokemon);
        for (int i = 0; i < tr.NumPokemon; i++)
        {
            tr.Team[i] ??= new TrainerData6.Pokemon(new byte[100], false, false);
            tr.Team[i].IVs = (byte)trpk_IV[i].SelectedIndex;
            tr.Team[i].Ability = trpk_abil[i].SelectedIndex;
            tr.Team[i].Gender = trpk_gender[i].SelectedIndex;
            tr.Team[i].Level = (ushort)trpk_lvl[i].SelectedIndex;
            tr.Team[i].Species = (ushort)trpk_pkm[i].SelectedIndex;
            tr.Team[i].Form = (ushort)trpk_form[i].SelectedIndex;
            tr.Team[i].Item = (ushort)trpk_item[i].SelectedIndex;

            tr.Team[i].Moves[0] = (ushort)trpk_m1[i].SelectedIndex;
            tr.Team[i].Moves[1] = (ushort)trpk_m2[i].SelectedIndex;
            tr.Team[i].Moves[2] = (ushort)trpk_m3[i].SelectedIndex;
            tr.Team[i].Moves[3] = (ushort)trpk_m4[i].SelectedIndex;
        }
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

    // Image Displays
    private void ChangeTeam(object sender, EventArgs e)
    {
        if (loading) return;

        int gendSlot = Array.IndexOf(trpk_gender, sender as ComboBox);
        int itemSlot = Array.IndexOf(trpk_item, sender as ComboBox);
        ShowTeams(gendSlot < 0 ? itemSlot : gendSlot);
    }

    private void ShowTeams(int i)
    {
        if (tr == null) return;
        if (i >= tr.Team.Length) { pba[i].Image = null; return; }
        Bitmap rawImg = WinFormsUtil.GetSprite(tr.Team[i].Species, tr.Team[i].Form, tr.Team[i].Gender, tr.Team[i].Item, Main.Config);
        pba[i].Image = WinFormsUtil.ScaleImage(rawImg, 2);
    }

    //private void ShowText()
    //{
    //    if (index * 2 >= trText.Length) return;
    //    TB_Text1.Text = trText[index * 2];
    //    TB_Text2.Text = trText[(index * 2) + 1];
    //}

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
        abilitylist[0] = itemlist[0] = movelist[0] = "";
        pba = [PB_Team1, PB_Team2, PB_Team3, PB_Team4, PB_Team5, PB_Team6];

        for (int i = 0; i < 6; i++)
        {
            trpk_pkm[i].Items.Clear();
            trpk_pkm[i].Items.AddRange(specieslist);

            trpk_m1[i].Items.Clear();
            trpk_m2[i].Items.Clear();
            trpk_m3[i].Items.Clear();
            trpk_m4[i].Items.Clear();
            foreach (string s in movelist)
            {
                trpk_m1[i].Items.Add(s);
                trpk_m2[i].Items.Add(s);
                trpk_m3[i].Items.Add(s);
                trpk_m4[i].Items.Add(s);
            }

            trpk_item[i].Items.Clear();
            trpk_item[i].Items.AddRange(itemlist);

            trpk_lvl[i].Items.Clear();
            for (int z = 0; z <= 100; z++)
                trpk_lvl[i].Items.Add(z.ToString());

            trpk_IV[i].Items.Clear();
            for (int z = 0; z < 256; z++)
                trpk_IV[i].Items.Add(z.ToString());

            trpk_gender[i].Items.Clear();
            trpk_gender[i].Items.Add("- / Genderless/Random");
            trpk_gender[i].Items.Add("♂ / Male");
            trpk_gender[i].Items.Add("♀ / Female");

            trpk_form[i].Items.Add("");

            trpk_pkm[i].SelectedIndex = 0;
        }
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
            ? [15, 18, 80, 208, 254, 260, 302, 319, 323, 334, 362, 373, 376, 380, 381, 428, 475, 531, 719, 3, 6, 9, 65, 94, 115, 127, 130, 142, 150, 181, 212, 214, 229, 248, 257, 282, 303, 306, 308, 310, 354, 359, 445, 448, 460,
            ]
            : [3, 6, 9, 65, 94, 115, 127, 130, 142, 150, 181, 212, 214, 229, 248, 257, 282, 303, 306, 308, 310, 354, 359, 445, 448, 460,
            ];

        CB_TrainerID.SelectedIndex = 1;
        start = false;
        ReadFile();
    }

    public static bool rPKM, rSmart, rLevel, rMove, rMetronome, rNoMove, rForceHighPower, rAbility, rDiffAI,
        rDiffIV, rClass, rGift, rItem, rDoRand, rRandomMegas, rGymE4Only,
        rTypeTheme, rTypeGymTrainers, rOnlySingles, rDMG, rSTAB, rRivalCarriesStarter;

    public static bool rNoFixedDamage;
    public static TrainerProtectionOptions rProtectionOptions = new();
    public static TrainerHeldItemOptions rHeldItemOptions = new();
    public static TrainerTeamRulesOptions rTeamRules = new();
    internal static bool[] rThemedClasses = [];
    private static string[] rTags;
    private static int[] megaEvos;
    public static int[] rIgnoreClass, rEnsureMEvo;
    public static int rDMGCount, rSTABCount;
    private int[] mEvoTypes;
    private static int[] rModelRestricted;
    public static int[] rFinalEvo;
    private string[] rImportant;
    private readonly List<string> Tags = [];
    private readonly Dictionary<string, int> TagTypes = [];
    public static int[] sL; // Random Species List
    public static decimal rGiftPercent, rLevelMultiplier, rMinPKM, rMaxPKM, rForceHighPowerLevel;

    private void B_Randomize_Click(object sender, EventArgs e)
    {
        WriteFile();
        rPKM = rMove = rMetronome = rAbility = rDiffAI = rDiffIV = rClass = rGift = rItem = rDoRand = false; // init to false
        rGiftPercent = 0;
        using var cfg = new TrainerRand(() => protectedTrainers.Count, opts => OpenProtectedTrainersDialog(opts));
        cfg.ShowDialog(this);
        if (rDoRand)
            Randomize();
    }

    private void Randomize()
    {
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

        // Fetch Move Stats for more difficult randomization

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

        foreach (int t1 in rEnsureMEvo.Where(t1 => rTags[t1].Length != 0 && !TagTypes.ContainsKey(rTags[t1])))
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

        CB_TrainerID.SelectedIndex = 0; // fake a writeback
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
        CB_TrainerID.SelectedIndex = 1;
        WinFormsUtil.Alert("Randomized all Trainers according to specification!", "Press the Dump to .TXT button to view the new Trainer information!");
    }

    private static void AddIndependentPokemonGen6(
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

    private static void RandomizeTeam(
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

    private static void SetMinMaxPKM(TrainerData6 t, int teamCap)
    {
        int lastPKM = Math.Max(t.NumPokemon - 1, 0); // 0,1-6 => 0-5 (never is 0)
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

    private static void RandomizeTrainerAIClass(TrainerData6 t, string[] trClass)
    {
        if (rDiffAI)
            t.AI |= 7; // Set first 3 bits, keep any other flag if present

        if (rClass && rModelRestricted.Contains(t.Class) && !rIgnoreClass.Contains(t.Class)) // shuffle classes with 3D models
        {
            int randClass() => (int)(Rand() % rModelRestricted.Length);
            t.Class = rModelRestricted[randClass()];
        }
        else
        if (
            rClass // Classes selected to be randomized
            && (!rOnlySingles || t.BattleType == 0) //  Nonsingles only get changed if rOnlySingles
            && !rIgnoreClass.Contains(t.Class) // Current class isn't a special class
        )
        {
            int randClass() => (int)(Rand() % trClass.Length);
            int rv; do { rv = randClass(); }
            while (rIgnoreClass.Contains(rv) || trClass[rv].StartsWith("[~") || (Main.Config.ORAS && rv is >= 0 and <= 63) || rv is >= 68 and <= 126); // don't allow disallowed classes
            t.Class = rv;
        }
    }

    private static void RandomizeTrainerPrizeItem(TrainerData6 t)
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
    public static SpeciesRandomizer rSpeciesRand;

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
        if (rTags[trainer].Length != 0)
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
        WriteFile();
    }

    private void GotoParty(object sender, EventArgs e)
    {
        // When sprite is clicked, jump to that Pokémon.
        tabControl1.SelectedIndex = 1 + Array.IndexOf([PB_Team1, PB_Team2, PB_Team3, PB_Team4, PB_Team5, PB_Team6], sender as PictureBox);
    }
}