using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Windows.Forms;
using pk3DS.Core;
using pk3DS.Core.Randomizers;
using pk3DS.Core.Structures;
using pk3DS.WinForms.Properties;

namespace pk3DS.WinForms;

public partial class EvolutionEditor6 : Form
{
    public EvolutionEditor6(byte[][] infiles)
    {
        files = infiles;
        InitializeComponent();

        specieslist[0] = movelist[0] = itemlist[0] = "";
        Array.Resize(ref specieslist, Main.Config.MaxSpeciesID + 1);

        string[] evolutionMethods =
        [
            "",
            "Level Up with Friendship",
            "Level Up at Morning with Friendship",
            "Level Up at Night with Friendship",
            "Level Up",
            "Trade",
            "Trade with Held Item",
            $"Trade for opposite {specieslist[588]}/{specieslist[616]}", // Shelmet&Karrablast
            "Used Item",
            "Level Up (Attack > Defense)",
            "Level Up (Attack = Defense)",
            "Level Up (Attack < Defense)",
            "Level Up (Random < 5)",
            "Level Up (Random > 5)",
            $"Level Up ({specieslist[291]})", // Ninjask
            $"Level Up ({specieslist[292]})", // Shedinja
            "Level Up (Beauty)",
            "Used Item (Male)", // Kirlia->Gallade
            "Used Item (Female)", // Snorunt->Froslass
            "Level Up with Held Item (Day)",
            "Level Up with Held Item (Night)",
            "Level Up with Move",
            "Level Up with Party",
            "Level Up Male",
            "Level Up Female",
            "Level Up at Electric",
            "Level Up at Forest",
            "Level Up at Cold",
            "Level Up with 3DS Upside Down",
            "Level Up with 50 Affection + MoveType",
            $"{typelist[16]} Type in Party",
            "Overworld Rain",
            "Level Up (@) at Morning",
            "Level Up (@) at Night",
            "Level Up Female (SetForm 1)",
        ];
        methodNames = evolutionMethods;

        mb = [CB_M1, CB_M2, CB_M3, CB_M4, CB_M5, CB_M6, CB_M7, CB_M8];
        pb = [CB_P1, CB_P2, CB_P3, CB_P4, CB_P5, CB_P6, CB_P7, CB_P8];
        rb = [CB_I1, CB_I2, CB_I3, CB_I4, CB_I5, CB_I6, CB_I7, CB_I8];
        pic = [PB_1, PB_2, PB_3, PB_4, PB_5, PB_6, PB_7, PB_8];

        foreach (ComboBox cb in mb) { cb.Items.AddRange(evolutionMethods); }
        foreach (ComboBox cb in rb) { cb.Items.AddRange(specieslist); }

        CB_Species.Items.Clear();
        CB_Species.Items.AddRange(specieslist);

        CB_Species.SelectedIndex = 1;
        RandSettings.GetFormSettings(this, GB_Randomizer.Controls);
        RandSettings.GetFormSettings(this, GB_EvoTweaks.Controls);
        UpdateTweakControlsEnabled();
        InitTweakToolTips();

        origFiles = EditorSession.CloneFiles(files);
        session = EditorSession.AttachBar(
            this,
            hasChanges: HasUnsavedChanges,
            onSave: () =>
            {
                SetList();
                if (pendingFriendshipThreshold.HasValue)
                    new EvolutionRandomizer(Main.Config, []).ApplyFriendshipThresholdPatch(Main.ExeFSPath, pendingFriendshipThreshold.Value);
            },
            onReset: ResetData,
            onDiscard: () =>
            {
                EditorSession.RestoreFiles(files, origFiles);
                pendingFriendshipThreshold = null;
            },
            onBeforeClose: () =>
            {
                RandSettings.SetFormSettings(this, GB_Randomizer.Controls);
                RandSettings.SetFormSettings(this, GB_EvoTweaks.Controls);
            },
            saveTargetDescription: "Writes updated evolution tables to the ROM (and patches ExeFS code.bin if Lower Friendship tweak was applied).");
    }

    private readonly EditorSession session;
    private readonly byte[][] origFiles;
    private int? pendingFriendshipThreshold;

    private bool HasUnsavedChanges()
    {
        SetList();
        return !EditorSession.FilesEqual(files, origFiles) || pendingFriendshipThreshold.HasValue;
    }

    private void ResetData()
    {
        EditorSession.RestoreFiles(files, origFiles);
        pendingFriendshipThreshold = null;
        entry = -1;
        GetList();
    }

