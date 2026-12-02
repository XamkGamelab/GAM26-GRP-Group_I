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

    private void Update()
    {
        if (!autoGenerate || !_placeable.IsPlaced) return;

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
            Debug.Log("[PaletteGenerator] Assign palettePrefab", this);
            return;
        }

        if (!TryResolveOutput(out IPaletteReceiver receiver, out Vector3 spawnPos))
            return;

      
        if (!receiver.CanAcceptPalette) return;
        if (ResourceManager.Instance != null && !ResourceManager.Instance.TryConsumePower(actionPowerCost))
            return;
        
        
        PaletteItem item = Instantiate(palettePrefab, spawnPos, Quaternion.identity);
        item.Initialize(new PaletteData(initialColour));
        receiver.AcceptPalette(item);
    }
   private bool TryResolveOutput(out IPaletteReceiver receiver, out Vector3 spawnPos)
    {
        receiver = null;
        spawnPos = transform.position;

        if (_placeable == null || !_placeable.IsPlaced || _placeable.Grid == null)
            return false;

        Vector2Int outputCell = _placeable.GridPosition + _placeable.FacingDirection;
        spawnPos = _placeable.Grid.CellToWorldCenter(outputCell);

        if (_placeable.Grid.TryGetItemAt(outputCell, out PlaceableItem neighbor) &&
            neighbor.TryGetComponent(out receiver))
        {
            return true;
        }

        return false;
    }

  
}
