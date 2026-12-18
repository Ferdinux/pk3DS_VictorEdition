using pk3DS.Core;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public partial class StarterEditor6 : Form
{
    public StarterEditor6()
    {
        specieslist[0] = "---";
        Array.Resize(ref specieslist, Main.Config.MaxSpeciesID + 1);

        if (!File.Exists(CROPath))
        {
            WinFormsUtil.Error("CRO does not exist! Closing.", CROPath);
            Close();
            return;
        }
        if (!File.Exists(FieldPath))
        {
            WinFormsUtil.Error("CRO does not exist! Closing.", FieldPath);
            Close();
            return;
        }
        InitializeComponent();

        // 2 sets of Starters for X/Y
        // 4 sets of Starters for OR/AS
        Choices =
        [
            [CB_G1_0, CB_G1_1, CB_G1_2],
            [CB_G2_0, CB_G2_1, CB_G2_2],
            [CB_G3_0, CB_G3_1, CB_G3_2],
            [CB_G4_0, CB_G4_1, CB_G4_2],
        ];
        Previews =
        [
            [PB_G1_0, PB_G1_1, PB_G1_2],
            [PB_G2_0, PB_G2_1, PB_G2_2],
            [PB_G3_0, PB_G3_1, PB_G3_2],
            [PB_G4_0, PB_G4_1, PB_G4_2],
        ];
        Labels = [L_Set1, L_Set2, L_Set3, L_Set4];

        Width = Main.Config.ORAS ? Width : (Width / 2) + 2;
        CB_TypeMode.SelectedIndex = 0;
        CB_HeldItem.SelectedIndex = 0;
        LoadData();
        origData = EditorSession.CloneBytes(Data);
        origFieldData = EditorSession.CloneBytes(FieldData);
        RandSettings.GetFormSettings(this, groupBox1.Controls);

        var tip = new ToolTip();
        Disposed += (_, _) => tip.Dispose();
        tip.SetToolTip(CHK_TwoEvos, "Restricts starter choices to base-stage Pokémon belonging to a 3-stage evolutionary line.");
        tip.SetToolTip(CB_TypeMode, "Any: unrestricted types. F/W/G: Grass/Fire/Water slots. Any Triangle: picks 3 types forming a weakness cycle. Unique: no shared types per trio.");
        tip.SetToolTip(CB_HeldItem, "Sets held items on starter Gift entries inside DllField.cro while staying synced with DllPoke3Select.cro.");
        tip.SetToolTip(CHK_BSTRange, "Restricts starter Base Stat Total between the Min and Max values.");
        tip.SetToolTip(NUD_MinBST, "Minimum Base Stat Total for eligible starters.");
        tip.SetToolTip(NUD_MaxBST, "Maximum Base Stat Total for eligible starters.");

        var resetBtn = new Button
        {
            Name = "B_SessionReset",
            Text = "Reset",
            Size = new Size(B_Randomize.Width, B_Cancel.Height),
            Location = new Point(B_Randomize.Left, B_Cancel.Top),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
            UseVisualStyleBackColor = true,
        };
        Controls.Add(resetBtn);
        session = EditorSession.AttachExisting(
            this,
            B_Save,
            B_Cancel,
            resetBtn,
            hasChanges: HasUnsavedChanges,
            onSave: SaveData,
            onReset: ResetData,
            onDiscard: () =>
            {
                EditorSession.RestoreBytes(Data, origData);
                EditorSession.RestoreBytes(FieldData, origFieldData);
            },
            onBeforeClose: () => RandSettings.SetFormSettings(this, groupBox1.Controls),
            saveTargetDescription: "Writes updated Starter Pokémon (and any starter held items) to DllPoke3Select.cro and DllField.cro.",
            wireResetClick: true);
    }

    private readonly EditorSession session;
    private byte[] origData;
    private byte[] origFieldData;

    private readonly string CROPath = Path.Combine(Main.RomFSPath, "DllPoke3Select.cro");
    private readonly string FieldPath = Path.Combine(Main.RomFSPath, "DllField.cro");
    private readonly string[] specieslist = Main.Config.GetText(TextName.SpeciesNames);
    private readonly ComboBox[][] Choices;
    private readonly PictureBox[][] Previews;
    private readonly Label[] Labels;

    private readonly string[] StarterSummary = Main.Config.ORAS
        ? ["Gen 3 Starters", "Gen 2 Starters", "Gen 4 Starters", "Gen 5 Starters"]
        : ["Gen 6 Starters", "Gen 1 Starters"];

    private byte[] Data;
    private byte[] FieldData;
    private readonly int Count = Main.Config.ORAS ? 4 : 2;
    private int offset;
    private readonly int[] pendingHeldItems = Enumerable.Repeat(-1, 12).ToArray();

    private void CHK_BSTRange_CheckedChanged(object sender, EventArgs e)
    {
        NUD_MinBST.Enabled = NUD_MaxBST.Enabled = CHK_BSTRange.Checked;
    }

    private void B_Save_Click(object sender, EventArgs e)
    {
        session.RequestSave();
    }

    private void B_Cancel_Click(object sender, EventArgs e)
    {
        session.RequestCancel();
    }

    private bool HasUnsavedChanges()
    {
        byte[] probeData = EditorSession.CloneBytes(Data);
        for (int i = 0; i < Count; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                int sp = Choices[i][j].SelectedIndex;
                Array.Copy(BitConverter.GetBytes((ushort)sp), 0, probeData, offset + (((i * 3) + j) * 0x54), 2);
            }
        }
        return !EditorSession.BytesEqual(probeData, origData) || pendingHeldItems.Any(h => h >= 0);
    }

    private void ResetData()
    {
        EditorSession.RestoreBytes(Data, origData);
        EditorSession.RestoreBytes(FieldData, origFieldData);
        Array.Fill(pendingHeldItems, -1);
        for (int i = 0; i < Count; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                int species = BitConverter.ToUInt16(Data, offset + (((i * 3) + j) * 0x54));
                Choices[i][j].SelectedIndex = species;
            }
        }
    }

    private void LoadData()
    {
        Data = File.ReadAllBytes(CROPath);
        FieldData = File.ReadAllBytes(FieldPath);
        offset = BitConverter.ToInt32(Data, 0xb8);
        if (!Main.Config.ORAS) // XY have 0x10 bytes of zeroes
            offset += 0x10;
        for (int i = 0; i < Count; i++)
        {
            Labels[i].Visible = true;
            Labels[i].Text = StarterSummary[i];
            for (int j = 0; j < 3; j++)
            {
                Choices[i][j].Items.AddRange(specieslist);
                int species = BitConverter.ToUInt16(Data, offset + (((i * 3) + j) * 0x54));
                Choices[i][j].SelectedIndex = species; // changing index prompts loading of sprite

                Choices[i][j].Visible = Previews[i][j].Visible = true;
            }
        }
    }

    private void SaveData()
    {
        var flatSpecies = new List<int>(Count * 3);
        for (int i = 0; i < Count; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                int sp = Choices[i][j].SelectedIndex;
                flatSpecies.Add(sp);
                Array.Copy(BitConverter.GetBytes((ushort)sp), 0, Data, offset + (((i * 3) + j) * 0x54), 2);
            }
        }

        // Sync both species and optional starter held items directly into DllField.cro Gift slots.
        StarterEnhancementEngine.SyncGen6StartersToFieldCro(FieldData, Main.Config.ORAS, flatSpecies, pendingHeldItems);

        File.WriteAllBytes(CROPath, Data); // poke3
        File.WriteAllBytes(FieldPath, FieldData); // field
    }

    private void ChangeSpecies(object sender, EventArgs e)
    {
        if (sender is not ComboBox cb)
            return;

        // Fetch the corresponding PictureBox to update
        string name = cb.Name;
        int group = int.Parse(name[4] + "") - 1;
        int index = int.Parse(name[6] + "");

        int species = cb.SelectedIndex;
        Previews[group][index].Image = WinFormsUtil.ScaleImage(WinFormsUtil.GetSprite(species, 0, 0, 0, Main.Config), 3);
    }

    private void B_Randomize_Click(object sender, EventArgs e)
    {
        bool blind = DialogResult.Yes ==
                     WinFormsUtil.Prompt(MessageBoxButtons.YesNo, "Hide randomization, save, and close?",
                         "If you want the Starters to be a surprise :)");
        if (blind)
            Hide();

        var engine = new StarterEnhancementEngine(Main.Config);
        var opts = new StarterRandomizerOptions
        {
            TypeMode = (StarterTypeMode)Math.Max(0, CB_TypeMode.SelectedIndex),
            GuaranteeTwoEvolutions = CHK_TwoEvos.Checked,
            UseBSTRange = CHK_BSTRange.Checked,
            MinBST = (int)NUD_MinBST.Value,
            MaxBST = (int)NUD_MaxBST.Value,
            HeldItemMode = (StarterHeldItemMode)Math.Max(0, CB_HeldItem.SelectedIndex),
        };
        var pickedGlobal = new HashSet<int>();

        // Iterate for each group of Starters
        for (int i = 0; i < Count; i++)
        {
            int gen = int.Parse(Labels[i].Text[4] + "");
            var rand = new SpeciesRandomizer(Main.Config)
            {
                G1 = !CHK_Gen.Checked || gen == 1,
                G2 = !CHK_Gen.Checked || gen == 2,
                G3 = !CHK_Gen.Checked || gen == 3,
                G4 = !CHK_Gen.Checked || gen == 4,
                G5 = !CHK_Gen.Checked || gen == 5,
                G6 = !CHK_Gen.Checked || gen == 6,

                L = CHK_L.Checked,
                E = CHK_E.Checked,
                Shedinja = false,
            };
            rand.Initialize();

            int[] trio = engine.GenerateStarterTrio(rand, opts, pickedGlobal);
            for (int j = 0; j < 3; j++)
            {
                int sp = trio[j];
                pickedGlobal.Add(sp);
                Choices[i][j].SelectedIndex = sp;
                int flatIdx = (i * 3) + j;
                pendingHeldItems[flatIdx] = engine.PickStarterHeldItem(sp, 0, opts.HeldItemMode);
            }
        }

        if (blind)
        {
            SaveData();
            session.MarkSavedAndClose();
        }
    }
}