    private ToolTip tweakToolTip;
    private readonly string[] methodNames;

    private void InitTweakToolTips()
    {
        tweakToolTip = new ToolTip
        {
            AutoPopDelay = 12000,
            InitialDelay = 300,
            ReshowDelay = 150,
            ShowAlways = true,
        };
        Disposed += (_, _) => tweakToolTip.Dispose();

        string impTip = "Replaces pure Trade evolutions with Level Up at the chosen level (default: 37), Trade+Item with Level Up Holding Item (Day & Night), Slowpoke -> Slowking with Water Stone, and Karrablast/Shelmet with Party co-evolution.";
        tweakToolTip.SetToolTip(CHK_ImpossibleEvos, impTip);
        tweakToolTip.SetToolTip(NUD_TradeEvoLevel, "Target level for pure Trade evolutions when converting to Level Up (default: 37).");

        string moveTip = "Replaces Level Up with Move evolutions (e.g., Piloswine, Yanma, Lickitung) with pure Level Up at the level the move appears in that Pokémon's learnset, or this fallback level (default: 45) if the move is at Lv. 1 or missing.";
        tweakToolTip.SetToolTip(CHK_FixMoveEvos, moveTip);
        tweakToolTip.SetToolTip(NUD_MoveEvoFallback, "Fallback level used for Move-Based evolutions when the move is learned at Lv. 1 or missing from the learnset (default: 45).");

        string capTip = "Caps final evolution levels at this value (and intermediate 3-stage evolutions at 75% of this value, e.g., Lv. 30 / Lv. 40).";
        tweakToolTip.SetToolTip(CHK_CapEvoLevels, capTip);
        tweakToolTip.SetToolTip(NUD_MaxEvoLevel, capTip);

        string friendTip = "Patches ExeFS code.bin so Friendship evolutions require this value (1-255, default: 160 instead of 220). Re-applying adjusts any previously patched threshold.";
        tweakToolTip.SetToolTip(CHK_LowerFriendship, friendTip);
        tweakToolTip.SetToolTip(NUD_FriendshipThreshold, friendTip);

        tweakToolTip.SetToolTip(CHK_FixInkay, "Changes Inkay's upside-down 3DS requirement to standard Level Up at Lv. 30 (works cleanly on emulators).");
        tweakToolTip.SetToolTip(CHK_FixPartyEvos, "Replaces Level Up with Party Species (e.g., Mantyke, or Karrablast/Shelmet after Trade fix) with pure Level Up at Lv. 35.");
        tweakToolTip.SetToolTip(CHK_RemoveDayNight, "Paired Day/Night evolutions (e.g., Espeon/Umbreon) use Sun/Moon Stones; single Day/Night evolutions become anytime; Item Day/Night works anytime.");
        tweakToolTip.SetToolTip(B_PreviewTweaks, "Simulates selected tweaks in memory (no files modified) and lists every affected Pokémon.");
        tweakToolTip.SetToolTip(B_ApplyTweaks, "Applies all checked tweaks to evolutions (and patches ExeFS code.bin if Lower Friendship is checked).");
    }

    private void UpdateTweakControlsEnabled()
    {
        NUD_TradeEvoLevel.Enabled = CHK_ImpossibleEvos.Checked;
        CHK_FixMoveEvos.Enabled = CHK_ImpossibleEvos.Checked;
        NUD_MoveEvoFallback.Enabled = CHK_ImpossibleEvos.Checked && CHK_FixMoveEvos.Checked;
        NUD_MaxEvoLevel.Enabled = CHK_CapEvoLevels.Checked;
        NUD_FriendshipThreshold.Enabled = CHK_LowerFriendship.Checked;
    }

    private void CHK_EvoTweaks_Changed(object sender, EventArgs e) => UpdateTweakControlsEnabled();

    private readonly byte[][] files;
    private readonly ComboBox[] pb;
    private readonly ComboBox[] rb;
    private readonly ComboBox[] mb;
    private readonly PictureBox[] pic;
    private int entry = -1;
    private readonly string[] specieslist = Main.Config.GetText(TextName.SpeciesNames);
    private readonly string[] movelist = Main.Config.GetText(TextName.MoveNames);
    private readonly string[] itemlist = Main.Config.GetText(TextName.ItemNames);
    private readonly string[] typelist = Main.Config.GetText(TextName.Types);
    private bool dumping;
    private EvolutionSet6 evo = new(new byte[EvolutionSet6.SIZE]);

