using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class SkillNodeSlot
{
    [Tooltip("Must match the exact UpgradeItem.id in ProgressionManager")]
    public string upgradeId;

    [Header("Node UI")]
    public Button button;
    public Image backgroundImage;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI costText;

    [Header("Optional Connector Line From Parent")]
    public Image connectorLine;
}

public class SkillTreeUI : MonoBehaviour
{
    [Header("Panel & Controls")]
    public GameObject skillTreePanel;
    public Button openButton;
    public Button closeButton;
    public GridPlacementController placementController;

    [Header("Header Display")]
    public TextMeshProUGUI moneyText;
    public TextMeshProUGUI globalBonusSummaryText;

    [Header("Skill Nodes")]
    public List<SkillNodeSlot> nodeSlots = new List<SkillNodeSlot>();

    [Header("State Colors")]
    public Color lockedColor = new Color(0.25f, 0.25f, 0.28f, 1f);
    public Color unaffordableColor = new Color(0.45f, 0.30f, 0.30f, 1f);
    public Color affordableColor = new Color(0.20f, 0.58f, 0.32f, 1f);
    public Color maxedColor = new Color(0.75f, 0.62f, 0.20f, 1f);

    [Header("Connector Line Colors")]
    public Color lineLockedColor = new Color(0.35f, 0.35f, 0.38f, 0.6f);
    public Color lineUnlockedColor = new Color(0.35f, 0.85f, 0.50f, 1f);

    private bool _isOpen;

    private void Start()
    {
        if (placementController == null)
            placementController = FindAnyObjectByType<GridPlacementController>();

        if (openButton != null)
            openButton.onClick.AddListener(TogglePanel);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        // Wire each node button to ProgressionManager.TryBuyUpgrade
        foreach (var slot in nodeSlots)
        {
            if (slot.button == null) continue;
            string capturedId = slot.upgradeId;
            slot.button.onClick.AddListener(() => HandleNodeClicked(capturedId));
        }

        if (ResourceManager.Instance != null)
            ResourceManager.Instance.OnMoneyChanged += HandleMoneyChanged;

        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.OnProgressionChanged += RefreshAll;

        if (skillTreePanel != null)
            skillTreePanel.SetActive(false);

        _isOpen = false;
    }

    private void OnDestroy()
    {
        if (ResourceManager.Instance != null)
            ResourceManager.Instance.OnMoneyChanged -= HandleMoneyChanged;

        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.OnProgressionChanged -= RefreshAll;
    }

    public void TogglePanel()
    {
        if (_isOpen) ClosePanel();
        else OpenPanel();
    }

    public void OpenPanel()
    {
        _isOpen = true;

        // Clear active placement or machine inspector so clicks stay clean
        if (placementController != null)
        {
            placementController.ClearSelection();
            placementController.ClearInspectedMachine();
        }

        if (skillTreePanel != null)
            skillTreePanel.SetActive(true);

        RefreshAll();
    }

    public void ClosePanel()
    {
        _isOpen = false;

        if (skillTreePanel != null)
            skillTreePanel.SetActive(false);
    }

    private void HandleNodeClicked(string upgradeId)
    {
        if (ProgressionManager.Instance == null) return;

        if (ProgressionManager.Instance.TryBuyUpgrade(upgradeId))
        {
            RefreshAll();
        }
    }

    // Change 'float' to 'double' if your ResourceManager.OnMoneyChanged uses Action<double>
    private void HandleMoneyChanged(float newMoney)
    {
        if (_isOpen)
            RefreshAll();
    }

    public void RefreshAll()
    {
        var pm = ProgressionManager.Instance;
        var rm = ResourceManager.Instance;
        if (pm == null) return;

        if (moneyText != null && rm != null)
            moneyText.text = $"Money: ${rm.Money:F0}";

        if (globalBonusSummaryText != null)
            globalBonusSummaryText.text = BuildBonusSummary(pm);

        foreach (var slot in nodeSlots)
        {
            RefreshNode(slot, pm, rm);
        }
    }

    private void RefreshNode(SkillNodeSlot slot, ProgressionManager pm, ResourceManager rm)
    {
        UpgradeItem upgrade = pm.upgrades.Find(u => u.id == slot.upgradeId);
        if (upgrade == null) return;

        bool unlocked = pm.IsUnlocked(upgrade);
        bool maxed = upgrade.IsMaxed;
        float cost = upgrade.CurrentCost;
        bool canAfford = rm == null || rm.CanAffordMoney(cost);

        if (slot.titleText != null)
            slot.titleText.text = upgrade.displayName;

        if (slot.levelText != null)
            slot.levelText.text = upgrade.maxLevel > 0
                ? $"Lv {upgrade.level}/{upgrade.maxLevel}"
                : $"Lv {upgrade.level}";

        if (slot.costText != null)
        {
            if (maxed)
                slot.costText.text = "MAX";
            else if (!unlocked)
                slot.costText.text = "LOCKED";
            else
                slot.costText.text = $"${cost:F0}";
        }

        if (slot.button != null)
            slot.button.interactable = unlocked && !maxed && canAfford;

        if (slot.backgroundImage != null)
        {
            if (maxed)
                slot.backgroundImage.color = maxedColor;
            else if (!unlocked)
                slot.backgroundImage.color = lockedColor;
            else
                slot.backgroundImage.color = canAfford ? affordableColor : unaffordableColor;
        }

        if (slot.connectorLine != null)
            slot.connectorLine.color = unlocked ? lineUnlockedColor : lineLockedColor;
    }

    private string BuildBonusSummary(ProgressionManager pm)
    {
        float belt = pm.GetGlobalMultiplier(SkillTarget.AllConveyors);
        float gen = pm.GetGlobalMultiplier(SkillTarget.PaletteGenerators);
        float red = pm.GetGlobalMultiplier(SkillTarget.RedStampers) * pm.GetGlobalMultiplier(SkillTarget.AllStampers);
        float green = pm.GetGlobalMultiplier(SkillTarget.GreenStampers) * pm.GetGlobalMultiplier(SkillTarget.AllStampers);
        float blue = pm.GetGlobalMultiplier(SkillTarget.BlueStampers) * pm.GetGlobalMultiplier(SkillTarget.AllStampers);

        return $"Belts: {belt:F2}x  |  Generators: {gen:F2}x  |  Stampers R/G/B: {red:F2}x / {green:F2}x / {blue:F2}x";
    }
}