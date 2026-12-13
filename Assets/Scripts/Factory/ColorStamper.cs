using System;
using System.Diagnostics.Metrics;
using Unity.Mathematics;
using UnityEngine;


public enum StamperColor
{
    RED,
    GREEN,
    BLUE
}
public class ColorStamper : MonoBehaviour, IPaletteReceiver
{
   [Header("Stamper Settings")]
    public StamperColor stampColor = StamperColor.RED;
    public float stampBaseValue = 5f;
    public float moveSpeed = 2.5f;
    public float stampDuration = 0.25f;
    public float actionPowerCost = 20f;

    public SellArea sellArea;

    private PlaceableItem _placeable;
    public PaletteItem _currentItem;
    private bool _hasStamped;
    private float _stampTimer;

    private float OGStampValue;

    
    public bool CanAcceptPalette => _currentItem == null && _placeable != null && _placeable.IsPlaced;

    private void Awake()
    {
        OGStampValue = stampBaseValue;
        _placeable = GetComponent<PlaceableItem>();
        if (sellArea == null)
            sellArea = FindAnyObjectByType<SellArea>();

    }

    ////private void OnEnable()
    ////{
    ////    _placeable.OnRemovedEvent += HandleRemoved;
    ////}

    //private void OnDisable()
    //{
    //    _placeable.OnRemovedEvent -= HandleRemoved;
    //}

    public bool AcceptPalette(PaletteItem item)
    {
        if (!CanAcceptPalette || item == null)
            return false;

        _currentItem = item;
        _hasStamped = false;
        _stampTimer = 0f;
        return true;
    }

    public void RaiseStampValue(float level)
    {
        if (level <= 9)
        {
            stampBaseValue = (level + OGStampValue)* 1;
        }
        else if (level <= 19)
        {
            stampBaseValue = (level + OGStampValue) * 1.1f;
        }
        else if (level <= 29)
        {
            stampBaseValue = (level + OGStampValue) * 1.3f;
        }
        else if (level <= 39)
        {
            stampBaseValue = (level + OGStampValue) * 1.6f;
        }
        else if (level <= 49)
        {
            stampBaseValue = (level + OGStampValue) * 2f;
        }
        else if (level <= 59)
        {
            stampBaseValue = (level + OGStampValue) * 2.5f;
        }
        else if (level <= 69)
        {
            stampBaseValue = (level + OGStampValue) * 3.1f;
        }
        else if (level <= 79)
        {
            stampBaseValue = (level + OGStampValue) * 3.8f;
        }
        else if (level <= 89)
        {
            stampBaseValue = (level + OGStampValue) * 4.6f;
        }
        else if (level <= 100)
        {
            stampBaseValue = (level + OGStampValue) * 5.5f;
        }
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

            SkillTarget colorTarget = stampColor switch
            {
                StamperColor.RED => SkillTarget.RedStampers,
                StamperColor.GREEN => SkillTarget.GreenStampers,
                StamperColor.BLUE => SkillTarget.BlueStampers,
                _ => SkillTarget.None
            };

            float globalMult = ProgressionManager.Instance != null
                ? ProgressionManager.Instance.GetGlobalMultiplier(colorTarget)
                  * ProgressionManager.Instance.GetGlobalMultiplier(SkillTarget.AllStampers)
                : 1f;
            Debug.Log(globalMult);

            float effectiveStampDuration = stampDuration / (_placeable.LocalSpeedMultiplier * globalMult);
            _stampTimer += Time.deltaTime;
            if (_stampTimer < effectiveStampDuration)
                return;

            var data = _currentItem.Data;
           // bool canOverwriteBlank = data != null && data.IsFull && data.slots.Contains(ColorType.BLANK);
            bool hasEmptySlot = data != null && !data.IsFull;

           if (!hasEmptySlot)
            {
                // Full of real colors: pass straight through without costing power
                _hasStamped = true;
            }
            else
            {
                // Consume power BEFORE modifying slots so a failed check doesn't strip BLANK
                if (ResourceManager.Instance != null && !ResourceManager.Instance.TryConsumePower(actionPowerCost))
                    return;

                // if (canOverwriteBlank)
                //     data.slots.Remove(ColorType.BLANK);
                float ColorSpecificValueBonus = ProgressionManager.Instance != null
                ? ProgressionManager.Instance.GetColorSpecificValueMultiplier(colorTarget) 
                : 1f;

                _currentItem.TryAddColor(ToColorType(stampColor), stampBaseValue * ColorSpecificValueBonus);
                string resultColor = _currentItem.Data != null ? _currentItem.Data.GetResultLabel() : "Unknown";
                AnalyticsManager.Instance?.TrackPaletteStamped(stampColor.ToString(), resultColor);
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
        IPaletteReceiver receiver = null;

       if (_placeable.Grid.TryGetItemAt(outputCell, out PlaceableItem neighbor))
            neighbor.TryGetComponent(out receiver);

        if (receiver == null && sellArea != null &&
            sellArea.ContainsWorldPoint(_placeable.Grid.CellToWorldCenter(outputCell)))
        {
            receiver = sellArea;
        }

        if (receiver != null && receiver.CanAcceptPalette)
        {
            PaletteItem itemToSend = _currentItem;
            _currentItem = null;
            receiver.AcceptPalette(itemToSend);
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

    public void HandleRemoved()
    {
        if (_currentItem != null)
        {
            Destroy(_currentItem.gameObject);
            _currentItem = null;
        }
    }
}