    private void GetList()
    {
        entry = Array.IndexOf(specieslist, CB_Species.Text);
        byte[] input = files[entry];
        if (input.Length != EvolutionSet6.SIZE)
            return; // error
        evo = new EvolutionSet6(input);

        for (int i = 0; i < evo.PossibleEvolutions.Length; i++)
        {
            if (evo.PossibleEvolutions[i].Method > 34) return; // Invalid!

            mb[i].SelectedIndex = evo.PossibleEvolutions[i].Method; // Which will trigger the params cb to reload the valid params list
            pb[i].SelectedIndex = evo.PossibleEvolutions[i].Argument;
            rb[i].SelectedIndex = evo.PossibleEvolutions[i].Species;
        }
    }

    private void SetList()
    {
        if (entry < 1 || dumping) return;

        for (int i = 0; i < 8; i++)
        {
            evo.PossibleEvolutions[i].Method = mb[i].SelectedIndex;
            evo.PossibleEvolutions[i].Argument = pb[i].SelectedIndex;
            evo.PossibleEvolutions[i].Species = rb[i].SelectedIndex;
        }
        files[entry] = evo.Write();
    }

    private void ChangeEntry(object sender, EventArgs e)
    {
        SetList();
        GetList();
    }

    private void B_RandAll_Click(object sender, EventArgs e)
    {
        SetList();
        // Set up advanced randomization options
        var evos = files.Select(z => new EvolutionSet6(z)).ToArray();
        var evoRand = new EvolutionRandomizer(Main.Config, evos)
        {
            Randomizer =
            {
                rBST = CHK_BST.Checked,
                rEXP = CHK_Exp.Checked,
                rType = CHK_Type.Checked,
                L = CHK_L.Checked,
                E = CHK_E.Checked,
            },
        };
        evoRand.Randomizer.Initialize();
        evoRand.Execute();
        evos.Select(z => z.Write()).ToArray().CopyTo(files, 0);
        GetList();
    }

    private EvolutionTweakOptions BuildTweakOptions() => new()
    {
        RemoveImpossibleEvolutions = CHK_ImpossibleEvos.Checked,
        TradeEvolutionLevel = (int)NUD_TradeEvoLevel.Value,
        FixMoveBasedEvolutions = CHK_ImpossibleEvos.Checked && CHK_FixMoveEvos.Checked,
        MoveEvoFallbackLevel = (int)NUD_MoveEvoFallback.Value,
        CapEvolutionLevels = CHK_CapEvoLevels.Checked,
        MaxEvolutionLevel = (int)NUD_MaxEvoLevel.Value,
        LowerFriendshipTo160 = CHK_LowerFriendship.Checked,
        FriendshipThreshold = (int)NUD_FriendshipThreshold.Value,
        DeferCodeBinPatch = true,
        FixInkayEvolution = CHK_FixInkay.Checked,
        FixPartySpeciesEvolutions = CHK_FixPartyEvos.Checked,
        RemoveDayNightRestrictions = CHK_RemoveDayNight.Checked,
    };

    private void B_PreviewTweaks_Click(object sender, EventArgs e)
    {
        SetList();
        var evos = files.Select(z => new EvolutionSet6(z)).ToArray();
        var evoRand = new EvolutionRandomizer(Main.Config, evos);
        var opts = BuildTweakOptions();
        var preview = evoRand.PreviewTweaks(opts, Main.ExeFSPath, specieslist, methodNames, itemlist, movelist, typelist);

        using var dlg = new EvolutionTweaksPreviewForm(preview, speciesIdx =>
        {
            if (speciesIdx > 0 && speciesIdx < CB_Species.Items.Count)
                CB_Species.SelectedIndex = speciesIdx;
        });
        dlg.ShowDialog(this);
    }

    private void B_ApplyTweaks_Click(object sender, EventArgs e)
    {
        SetList();
        var evos = files.Select(z => new EvolutionSet6(z)).ToArray();
        var evoRand = new EvolutionRandomizer(Main.Config, evos);
        var opts = BuildTweakOptions();

        evoRand.ExecuteTweaks(opts, Main.ExeFSPath);
        evos.Select(z => z.Write()).ToArray().CopyTo(files, 0);

        if (opts.LowerFriendshipTo160)
        {
            int target = Math.Clamp(opts.FriendshipThreshold, 1, 255);
            var (found, currentVal, _) = evoRand.InspectFriendshipThreshold(Main.ExeFSPath, target);
            if (found && currentVal != target)
                pendingFriendshipThreshold = target;
            else
                pendingFriendshipThreshold = null;
        }
        else
        {
            pendingFriendshipThreshold = null;
        }

        GetList();
    }

