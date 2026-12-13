using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class GridPlacementController : MonoBehaviour
{
    [Header("References")]
    public FactoryGridManager gridManager;
    public Camera mainCamera;
    public SpriteRenderer ghostPreview;
    public Sprite previewTile;

    [Header("Placement State")]
    public PlaceableItem selectedPrefab;
    public Color neutralColor = new Color(0.4f, 0.4f, 0.4f, 0.4f);
    public Color validColor = new Color(0.2f, 1f, 0.2f, 0.5f);
    public Color invalidColor = new Color(1f, 0.2f, 0.2f, 0.5f);

    [Header("Sell Area")]
public SellArea sellArea;
public Color sellColor = new Color(1f, 0.75f, 0.1f, 0.75f);

private Vector3 _pointerWorldPos;

    private Vector2 _pointerScreenPos;
    private Vector2Int _currentDirection = Vector2Int.right;
    private Vector2Int _hoveredCell;
    private bool _isPointerOverUI;

    // Dragging state
    private PlaceableItem _draggedItem;
    private SpriteRenderer _draggedRenderer;
    private Color _draggedOriginalColor;
    private Vector2Int _dragOriginCell;
    private Vector2Int _dragOriginDirection;

    private ConveyorBelt _draggedPaletteItem;
    private ColorStamper _draggedPalette;

    public event System.Action<PlaceableItem> OnSelectionChanged;
    public PlaceableItem InspectedMachine { get; private set; }
public event System.Action<PlaceableItem> OnMachineInspected;


    private void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (gridManager == null) gridManager = FactoryGridManager.Instance;
        if (sellArea == null) sellArea = FindAnyObjectByType<SellArea>();
    }

    private void Start()
    {
        if (selectedPrefab != null) SelectPrefab(selectedPrefab);
    }

    private void Update()
    {
        if (gridManager == null || mainCamera == null) return;

        _isPointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        _pointerWorldPos = mainCamera.ScreenToWorldPoint(
            new Vector3(_pointerScreenPos.x, _pointerScreenPos.y, -mainCamera.transform.position.z)
        );
        _hoveredCell = gridManager.WorldToCell(_pointerWorldPos);

        if (_draggedItem != null)
            
            UpdateDraggedItem(_pointerWorldPos);
            
            else  
            UpdateGhostPreview();
    }

    public void SelectMachineToInspect(PlaceableItem item)
{
    InspectedMachine = item;
    OnMachineInspected?.Invoke(InspectedMachine);
}

