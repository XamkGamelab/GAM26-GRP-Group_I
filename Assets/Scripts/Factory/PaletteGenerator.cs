using UnityEngine;

public class PaletteGenerator : MonoBehaviour
{
  [Header("Output")]
    public PaletteItem palettePrefab;
   // public ColorType initialColour = ColorType.BLANK;
    

    public float actionPowerCost = 20;
    private PlaceableItem _placeable;
    public float EmptyPaletteValue = 1;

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
        //if (!autoGenerate || !_placeable.IsPlaced) return;

        if (!_placeable.IsPlaced || _placeable.level < 1) return ;

        float globalMult = ProgressionManager.Instance != null
        ? ProgressionManager.Instance.GetGlobalMultiplier(SkillTarget.PaletteGenerators)
        : 1f;
    float effectiveInterval = generateInterval / (_placeable.LocalSpeedMultiplier * globalMult);

        _timer += Time.deltaTime;
        if (_timer >= effectiveInterval)
        {
            _timer = 0f;
            GeneratePalette();
        }
        
    }

    //public void AddPaletteBaseValue(float value)
    //{
    //    if (value <= 0) return;
    //    EmptyPaletteValue = EmptyPaletteValue * value;
    //}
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
        
        float skillTreeValBonus = ProgressionManager.Instance != null
        ? ProgressionManager.Instance.GetColorSpecificValueMultiplier(SkillTarget.PaletteGenerators)
        : 1f;

        PaletteItem item = Instantiate(palettePrefab, spawnPos, Quaternion.identity);
        item.Initialize(new PaletteData(EmptyPaletteValue * skillTreeValBonus), EmptyPaletteValue * skillTreeValBonus);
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
