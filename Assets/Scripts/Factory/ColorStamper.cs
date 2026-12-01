using UnityEngine;
using UnityEngine.Analytics;

public enum StamperColor
{
    RED,
    GREEN,
    BLUE
}
public class ColorStamper : MonoBehaviour
{
   [Header("Stamper Settings")]
    public StamperColor stampColor = StamperColor.RED;
    public float moveSpeed = 2.5f;
    public float stampDuration = 0.25f;
    public float actionPowerCost = 20f;

    private PlaceableItem _placeable;
    private PaletteItem _currentItem;
    private bool _hasStamped;
    private float _stampTimer;

    // Belts check this before handing a palette over (1 palette at a time)
    public bool CanAcceptPalette => _currentItem == null && _placeable != null && _placeable.IsPlaced;

    private void Awake()
    {
        _placeable = GetComponent<PlaceableItem>();
    }

    private void OnEnable()
    {
        _placeable.OnRemovedEvent += HandleRemoved;
    }

    private void OnDisable()
    {
        _placeable.OnRemovedEvent -= HandleRemoved;
    }

    public bool AcceptPalette(PaletteItem item)
    {
        if (!CanAcceptPalette || item == null)
            return false;

        _currentItem = item;
        _hasStamped = false;
        _stampTimer = 0f;
        return true;
    }

    private void Update()
    {
        if (_currentItem == null)
            return;

        // 1. Move palette to the center of the stamper
        if (Vector3.Distance(_currentItem.transform.position, transform.position) > 0.02f)
        {
            _currentItem.transform.position = Vector3.MoveTowards(
                _currentItem.transform.position,
                transform.position,
                moveSpeed * Time.deltaTime
            );
            return;
        }

        _currentItem.transform.position = transform.position;

        // 2. Stamp the palette once it reaches the center
        if (!_hasStamped)
        {
            _stampTimer += Time.deltaTime;
            if (_stampTimer < stampDuration)
                return;

            // If palette is already full (4 slots), skip power cost and pass it through
            if (_currentItem.Data != null && _currentItem.Data.IsFull)
            {
                if(_currentItem.Data.slots.Contains(ColorType.BLANK))
                {
                    _currentItem.Data.slots.Remove(ColorType.BLANK);
                    // Hold the palette here if out of power (Group B drainable mode)
                    if (ResourceManager.Instance != null && !ResourceManager.Instance.TryConsumePower(actionPowerCost))
                    return;

                
                _currentItem.TryAddColor(ToColorType(stampColor));
                _hasStamped = true;
                }
                else
                _hasStamped = true;
            }
            else
            {
                // Hold the palette here if out of power (Group B drainable mode)
                if (ResourceManager.Instance != null && !ResourceManager.Instance.TryConsumePower(actionPowerCost))
                    return;

                
                _currentItem.TryAddColor(ToColorType(stampColor));
                _hasStamped = true;
            }
        }

        // 3. Hand off to the conveyor belt (or another stamper) in front
        TrySendToOutput();
    }

    private void TrySendToOutput()
    {
        if (_placeable == null || !_placeable.IsPlaced || _placeable.Grid == null)
            return;

        Vector2Int outputCell = _placeable.GridPosition + _placeable.FacingDirection;
        if (!_placeable.Grid.TryGetItemAt(outputCell, out PlaceableItem neighbor))
            return;

        if (neighbor.TryGetComponent(out ConveyorBelt nextBelt) && nextBelt.CanAcceptPalette)
        {
            PaletteItem itemToSend = _currentItem;
            _currentItem = null;
            nextBelt.AcceptPalette(itemToSend);
        }
        else if (neighbor.TryGetComponent(out ColorStamper nextStamper) && nextStamper.CanAcceptPalette)
        {
            PaletteItem itemToSend = _currentItem;
            _currentItem = null;
            nextStamper.AcceptPalette(itemToSend);
        }
    }

    private ColorType ToColorType(StamperColor color)
    {
        return color switch
        {
            StamperColor.RED => ColorType.RED,
            StamperColor.GREEN => ColorType.GREEN,
            StamperColor.BLUE => ColorType.BLUE,
            _ => ColorType.RED
        };
    }

    private void HandleRemoved()
    {
        if (_currentItem != null)
        {
            Destroy(_currentItem.gameObject);
            _currentItem = null;
        }
    }
}
