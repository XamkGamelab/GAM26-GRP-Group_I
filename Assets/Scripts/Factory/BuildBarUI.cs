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
    }

    private void OnDestroy()
    {
        if (placementController != null)
            placementController.OnSelectionChanged -= RefreshHighlights;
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

    private void HandleButtonClicked(PlaceableItem clickedPrefab)
    {
        if (placementController == null) return;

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
