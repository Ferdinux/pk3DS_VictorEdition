using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace pk3DS.WinForms;

public sealed class WorkflowGuideForm : Form
{
    public sealed record WorkflowAction(string CommandKey, string Label);
    public sealed record WorkflowStep(string StepKey, string Title, string Hint, WorkflowAction[] Actions);

    private readonly Action<string> executeAction;
    private readonly Func<string, bool> isActionEnabled;
    private readonly IReadOnlySet<string> completedSteps;
    private readonly Action<string, bool> setStepCompleted;

    private readonly Dictionary<string, CheckBox> stepCheckboxes = [];
    private readonly Dictionary<string, Label> stepStatusLabels = [];
    private readonly List<(Button Btn, string CommandKey)> actionButtons = [];
    private bool suppressCheckEvent;

    private static readonly WorkflowStep[] Steps =
    [
        new("PersonalEvo", "1. Pokémon Stats, Types, Abilities && Evolutions",
            "Edit base stats, types, abilities and evolutions before learnsets or trainers.",
            [new("B_Personal", "Personal"), new("B_Evolution", "Evolutions")]),
        new("MovesLearn", "2. Moves, Level-Up, TMs && Move Tutors",
            "Randomize moves/learnsets/TMs/tutors after evolutions so trainers get accurate moves.",
            [new("B_Move", "Moves"), new("B_LevelUp", "Level-Up"), new("B_TMHM", "TMs"), new("B_MoveTutor", "Tutors")]),
        new("ItemsTrades", "3. Starters, Static/Gifts, Field Items, Trades && Marts",
            "Set starters first so Rival teams can mirror them; randomize items, trades, marts and Cheap Rare Candies.",
            [new("B_Starter", "Starters"), new("B_FieldItems", "Field Items"), new("B_InGameTrades", "Trades"), new("B_Mart", "Marts")]),
        new("Wild", "4. Wild Encounters",
            "Randomize wild Pokémon routes and areas.",
            [new("B_Wild", "Wild Encounters")]),
        new("Trainers", "5. Trainers (Run AFTER Starters && Moves!)",
            "Randomize trainers last so teams use the final starters, stats, evolutions and movesets.",
            [new("B_Trainer", "Trainers")]),
        new("Patches", "6. 3DS Patches, Economy && Modern Updaters",
            "Apply Fastest Text, National Dex, Balanced Shop Prices, or Gen 7-9 stat/move updates.",
            [new("B_PatchesTweaks", "Patches && Tweaks")]),
        new("Output", "7. Export Spoiler / Audit Log && LayeredFS",
            "Generate the readable .txt Spoiler Log + AI/Dev .json Audit Report and build the <TitleID> mod folder.",
            [new("B_SpoilerAudit", "Spoiler && Audit"), new("B_ExportLayeredFS", "Export LayeredFS")]),
    ];

    public WorkflowGuideForm(
        Action<string> executeAction,
        Func<string, bool> isActionEnabled,
        IReadOnlySet<string> completedSteps,
        Action<string, bool> setStepCompleted)
    {
        this.executeAction = executeAction;
        this.isActionEnabled = isActionEnabled;
        this.completedSteps = completedSteps;
        this.setStepCompleted = setStepCompleted;

        InitializeLayout();
        RefreshStates();
    }

    private void InitializeLayout()
    {
        Name = nameof(WorkflowGuideForm);
        Text = "Modular Workflow Guide (Recommended Order)";
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(640, 520);

        var lblIntro = new Label
        {
            Text = "Suggested step-by-step order to keep changes consistent without losing modular control.\r\nSteps automatically mark [Done] when opened, or you can check/uncheck them manually.",
            Location = new Point(12, 10),
            Size = new Size(616, 32),
        };
        Controls.Add(lblIntro);

        var boldFont = new Font(Font, FontStyle.Bold);
        Disposed += (_, _) => boldFont.Dispose();

        int y = 48;
        foreach (var step in Steps)
        {
            var gb = new GroupBox
            {
                Location = new Point(12, y),
                Size = new Size(616, 62),
            };

            var chk = new CheckBox
            {
                Text = step.Title,
                Location = new Point(10, 12),
                Size = new Size(490, 20),
                Font = boldFont,
            };
            chk.CheckedChanged += (_, _) =>
            {
                if (!suppressCheckEvent)
                {
                    setStepCompleted(step.StepKey, chk.Checked);
                    RefreshStates();
                }
            };

            var lblStatus = new Label
            {
                Location = new Point(512, 13),
                Size = new Size(92, 18),
                TextAlign = ContentAlignment.MiddleRight,
                Font = boldFont,
            };

            var lblHint = new Label
            {
                Text = step.Hint,
                Location = new Point(28, 35),
                Size = new Size(340, 18),
                ForeColor = SystemColors.GrayText,
                AutoEllipsis = true,
            };

            gb.Controls.Add(chk);
            gb.Controls.Add(lblStatus);
            gb.Controls.Add(lblHint);

            int bx = 606;
            for (int i = step.Actions.Length - 1; i >= 0; i--)
            {
                var act = step.Actions[i];
                int bw = Math.Max(68, (act.Label.Length * 7) + 14);
                bx -= bw;
                var btn = new Button
                {
                    Text = act.Label,
                    Location = new Point(bx, 32),
                    Size = new Size(bw, 23),
                    UseVisualStyleBackColor = true,
                };
                btn.Click += (_, _) => executeAction(act.CommandKey);
                gb.Controls.Add(btn);
                actionButtons.Add((btn, act.CommandKey));
                bx -= 6;
            }

            // Shrink hint width so it never touches buttons
            lblHint.Width = Math.Max(120, bx - 32);

            stepCheckboxes[step.StepKey] = chk;
            stepStatusLabels[step.StepKey] = lblStatus;
            Controls.Add(gb);
            y += 66;
        }
    }

    public void RefreshStates()
    {
        suppressCheckEvent = true;
        try
        {
            foreach (var step in Steps)
            {
                bool done = completedSteps.Contains(step.StepKey);
                if (stepCheckboxes.TryGetValue(step.StepKey, out var chk))
                    chk.Checked = done;

                if (stepStatusLabels.TryGetValue(step.StepKey, out var lbl))
                {
                    lbl.Text = done ? "[Done]" : "[Pending]";
                    lbl.ForeColor = done ? Color.DarkGreen : Color.DimGray;
                }
            }

            foreach (var (btn, cmd) in actionButtons)
                btn.Enabled = isActionEnabled(cmd);
        }
        finally
        {
            suppressCheckEvent = false;
        }
    }
}