public void ClearInspectedMachine()
{
    if (InspectedMachine == null) return;
    InspectedMachine = null;
    OnMachineInspected?.Invoke(null);
}

    // --- Automatically called by PlayerInput (Send Messages) ---

    public void OnPointerPosition(InputValue value)
    {
        _pointerScreenPos = value.Get<Vector2>();
    }

   public void OnPlace(InputValue value)
    {
        if (_isPointerOverUI || _draggedItem != null) return;

        // 1. Build Mode: place selected prefab
        if (selectedPrefab != null)
        {
            if (gridManager.IsGridFull)
            {
                AnalyticsManager.Instance?.TrackGridLimitReached(gridManager.PlacedNodeCount, gridManager.UsableCellCount);
                return;
            }
            bool overSellArea = sellArea != null && sellArea.ContainsWorldPoint(_pointerWorldPos);

            if (!overSellArea && gridManager.CanPlaceAt(_hoveredCell) &&
                (ResourceManager.Instance == null ||
                ResourceManager.Instance.TryPurchasePlaceable(selectedPrefab.moneyCost, selectedPrefab.powerCost)))
            {
                if (gridManager.TrySpawnAndPlace(selectedPrefab, _hoveredCell, _currentDirection, out _))
                    {
                      if (gridManager.IsGridFull)
                        AnalyticsManager.Instance?.TrackGridLimitReached(gridManager.PlacedNodeCount, gridManager.UsableCellCount);
                    }
            }
            return;
            
        }

        // 2. Interact Mode: left-click an existing machine (e.g., PaletteGenerator)
        if (gridManager.TryGetItemAt(_hoveredCell, out var item) )
        {
            SelectMachineToInspect(item);
            if(item.TryGetComponent(out PaletteGenerator generator))
            generator.GeneratePalette();
        }
        else
        {
            ClearInspectedMachine();
        }
    }

    public void OnRemove()
    {
        if (_isPointerOverUI) return;

         if (selectedPrefab != null)
        {
           ClearSelection(); 
           return;
        } 

        if (_draggedItem != null)
        {            
            CancelDrag();
            return;
        }

        if (gridManager.IsInsideGrid(_hoveredCell))
            gridManager.RemoveAndDestroyAt(_hoveredCell);
    }

   public void OnRotate()
    {
        if (_draggedItem != null)
        {
            _draggedItem.RotateClockwise();
            return;
        }

        _currentDirection = new Vector2Int(_currentDirection.y, -_currentDirection.x);
    }

    public void OnCancelPlacement()
    {
        if (_draggedItem != null)
            CancelDrag();
        else if (selectedPrefab!=null)
            ClearSelection();
        else
        ClearInspectedMachine();
    }

    public void OnDrag(InputValue value)
    {
        if (value.isPressed)
            StartDrag();
        else
            EndDrag();
    }

        //--Click & Drag logic __
    private void StartDrag()
    {
        if (_isPointerOverUI || _draggedItem != null) return;

        // Optional: clear build selection if you middle-click a machine while in Build Mode
        if (selectedPrefab != null) ClearSelection();

        if (gridManager.TryLiftFromCell(_hoveredCell, out var item))
        {
            _draggedItem = item;
            _draggedPaletteItem = _draggedItem.GetComponentInParent<ConveyorBelt>();
            _draggedPalette = _draggedItem.GetComponentInParent<ColorStamper>();
            _dragOriginCell = _hoveredCell;
            _dragOriginDirection = item.FacingDirection;

            _draggedRenderer = item.GetComponentInChildren<SpriteRenderer>();
            if (_draggedRenderer != null)
                _draggedOriginalColor = _draggedRenderer.color;
        }
    }

    private void EndDrag()
    {
        if (_draggedItem == null) return;

        bool overSellArea = !_isPointerOverUI && sellArea != null && sellArea.ContainsWorldPoint(_pointerWorldPos);
        sellArea?.SetHighlighted(false);
        RestoreDraggedVisual();
        
        if (overSellArea)
            sellArea.SellPlaceable(_draggedItem);
        else if (!_isPointerOverUI && gridManager.CanPlaceAt(_hoveredCell))
            gridManager.TryPlaceExisting(_draggedItem, _hoveredCell, _draggedItem.FacingDirection);
        else if (_draggedPaletteItem != null)
                gridManager.TryPlaceExisting(_draggedItem, _dragOriginCell, _dragOriginDirection, _draggedPaletteItem);
        else if (_draggedPalette != null)
                 gridManager.TryPlaceExisting(_draggedItem, _dragOriginCell, _dragOriginDirection, null, _draggedPalette);
        else gridManager.TryPlaceExisting(_draggedItem, _dragOriginCell, _dragOriginDirection);



       _draggedItem = null;
        _draggedRenderer = null;
        _draggedPaletteItem = null;
        _draggedPalette = null;
    }

    


    private void CancelDrag()
    {
        if (_draggedItem == null) return;

        sellArea?.SetHighlighted(false);
        RestoreDraggedVisual();
        if (_draggedPaletteItem != null)
        { gridManager.TryPlaceExisting(_draggedItem, _dragOriginCell, _dragOriginDirection, _draggedPaletteItem); }
        else if (_draggedPalette != null)
        { gridManager.TryPlaceExisting(_draggedItem, _dragOriginCell, _dragOriginDirection, null, _draggedPalette); }
        else
        { gridManager.TryPlaceExisting(_draggedItem, _dragOriginCell, _dragOriginDirection); }

        _draggedItem = null;
        _draggedRenderer = null;
        _draggedPaletteItem = null;
        _draggedPalette = null;
    }

    private void UpdateDraggedItem(Vector3 pointerWorldPos)
    {
        if (ghostPreview != null) ghostPreview.enabled = false;

        bool overSellArea = !_isPointerOverUI && sellArea != null && sellArea.ContainsWorldPoint(pointerWorldPos);
        sellArea?.SetHighlighted(overSellArea);
        

        bool insideGrid = gridManager.IsInsideGrid(_hoveredCell);
        bool canDrop = !_isPointerOverUI && gridManager.CanPlaceAt(_hoveredCell);

        // Snap to cell center inside the grid; follow cursor smoothly if dragged outside
        _draggedItem.transform.position = insideGrid
            ? gridManager.CellToWorldCenter(_hoveredCell)
            : new Vector3(pointerWorldPos.x, pointerWorldPos.y, 0f);
        if (_draggedPaletteItem != null) 
        { 
            foreach (var objects in _draggedPaletteItem._itemsOnBelt)
            {
                objects.transform.position =insideGrid
                ? gridManager.CellToWorldCenter(_hoveredCell)
                : new Vector3(pointerWorldPos.x, pointerWorldPos.y, 0f);
            }
        }
        if (_draggedPalette != null)
        {
            if (_draggedPalette._currentItem != null)
            {
                _draggedPalette._currentItem.transform.position = insideGrid
               ? gridManager.CellToWorldCenter(_hoveredCell)
               : new Vector3(pointerWorldPos.x, pointerWorldPos.y, 0f);
            }
        }
       
        if (_draggedRenderer != null)
        {
                _draggedRenderer.color = canDrop ? validColor : invalidColor;
        if(overSellArea) _draggedRenderer.color = sellColor;
        }
        
    }

    private void RestoreDraggedVisual()
    {
        if (_draggedRenderer != null)
            _draggedRenderer.color = _draggedOriginalColor;
    }

    // --- UI & Ghost Preview ---

    public void SelectPrefab(PlaceableItem prefab)
    {
        ClearInspectedMachine();
        if (_draggedItem != null) CancelDrag();

        selectedPrefab = prefab;
        if (ghostPreview != null && prefab != null)
        {
            var sr = prefab.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) ghostPreview.sprite = sr.sprite;
        }

        OnSelectionChanged?.Invoke(selectedPrefab);
    }

    public void ClearSelection()
    {
        selectedPrefab = null;
        if (ghostPreview != null) ghostPreview.enabled = false;
        OnSelectionChanged?.Invoke(null);
    }

    private void UpdateGhostPreview()
    {
        if (ghostPreview == null) return;

        if ( _isPointerOverUI || !gridManager.IsInsideGrid(_hoveredCell))
        {
            ghostPreview.enabled = false;
            return;
        }

        ghostPreview.enabled = true;
        ghostPreview.transform.position = gridManager.CellToWorldCenter(_hoveredCell);
        

        if(selectedPrefab != null)
        {        
        float angle = Mathf.Atan2(_currentDirection.y, _currentDirection.x) * Mathf.Rad2Deg;
        ghostPreview.transform.rotation = Quaternion.Euler(0f, 0f, angle);

       bool overSellArea = sellArea != null && sellArea.ContainsWorldPoint(_pointerWorldPos);
       bool canAfford = ResourceManager.Instance == null ||
            ResourceManager.Instance.CanAffordPlaceable(selectedPrefab.moneyCost, selectedPrefab.powerCost);
        bool canPlace = !overSellArea && gridManager.CanPlaceAt(_hoveredCell) && canAfford;

        ghostPreview.color = canPlace ? validColor : invalidColor;
        }
        else
        {
            ghostPreview.sprite = previewTile;
            ghostPreview.color = neutralColor;

        }
        
        
    }
}
