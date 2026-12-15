using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using pk3DS.Core;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

internal sealed class ExclusionSyncController
{
    private readonly GameConfig config;
    private readonly string scopeKey;
    private readonly string dialogTitle;
    private readonly bool includeShopToggleGroups;
    private readonly Button exclusionsButton;
    private readonly List<(CheckBox Box, HashSet<int> Group)> managedGroups = [];
    private readonly string[] itemNames;

    private bool syncing;

    public HashSet<int> ExcludedItems { get; private set; }

    public ExclusionSyncController(
        GameConfig config,
        string scopeKey,
        string dialogTitle,
        bool includeShopToggleGroups,
        Button exclusionsButton,
        params (CheckBox Box, IEnumerable<int> Group)[] groups)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
        this.scopeKey = scopeKey;
        this.dialogTitle = dialogTitle;
        this.includeShopToggleGroups = includeShopToggleGroups;
        this.exclusionsButton = exclusionsButton;
        itemNames = config.GetText(TextName.ItemNames);

        var handler = new FieldItemHandler(config, exeFSPath: null);
        var validIds = new HashSet<int>(handler.GetValidNonTMItems().Select(x => (int)x.Id));

        foreach (var (box, grp) in groups)
        {
            if (box == null)
                continue;
            var filtered = new HashSet<int>(grp.Where(validIds.Contains));
            managedGroups.Add((box, filtered));
        }

        if (ItemExclusionStore.Exists(scopeKey, config))
        {
            ExcludedItems = ItemExclusionStore.Load(scopeKey, config, validIds);
            RefreshCheckStatesFromSet();
        }
        else
        {
            ExcludedItems = [];
            foreach (var (box, grp) in managedGroups)
            {
                if (box.Checked)
                    ExcludedItems.UnionWith(grp);
            }
            RefreshCheckStatesFromSet();
        }

        foreach (var (box, grp) in managedGroups)
        {
            box.CheckStateChanged += (_, _) => OnGroupCheckChanged(box, grp);
        }
    }

    public void OnGroupCheckChanged(CheckBox changedBox, HashSet<int> group)
    {
        if (syncing)
            return;

        if (changedBox.CheckState == CheckState.Checked)
        {
            ExcludedItems.UnionWith(group);
        }
        else if (changedBox.CheckState == CheckState.Unchecked)
        {
            ExcludedItems.ExceptWith(group);
            // Preserve items belonging to any still-checked sibling ban group.
            foreach (var (otherBox, otherGroup) in managedGroups)
            {
                if (!ReferenceEquals(otherBox, changedBox) && otherBox.CheckState == CheckState.Checked)
                    ExcludedItems.UnionWith(otherGroup);
            }
        }

        ItemExclusionStore.Save(scopeKey, config, ExcludedItems, itemNames);
        RefreshCheckStatesFromSet();
    }

    public bool OpenDialog(IWin32Window owner)
    {
        var updated = ShopPickupUiHelper.OpenExclusionsDialog(
            owner, config, scopeKey, dialogTitle, ExcludedItems, includeShopToggleGroups);
        if (updated == null)
            return false;

        ExcludedItems = updated;
        RefreshCheckStatesFromSet();
        return true;
    }

    public void RefreshCheckStatesFromSet()
    {
        syncing = true;
        try
        {
            // Treat items already covered by any completely-checked group as claimed so checking
            // one preset (e.g. Ban Bad Items) does not turn sibling presets Indeterminate on shared IDs.
            var fullyCovered = new HashSet<int>();
            foreach (var (_, grp) in managedGroups)
            {
                if (grp.Count > 0 && grp.IsSubsetOf(ExcludedItems))
                    fullyCovered.UnionWith(grp);
            }

            foreach (var (box, grp) in managedGroups)
            {
                if (grp.Count == 0)
                    continue;

                if (grp.IsSubsetOf(ExcludedItems))
                {
                    box.CheckState = CheckState.Checked;
                    continue;
                }

                int exclusivePresent = grp.Count(id => !fullyCovered.Contains(id) && ExcludedItems.Contains(id));
                box.CheckState = exclusivePresent == 0 ? CheckState.Unchecked : CheckState.Indeterminate;
            }
            UpdateExclusionsButtonText();
        }
        finally
        {
            syncing = false;
        }
    }

    private void UpdateExclusionsButtonText()
    {
        if (exclusionsButton != null)
            exclusionsButton.Text = $"Excluded Items ({ExcludedItems.Count})...";
    }
}

