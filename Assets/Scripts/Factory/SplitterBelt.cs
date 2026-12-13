using UnityEngine;

[RequireComponent(typeof(PlaceableItem))]
public class SplitterBelt : MonoBehaviour, IPaletteReceiver
{
    [Header("Movement")]
    public float moveSpeed = 2.5f;
    [Tooltip("Distance to the target cell center at which the palette hands off.")]
    public float handoffDistance = 0.25f;

    [Header("Optional References")]
    public SellArea sellArea;

    private PlaceableItem _placeable;
    private PaletteItem _currentItem;

    private bool _sendRightNext = true;
    private bool _hasReachedCenter;
    private bool _hasChosenOutput;
    private Vector2Int _chosenOutputDir;

    public bool CanAcceptPalette => _currentItem == null;

    private void Awake()
    {
        _placeable = GetComponent<PlaceableItem>();
        if (sellArea == null)
            sellArea = FindAnyObjectByType<SellArea>();
    }

    private void OnEnable()
    {
        if (_placeable != null)
            _placeable.OnRemovedEvent += DeleteItemsOnRemove;
    }

    private void OnDisable()
    {
        if (_placeable != null)
            _placeable.OnRemovedEvent -= DeleteItemsOnRemove;
    }

    public bool AcceptPalette(PaletteItem item)
    {
        if (item == null || !CanAcceptPalette)
            return false;

        _currentItem = item;
        _hasReachedCenter = false;
        _hasChosenOutput = false;
        return true;
    }

    private void Update()
    {
        if (_currentItem == null || _placeable == null || !_placeable.IsPlaced || _placeable.Grid == null)
            return;

        FactoryGridManager grid = _placeable.Grid;
        Vector3 currentCenter = grid.CellToWorldCenter(_placeable.GridPosition);

        float globalMult = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.GetGlobalMultiplier(SkillTarget.AllConveyors)
            : 1f;
        float effectiveSpeed = moveSpeed * _placeable.LocalSpeedMultiplier * globalMult;
        float step = effectiveSpeed * Time.deltaTime;

        // 1. Pull incoming palette to the center of the splitter tile first
        if (!_hasReachedCenter)
        {
            _currentItem.transform.position = Vector3.MoveTowards(
                _currentItem.transform.position,
                currentCenter,
                step
            );

            if (Vector3.Distance(_currentItem.transform.position, currentCenter) <= 0.02f)
            {
                _currentItem.transform.position = currentCenter;
                _hasReachedCenter = true;
            }
            return;
        }

        // 2. Pick Right or Left output (alternating, with fallback if one side is blocked)
        if (!_hasChosenOutput)
        {
            if (!TryPickOutputDirection(grid, out _chosenOutputDir))
                return; // Wait at center until either side can accept

            _hasChosenOutput = true;
        }

        // 3. Move palette toward the chosen side cell and hand off
        Vector2Int targetCell = _placeable.GridPosition + _chosenOutputDir;
        Vector3 targetCenter = grid.CellToWorldCenter(targetCell);

        _currentItem.transform.position = Vector3.MoveTowards(
            _currentItem.transform.position,
            targetCenter,
            step
        );

        if (sellArea != null && sellArea.ContainsWorldPoint(_currentItem.transform.position))
        {
            PaletteItem sold = _currentItem;
            ClearCurrentItem();
            sellArea.SellPalette(sold);
            return;
        }

        if (Vector3.Distance(_currentItem.transform.position, targetCenter) <= handoffDistance)
        {
            if (TryGetValidReceiver(grid, _chosenOutputDir, out IPaletteReceiver receiver) &&
                receiver.AcceptPalette(_currentItem))
            {
                ClearCurrentItem();
            }
            else
            {
                // Output became blocked or removed mid-move; re-evaluate next frame
                _hasChosenOutput = false;
            }
        }
    }

    private bool TryPickOutputDirection(FactoryGridManager grid, out Vector2Int chosenDir)
    {
        Vector2Int forward = _placeable.FacingDirection;
        Vector2Int rightDir = new Vector2Int(forward.y, -forward.x);
        Vector2Int leftDir = new Vector2Int(-forward.y, forward.x);

        Vector2Int primaryDir = _sendRightNext ? rightDir : leftDir;
        Vector2Int secondaryDir = _sendRightNext ? leftDir : rightDir;

        if (TryGetValidReceiver(grid, primaryDir, out _))
        {
            chosenDir = primaryDir;
            _sendRightNext = !_sendRightNext;
            return true;
        }

        if (TryGetValidReceiver(grid, secondaryDir, out _))
        {
            chosenDir = secondaryDir;
            // Keep _sendRightNext pointing at primaryDir so it gets priority once it clears
            return true;
        }

        chosenDir = Vector2Int.zero;
        return false;
    }

    private bool TryGetValidReceiver(FactoryGridManager grid, Vector2Int dir, out IPaletteReceiver receiver)
    {
        receiver = null;
        Vector2Int targetCell = _placeable.GridPosition + dir;
        Vector3 targetCenter = grid.CellToWorldCenter(targetCell);

        if (grid.TryGetItemAt(targetCell, out PlaceableItem neighbor))
        {
            // Prevent pushing a palette backward into a belt/machine facing into the splitter
            if (neighbor.FacingDirection == -dir)
                return false;

            if (neighbor.TryGetComponent(out IPaletteReceiver gridReceiver) && gridReceiver.CanAcceptPalette)
            {
                receiver = gridReceiver;
                return true;
            }
        }

        if (sellArea != null && sellArea.ContainsWorldPoint(targetCenter))
        {
            receiver = sellArea;
            return true;
        }

        return false;
    }

    private void ClearCurrentItem()
    {
        _currentItem = null;
        _hasReachedCenter = false;
        _hasChosenOutput = false;
    }

    
    public void DeleteItemsOnRemove()
    {
        if (_currentItem != null)
        {
            Destroy(_currentItem.gameObject);
            ClearCurrentItem();
        }
    }
}