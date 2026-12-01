using System.Collections.Generic;
using UnityEngine;

public class ConveyorBelt : MonoBehaviour
{
  [Header("Belt Movement")]
    public float beltSpeed = 2.5f;

    [Tooltip("0 = unlimited items per tile. Set to 1 to prevent stacking.")]
    public int maxItemsOnTile = 0;

    [Header("Optional References")]
    public SellArea sellArea;

    private PlaceableItem _placeable;
    private readonly List<PaletteItem> _itemsOnBelt = new List<PaletteItem>();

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

        ConveyorBelt nextBelt = null;
        SellArea gridSellArea = null;
        ColorStamper nextStamper = null;

        if (grid.TryGetItemAt(nextCell, out PlaceableItem neighbor))
        {
            neighbor.TryGetComponent(out nextBelt);
            neighbor.TryGetComponent(out gridSellArea);
            neighbor.TryGetComponent(out nextStamper);
        }

        Vector3 currentCenter = grid.CellToWorldCenter(_placeable.GridPosition);
        Vector3 nextCenter = grid.CellToWorldCenter(nextCell);
        bool nextCellIsSellZone = gridSellArea != null || (sellArea != null && sellArea.ContainsWorldPoint(nextCenter));

        bool canAdvanceToNext = nextCellIsSellZone
        || (nextBelt != null && nextBelt.CanAcceptPalette)
        || (nextStamper != null && nextStamper.CanAcceptPalette);

        Vector3 targetPos = (nextBelt != null || nextCellIsSellZone)
            ? nextCenter
            : Vector3.Lerp(currentCenter, nextCenter, 0.45f);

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
                beltSpeed * Time.deltaTime
            );

            if (sellArea != null && sellArea.ContainsWorldPoint(item.transform.position))
            {
                _itemsOnBelt.RemoveAt(i);
                sellArea.SellPalette(item);
                continue;
            }

            if (canAdvanceToNext && Vector3.Distance(item.transform.position, targetPos) <= 0.02f)
            {
                if (gridSellArea != null)
                {
                    _itemsOnBelt.RemoveAt(i);
                    gridSellArea.SellPalette(item);
                }
                else if (nextBelt != null && nextBelt.AcceptPalette(item))
                {
                    _itemsOnBelt.RemoveAt(i);
                }
                else if (nextStamper != null && nextStamper.AcceptPalette(item))
                {
                    _itemsOnBelt.RemoveAt(i);
                }
            }
        }
    }
    
}