internal static class ShopPickupUiHelper
{
    public static ExclusionSyncController CreatePickupSync(
        GameConfig config,
        CheckBox chkBanBad,
        CheckBox chkBanOp,
        Button bExclusions)
    {
        var handler = new FieldItemHandler(config, exeFSPath: null);
        return new ExclusionSyncController(
            config,
            "pickup",
            "Excluded Pickup Items",
            includeShopToggleGroups: false,
            bExclusions,
            (chkBanBad, handler.GetDefaultBadItems()),
            (chkBanOp, ShopPickupEnhancementEngine.GetOpShopItems(config)));
    }

    public static ExclusionSyncController CreateShopSync(
        GameConfig config,
        CheckBox chkBanBad,
        CheckBox chkBanOp,
        CheckBox chkBanRegular,
        Button bExclusions)
    {
        var handler = new FieldItemHandler(config, exeFSPath: null);
        return new ExclusionSyncController(
            config,
            "shop",
            "Excluded Mart Items",
            includeShopToggleGroups: true,
            bExclusions,
            (chkBanBad, handler.GetDefaultBadItems()),
            (chkBanOp, ShopPickupEnhancementEngine.GetOpShopItems(config)),
            (chkBanRegular, ShopPickupEnhancementEngine.GetRegularShopItems(config)));
    }

    public static HashSet<int> OpenExclusionsDialog(
        IWin32Window owner,
        GameConfig config,
        string scopeKey,
        string title,
        ISet<int> currentExcluded,
        bool includeShopToggleGroups)
    {
        var handler = new FieldItemHandler(config, exeFSPath: null);
        var validItems = handler.GetValidNonTMItems();
        var defaultBad = handler.GetDefaultBadItems();
        string presetsDir = Path.Combine(AppContext.BaseDirectory, "presets");
        var quickGroups = includeShopToggleGroups
            ? ShopPickupEnhancementEngine.GetShopQuickToggleGroups(config)
            : FieldItemHandler.GetQuickToggleGroups();

        using var form = new FieldItemsExclusionForm(
            validItems,
            currentExcluded ?? new HashSet<int>(),
            defaultBad,
            presetsDir,
            title,
            quickGroups);

        if (form.ShowDialog(owner) != DialogResult.OK)
            return null;

        ItemExclusionStore.Save(scopeKey, config, form.ExcludedItems, config.GetText(TextName.ItemNames));
        return new HashSet<int>(form.ExcludedItems);
    }

    public static void AttachMartToolTips(
        ToolTip tip,
        Button bSelectMarts,
        CheckBox chkBanBad,
        CheckBox chkBanOp,
        CheckBox chkBanRegular,
        CheckBox chkGuaranteeEvo,
        CheckBox chkGuaranteeX,
        Button bExclusions,
        Button bCheapCandies)
    {
        tip.SetToolTip(bSelectMarts, "Choose exactly which Poké Marts will be randomized (defaults to Special Marts only so main Poké Mart necessities stay safe).");
        tip.SetToolTip(chkBanBad, "Toggles junk/cosmetic/no-effect items inside Mart's Excluded Items list.");
        tip.SetToolTip(chkBanOp, "Toggles overpowered economy or healing items (Rare Candy, Master Ball, Max Revive, Lucky Egg, Nuggets) inside Mart's Excluded Items list.");
        tip.SetToolTip(chkBanRegular, "Toggles standard Poké Mart necessities (Balls, Potions, Status Heals, Repels, Escape Rope) inside Mart's Excluded Items list.");
        tip.SetToolTip(chkGuaranteeEvo, "Guarantees that all available Evolution Stones appear across the selected randomized marts.");
        tip.SetToolTip(chkGuaranteeX, "Guarantees that all X-Items (X Attack, X Speed, Dire Hit, etc.) appear across the selected randomized marts.");
        tip.SetToolTip(bExclusions, "Opens an interactive list to inspect or customize individual excluded items for Poké Marts (independent of Pickup and Field Items).");
        tip.SetToolTip(bCheapCandies, "Sets Rare Candy buy price to 10 Pokédollars and places it in one fixed slot in main Poké Marts without resizing shops.");
        bExclusions.Disposed += (_, _) => tip.Dispose();
    }

    public static void AttachPickupToolTips(
        ToolTip tip,
        CheckBox chkBanBad,
        CheckBox chkBanOp,
        Button bExclusions)
    {
        tip.SetToolTip(chkBanBad, "Toggles junk/cosmetic/no-effect items inside Pickup's Excluded Items list.");
        tip.SetToolTip(chkBanOp, "Toggles OP/money items (Rare Candy, Master Ball, Max Revive, Lucky Egg, Nuggets) inside Pickup's Excluded Items list.");
        tip.SetToolTip(bExclusions, "Opens an interactive list to inspect or customize individual excluded items for Pickup (independent of Poké Marts and Field Items).");
        bExclusions.Disposed += (_, _) => tip.Dispose();
    }
}
