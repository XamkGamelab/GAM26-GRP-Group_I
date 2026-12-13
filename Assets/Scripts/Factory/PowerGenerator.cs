using UnityEngine;

public class PowerGenerator : MonoBehaviour
{
    [Header("Power Output")]
    public float capacityBonus = 100; // Group A: raises MaxPower; Group B: raises MaxPower pool
    public float regenBonus = 8;      // Group B: adds PowerRegenPerSecond

    private float capacityRaisedByLV = 50;
    private float RegenRaisedByLV = 8;

    private PlaceableItem _placeable;
    private bool _isContributing;

    private void Awake()
    {
        _placeable = GetComponent<PlaceableItem>();
    }


    public void RaiseGeneration(float level)
    {
        if (level <= 9)
        {
            capacityBonus = (level + capacityRaisedByLV) * 1;
            regenBonus = (level + RegenRaisedByLV) * 1;
        }
        else if (level <= 19)
        {
            capacityBonus = (level + capacityRaisedByLV) * 1.1f;
            regenBonus = (level + RegenRaisedByLV) * 1.1f;
        }
        else if (level <= 29)
        {
            capacityBonus = (level + capacityRaisedByLV) * 1.3f;
            regenBonus = (level + RegenRaisedByLV) * 1.3f;
        }
        else if (level <= 39)
        {
            capacityBonus = (level + capacityRaisedByLV) * 1.6f;
            regenBonus = (level + RegenRaisedByLV) * 1.6f;
        }
        else if (level <= 49)
        {
            capacityBonus = (level + capacityRaisedByLV) * 2f;
            regenBonus = (level + RegenRaisedByLV) * 2f;
        }
        else if (level <= 59)
        {
            capacityBonus = (level + capacityRaisedByLV) * 2.5f;
            regenBonus = (level + RegenRaisedByLV) * 2.5f;
        }
        else if (level <= 69)
        {
            capacityBonus = (level + capacityRaisedByLV) * 3.1f;
            regenBonus = (level + RegenRaisedByLV) * 3.1f;
        }
        else if (level <= 79)
        {
            capacityBonus = (level + capacityRaisedByLV) * 3.8f;
            regenBonus = (level + RegenRaisedByLV) * 3.8f;
        }
        else if (level <= 89)
        {
            capacityBonus = (level + capacityRaisedByLV) * 4.6f;
            regenBonus = (level + RegenRaisedByLV) * 4.6f;
        }
        else if (level <= 100)
        {
            capacityBonus = (level + capacityRaisedByLV) * 5.5f;
            regenBonus = (level + RegenRaisedByLV) * 5.5f;
        }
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

    private void HandlePlaced(Vector2Int cell, Vector2Int direction)
    {
        if (_isContributing || ResourceManager.Instance == null) return;

        ResourceManager.Instance.AddMaxPower(capacityBonus);
        ResourceManager.Instance.AddPowerRegen(regenBonus);
        _isContributing = true;
    }

    private void HandleRemoved()
    {
        if (!_isContributing || ResourceManager.Instance == null) return;

        ResourceManager.Instance.RemoveMaxPower(capacityBonus);
        ResourceManager.Instance.RemovePowerRegen(regenBonus);
        _isContributing = false;
    }
    
}
