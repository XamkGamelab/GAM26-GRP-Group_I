using UnityEngine;

public class PaletteGenerator : MonoBehaviour
{
  [Header("Output")]
    public PaletteItem palettePrefab;
    public ColorType initialColour = ColorType.BLANK;
    

    public float actionPowerCost = 20;
    private PlaceableItem _placeable;

    [Header("Automation (Optional)")]
    public bool autoGenerate = false;
    public float generateInterval = 2.0f;


    private float _timer;

    private void Awake()
    {
        _placeable = GetComponent<PlaceableItem>();
    }

    private void OnEnable()
    {
        _placeable.OnPlacedEvent += HandlePlaced;
        _placeable.OnRemovedEvent += HandleRemoved;
    }
    private void OnDisable()
    {
        _placeable.OnPlacedEvent -= HandlePlaced;
        _placeable.OnRemovedEvent -= HandleRemoved;
    }

    private void Update()
    {
        if (!autoGenerate) return;

        _timer += Time.deltaTime;
        if (_timer >= generateInterval)
        {
            _timer = 0f;
            GeneratePalette();
        }
    }

    
    public void GeneratePalette()
    {
        if (palettePrefab == null)
        {
            Debug.Log("[PaletteGenerator] Assign palettePrefab and targetBelt (with a startPoint)", this);
            return;
        }

       ConveyorBelt belt = ResolveTargetBelt();
        if (belt == null)
        {
            Debug.LogWarning("[PaletteGenerator] No connected ConveyorBelt found in front of generator.", this);
            return;
        }
        
        
        if (ResourceManager.Instance != null && !ResourceManager.Instance.TryConsumePower(actionPowerCost))
            return;
        
        if (!belt.CanAcceptPalette) return;
        PaletteItem item = Instantiate(palettePrefab, belt.transform.position, Quaternion.identity);
        item.Initialize(new PaletteData(initialColour));
        belt.AcceptPalette(item);
    }
    private ConveyorBelt ResolveTargetBelt()
    {
        // 1. Grid lookup: check the cell this generator is facing
        if (_placeable != null && _placeable.IsPlaced && _placeable.Grid != null)
        {
            Vector2Int outputCell = _placeable.GridPosition + _placeable.FacingDirection;
            if (_placeable.Grid.TryGetItemAt(outputCell, out PlaceableItem neighbor) &&
                neighbor.TryGetComponent(out ConveyorBelt gridBelt))
            {
                return gridBelt;
            }
           
        }

        // 2. Fallback to manually assigned Inspector belt
        return null;
    }

    private void HandlePlaced(Vector2Int cell, Vector2Int direction)
    {
        
    }

    private void HandleRemoved()
    {
        
    }
}
