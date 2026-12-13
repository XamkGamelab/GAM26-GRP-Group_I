using UnityEngine;
using System.Collections.Generic;
public class FactoryGridManager : MonoBehaviour
{
    public static FactoryGridManager Instance { get; private set; }

    [Header("Unity Grid Reference")]
    public Grid unityGrid;

    [Header("Playable Grid Bounds (Inclusive)")]
    public Vector2Int minCell = new Vector2Int(0, 0);
    public Vector2Int maxCell = new Vector2Int(15, 9);

    public SellArea sellArea;
    private int _usableCellCount;

    public int PlacedNodeCount => _placedItems.Count;
    public int UsableCellCount => _usableCellCount;
    public bool IsGridFull => _usableCellCount > 0 && _placedItems.Count >= _usableCellCount;

    private readonly Dictionary<Vector2Int, PlaceableItem> _placedItems = new Dictionary<Vector2Int, PlaceableItem>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (unityGrid == null)
            unityGrid = GetComponent<Grid>();
    }

    private void Start()
    {
        if (sellArea == null)
            sellArea = FindAnyObjectByType<SellArea>();

        CalculateUsableCellCount();
    }

    public void CalculateUsableCellCount()
    {
        int count = 0;
        for (int x = minCell.x; x <= maxCell.x; x++)
        {
            for (int y = minCell.y; y <= maxCell.y; y++)
            {
                Vector3 center = CellToWorldCenter(new Vector2Int(x, y));
                if (sellArea != null && sellArea.ContainsWorldPoint(center))
                    continue;
                count++;
            }
        }
        _usableCellCount = count;
    }

    public Vector2Int WorldToCell(Vector3 worldPos)
    {
        Vector3Int cell3D = unityGrid.WorldToCell(worldPos);
        return new Vector2Int(cell3D.x, cell3D.y);
    }

    public Vector3 CellToWorldCenter(Vector2Int cell)
    {
        return unityGrid.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
    }

    public bool IsInsideGrid(Vector2Int cell)
    {
        return cell.x >= minCell.x && cell.x <= maxCell.x &&
               cell.y >= minCell.y && cell.y <= maxCell.y;
    }

    public bool IsCellOccupied(Vector2Int cell) => _placedItems.ContainsKey(cell);

    public bool CanPlaceAt(Vector2Int cell) => IsInsideGrid(cell) && !IsCellOccupied(cell);

    public bool TryGetItemAt(Vector2Int cell, out PlaceableItem item) => _placedItems.TryGetValue(cell, out item);

    /// <summary>
    /// Instantiates a PlaceableItem prefab and registers it on the grid.
    /// </summary>
    public bool TrySpawnAndPlace(PlaceableItem prefab, Vector2Int cell, Vector2Int direction, out PlaceableItem placedItem)
    {
        placedItem = null;
        if (prefab == null || !CanPlaceAt(cell)) return false;

        placedItem = Instantiate(prefab, CellToWorldCenter(cell), Quaternion.identity, unityGrid.transform);
        _placedItems[cell] = placedItem;
        placedItem.OnPlaced(this, cell, direction);
        SyncPowerLoad();
        return true;
    }

    /// <summary>
    /// Registers an already-existing PlaceableItem (useful when dropping a dragged item).
    /// </summary>
    public bool TryPlaceExisting(PlaceableItem item, Vector2Int cell, Vector2Int direction, ConveyorBelt palette = null, ColorStamper _palette = null)
    {
        if (item == null || !CanPlaceAt(cell)) return false;

        _placedItems[cell] = item;
        item.transform.position = CellToWorldCenter(cell);
        if (palette != null) 
        { 
            
            foreach (var objects in palette._itemsOnBelt)
            {
                objects.transform.position = CellToWorldCenter(cell);
            }
        }
        // item.transform.position = CellToWorldCenter(cell);
        if (_palette != null)
        {
            if (_palette._currentItem != null) 
            {
                _palette._currentItem.transform.position = CellToWorldCenter(cell);
            } 
        }
        item.OnPlaced(this, cell, direction);
        SyncPowerLoad();
        return true;
    }

    /// <summary>
    /// Unregisters an item without destroying it (handy when starting a drag).
    /// </summary>
    public bool TryLiftFromCell(Vector2Int cell, out PlaceableItem item)
    {
        if (_placedItems.TryGetValue(cell, out item))
        {
            _placedItems.Remove(cell);
            item.OnRemoved();
            SyncPowerLoad();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Unregisters and destroys the item at the given cell.
    /// </summary>
    public bool RemoveAndDestroyAt(Vector2Int cell)
    {
        if (TryLiftFromCell(cell, out var item))
        {
            ResourceManager.Instance?.RefundPlaceable(item.TotalInvestedMoney);
        
        float refunded = item.TotalInvestedMoney * ResourceManager.Instance.RefundRate;
        AnalyticsManager.Instance?.QueueCurrencyEarned("machine_refund", refunded);
            if (item.itemId == "belt") 
            {
                item.GetComponentInParent<ConveyorBelt>().DeleteItemsOnRemove();
                Destroy(item.gameObject);
            }
            else if (item.itemId == "color_stamper_red" || item.itemId == "color_stamper_green" || item.itemId == "color_stamper_blue")
            {
                item.GetComponentInParent<ColorStamper>().HandleRemoved();
                Destroy(item.gameObject);
            }
            else Destroy(item.gameObject);

            return true;
        }
        return false;
    }

    public float GetTotalPowerLoad()
{
    float total = 0;
    foreach (var item in _placedItems.Values)
    {
        if (item != null)
            total += item.powerCost;
    }
    return total;
}

public void SyncPowerLoad()
{
    ResourceManager.Instance?.SetUsedCapacity(GetTotalPowerLoad());
}
}
