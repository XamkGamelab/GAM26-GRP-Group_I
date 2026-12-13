using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MachineInspectorUI : MonoBehaviour
{
    [Header("References")]
    public GridPlacementController placementController;
    public GameObject panelRoot; // The corner panel GameObject to show/hide

    [Header("UI Elements")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI statText;
    public Button upgradeButton;
    public TextMeshProUGUI upgradeButtonText;
    public Button closeButton;

    private PlaceableItem _currentMachine;

    private void Start()
    {
        if (placementController == null)
            placementController = FindAnyObjectByType<GridPlacementController>();

        if (placementController != null)
            placementController.OnMachineInspected += HandleMachineSelected;

        if (ResourceManager.Instance != null)
            ResourceManager.Instance.OnMoneyChanged += HandleMoneyChanged;

        if (upgradeButton != null)
            upgradeButton.onClick.AddListener(HandleUpgradeClicked);

        if (closeButton != null)
            closeButton.onClick.AddListener(() => placementController?.ClearInspectedMachine());

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (placementController != null)
            placementController.OnMachineInspected -= HandleMachineSelected;

        if (ResourceManager.Instance != null)
            ResourceManager.Instance.OnMoneyChanged -= HandleMoneyChanged;

        UnsubscribeCurrentMachine();
    }

    private void HandleMachineSelected(PlaceableItem machine)
    {
        UnsubscribeCurrentMachine();
        _currentMachine = machine;

        if (_currentMachine == null)
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            return;
        }

        // Auto-close if the machine is lifted, sold, or destroyed
        _currentMachine.OnRemovedEvent += HandleCurrentMachineRemoved;

        if (panelRoot != null) panelRoot.SetActive(true);
        RefreshUI();
    }

    private void HandleCurrentMachineRemoved()
    {
        placementController?.ClearInspectedMachine();
    }

    private void HandleMoneyChanged(float newMoney)
    {
        if (_currentMachine != null)
            RefreshUpgradeButton();
    }

    private void HandleUpgradeClicked()
    {
        if (_currentMachine == null) return;

        if (_currentMachine.TryUpgrade())
        {
            RefreshUI();
        }
    }

    private void RefreshUI()
    {
        if (_currentMachine == null) return;

        if (nameText != null)
            nameText.text = string.IsNullOrEmpty(_currentMachine.itemId)
                ? _currentMachine.name
                : _currentMachine.itemId;

        if (levelText != null)
            levelText.text = $"Level {_currentMachine.level} / {_currentMachine.maxLevel}";

        if (statText != null)
            statText.text = BuildStatSummary(_currentMachine);

        RefreshUpgradeButton();
    }

    private void RefreshUpgradeButton()
    {
        if (upgradeButton == null || upgradeButtonText == null || _currentMachine == null)
            return;

        if (!_currentMachine.CanUpgrade)
        {
            upgradeButton.interactable = false;
            upgradeButtonText.text = "MAX LEVEL";
            return;
        }

        float cost = _currentMachine.NextUpgradeCost;
        bool canAfford = ResourceManager.Instance == null || ResourceManager.Instance.CanAffordMoney(cost);

        upgradeButton.interactable = canAfford;
        upgradeButtonText.text = $"Upgrade (${cost:F0})";
    }

    private string BuildStatSummary(PlaceableItem machine)
    {
        float localMult = machine.LocalSpeedMultiplier;

        if (machine.TryGetComponent(out ConveyorBelt belt))
            return $"Speed: {(belt.beltSpeed * localMult):F2} tiles/s ({localMult:F2}x)";

        if (machine.TryGetComponent(out PaletteGenerator gen))
            return $"Interval: {(gen.generateInterval / localMult):F2}s ({localMult:F2}x)";

        if (machine.TryGetComponent(out ColorStamper stamper))
            return $"Stamp Time: {(stamper.stampDuration / localMult):F2}s ({localMult:F2}x)";

        return $"Generation speed: {localMult:F2}x";
    }

    private void UnsubscribeCurrentMachine()
    {
        if (_currentMachine != null)
            _currentMachine.OnRemovedEvent -= HandleCurrentMachineRemoved;
    }
}