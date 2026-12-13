using System.Collections.Generic;
using UnityEngine;

public class ConveyorBelt : MonoBehaviour, IPaletteReceiver
{

    
  [Header("Belt Movement")]
    public float beltSpeed = 2.5f;

    [Tooltip("0 = unlimited items per tile. Set to 1 to prevent stacking.")]
    public int maxItemsOnTile = 0;

    [Header("Optional References")]
    public SellArea sellArea;


    private PlaceableItem _placeable;
    public readonly List<PaletteItem> _itemsOnBelt = new List<PaletteItem>();

    public bool CanAcceptPalette => maxItemsOnTile <= 0 || _itemsOnBelt.Count < maxItemsOnTile;

    private void Awake()
    {
        _placeable = GetComponent<PlaceableItem>();

        if (sellArea == null)
            sellArea = FindAnyObjectByType<SellArea>();
    }

    public bool AcceptPalette(PaletteItem item)
    {
        if (item == null || _itemsOnBelt.Contains(item) || !CanAcceptPalette)
            return false;

        _itemsOnBelt.Add(item);
        return true;
    }

    private void Update()
    {
        if (_itemsOnBelt.Count == 0 || _placeable == null || !_placeable.IsPlaced || _placeable.Grid == null)
            return;

        FactoryGridManager grid = _placeable.Grid;
        Vector2Int nextCell = _placeable.GridPosition + _placeable.FacingDirection;
        Vector3 currentCenter = grid.CellToWorldCenter(_placeable.GridPosition);
        Vector3 nextCenter = grid.CellToWorldCenter(nextCell);

        IPaletteReceiver nextReceiver = null;
        if (grid.TryGetItemAt(nextCell, out PlaceableItem neighbor))
            neighbor.TryGetComponent(out nextReceiver);

        if (nextReceiver == null && sellArea != null && sellArea.ContainsWorldPoint(nextCenter))
            nextReceiver = sellArea;

        bool canAdvanceToNext = nextReceiver != null && nextReceiver.CanAcceptPalette;

        // Use 0.25f if your palettes are 0.5x0.5 so they stop flush inside the tile
        Vector3 targetPos = canAdvanceToNext
            ? nextCenter
            : Vector3.Lerp(currentCenter, nextCenter, 0f);

        float globalMult = ProgressionManager.Instance != null
        ? ProgressionManager.Instance.GetGlobalMultiplier(SkillTarget.AllConveyors)
        : 1f;
        float effectiveSpeed = beltSpeed * _placeable.LocalSpeedMultiplier * globalMult;

        for (int i = _itemsOnBelt.Count - 1; i >= 0; i--)
        {
            PaletteItem item = _itemsOnBelt[i];
            if (item == null)
            {
                _itemsOnBelt.RemoveAt(i);
                continue;
            }

            item.transform.position = Vector3.MoveTowards(
                item.transform.position,
                targetPos,
                effectiveSpeed * Time.deltaTime
            );

            if (sellArea != null && sellArea.ContainsWorldPoint(item.transform.position))
            {
                _itemsOnBelt.RemoveAt(i);
                sellArea.SellPalette(item);
                continue;
            }

            if (canAdvanceToNext &&
                Vector3.Distance(item.transform.position, nextCenter) <= 0.75f &&
                nextReceiver.AcceptPalette(item))
            {
                _itemsOnBelt.RemoveAt(i);
            }
        }
    }

    public void DeleteItemsOnRemove()
    {
        if (_itemsOnBelt.Count > 0)
        {
            foreach (var item in _itemsOnBelt)
            {
                Destroy(item.gameObject);
            }
        }
        else return;
       
    }
}