    private void B_EveryLevel_Click(object sender, EventArgs e)
    {
        SetList();
        var evos = files.Select(z => new EvolutionSet6(z)).ToArray();
        var evoRand = new EvolutionRandomizer(Main.Config, evos)
        {
            Randomizer =
            {
                rBST = CHK_BST.Checked,
                rEXP = CHK_Exp.Checked,
                rType = CHK_Type.Checked,
                L = CHK_L.Checked,
                E = CHK_E.Checked,
            },
        };
        evoRand.Randomizer.Initialize();
        evoRand.ExecuteEvolveEveryLevel();
        evoRand.Execute(); // randomize right after
        evos.Select(z => z.Write()).ToArray().CopyTo(files, 0);
        GetList();
        SystemSounds.Asterisk.Play();
    }

    private void B_Dump_Click(object sender, EventArgs e)
    {
        if (DialogResult.Yes != WinFormsUtil.Prompt(MessageBoxButtons.YesNo, "Dump all Evolutions to Text File?"))
            return;

        dumping = true;
        string result = "";
        for (int i = 0; i < CB_Species.Items.Count; i++)
        {
            CB_Species.SelectedIndex = i; // Get new Species
            result += "======" + Environment.NewLine + entry + " " + CB_Species.Text + Environment.NewLine + "======" + Environment.NewLine;
            for (int j = 0; j < 8; j++)
            {
                int methodval = mb[j].SelectedIndex;
                // int param = pb[j].SelectedIndex;
                int poke = rb[j].SelectedIndex;
                if (poke > 0 && methodval > 0)
                    result += mb[j].Text + (pb[j].Visible ? " [" + pb[j].Text + "]" : "") + " into " + rb[j].Text + Environment.NewLine;
            }

            result += Environment.NewLine;
        }
        var sfd = new SaveFileDialog { FileName = "Evolutions.txt", Filter = "Text File|*.txt" };

        SystemSounds.Asterisk.Play();
        if (sfd.ShowDialog() == DialogResult.OK)
        {
            string path = sfd.FileName;
            File.WriteAllText(path, result, Encoding.Unicode);
        }
        dumping = false;
    }

    private void Form_Closing(object sender, FormClosingEventArgs e)
    {
        // Handled cleanly by EditorSession.
    }

    private void ChangeMethod(object sender, EventArgs e)
    {
        int op = Array.IndexOf(mb, sender as ComboBox);
        ushort[] methodCase =
        [
            0,0,0,0,1,0,2,0,2,1,1,1,1,1,1,1,5,2,2,2,2,3,4,1,1,0,0,0, // 27, Past Methods
            // New Methods
            1, // 28 - Dark Type Party
            6, // 29 - Affection + MoveType
            1, // 30 - UpsideDown 3DS
            1, // 31 - Overworld Rain
            1, // 32 - Level @ Day
            1, // 33 - Level @ Night
            1, // 34 - Gender Branch
        ];

        pb[op].Visible = pic[op].Visible = rb[op].Visible = mb[op].SelectedIndex > 0;

        pb[op].Items.Clear();
        int cv = methodCase[mb[op].SelectedIndex];
        switch (cv)
        {
            case 0: // No Parameter Required
            { pb[op].Visible = false; pb[op].Items.Add(""); break; }
            case 1: // Level
            { for (int i = 0; i <= 100; i++) pb[op].Items.Add(i.ToString()); break; }
            case 2: // Items
            { pb[op].Items.AddRange(itemlist); break; }
            case 3: // Moves
            { pb[op].Items.AddRange(movelist); break; }
            case 4: // Species
            { pb[op].Items.AddRange(specieslist); break; }
            case 5: // 0-255 (Beauty)
            { for (int i = 0; i <= 255; i++) pb[op].Items.Add(i.ToString()); break; }
            case 6:
            { pb[op].Items.AddRange(typelist); break; }
        }
        pb[op].SelectedIndex = 0;
    }

    private void ChangeInto(object sender, EventArgs e)
    {
        if (sender is not ComboBox cb)
            return;
        pic[Array.IndexOf(rb, cb)].Image = (Bitmap)Resources.ResourceManager.GetObject("_" + Array.IndexOf(specieslist, cb.Text));
    }
}