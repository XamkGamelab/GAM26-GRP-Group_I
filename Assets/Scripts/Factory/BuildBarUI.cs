using System.Collections.Generic;
using UnityEngine;

public class BuildBarUI : MonoBehaviour
{
    [Header("References")]
    public GridPlacementController placementController;
    public BuildBarButton buttonPrefab;
    public Transform buttonContainer; // The panel with HorizontalLayoutGroup

    [Header("Buildable Machines")]
    public List<PlaceableItem> buildablePrefabs = new List<PlaceableItem>();

    [Header("Unlock Behavior")]
    [Tooltip("If true, locked stampers are hidden until unlocked in the Skill Tree.")]
    public bool hideLockedButtons = true;

    private readonly List<BuildBarButton> _spawnedButtons = new List<BuildBarButton>();

    private void Start()
    {
        if (placementController == null)
            placementController = FindAnyObjectByType<GridPlacementController>();

        BuildButtons();

        if (placementController != null)
        {
            placementController.OnSelectionChanged += RefreshHighlights;
            RefreshHighlights(placementController.selectedPrefab);
        }
        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.OnProgressionChanged += RefreshUnlocks;

        RefreshUnlocks();
    }

    private void OnDestroy()
    {
        if (placementController != null)
            placementController.OnSelectionChanged -= RefreshHighlights;
            
            if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.OnProgressionChanged -= RefreshUnlocks;
    }

    private void BuildButtons()
    {
        if (buttonPrefab == null || buttonContainer == null) return;

        foreach (var prefab in buildablePrefabs)
        {
            if (prefab == null) continue;

            BuildBarButton btn = Instantiate(buttonPrefab, buttonContainer);
            btn.Setup(prefab, HandleButtonClicked);
            _spawnedButtons.Add(btn);
        }
    }

    private void RefreshUnlocks()
    {
        var pm = ProgressionManager.Instance;

        foreach (var btn in _spawnedButtons)
        {
            if (btn == null || btn.Prefab == null) continue;

            bool unlocked = pm == null || pm.IsUpgradePurchased(btn.Prefab.requiredUnlockId);

            if (hideLockedButtons)
            {
                btn.gameObject.SetActive(unlocked);
            }
            else if (btn.TryGetComponent(out UnityEngine.UI.Button uiBtn))
            {
                uiBtn.interactable = unlocked;
            }
        }
    }

    private void HandleButtonClicked(PlaceableItem clickedPrefab)
    {
        if (placementController == null || clickedPrefab == null) return;

        if (ProgressionManager.Instance != null &&
            !ProgressionManager.Instance.IsUpgradePurchased(clickedPrefab.requiredUnlockId))
            return;

        // Clicking the active button toggles back to Move Mode
        if (placementController.selectedPrefab == clickedPrefab)
            placementController.ClearSelection();
        else
            placementController.SelectPrefab(clickedPrefab);
    }

    private void RefreshHighlights(PlaceableItem activePrefab)
    {
        foreach (var btn in _spawnedButtons)
            btn.SetSelected(btn.Prefab == activePrefab);
    }
}
