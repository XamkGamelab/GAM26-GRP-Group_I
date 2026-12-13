using UnityEngine;

public class PowerGenerator : MonoBehaviour
{
    [Header("Power Output")]
    public float capacityBonus = 100; // Group A: raises MaxPower; Group B: raises MaxPower pool
    public float regenBonus = 8;      // Group B: adds PowerRegenPerSecond

    private PlaceableItem _placeable;
    private bool _isContributing;

    private void Awake()
    {
        _placeable = GetComponent<PlaceableItem>();

    }


    public void RaiseGeneration(float level)
    {
        if (level <= 100)
        {
            HandleRemoved();
            capacityBonus = (level + capacityBonus) * 1.01f;
            regenBonus = (regenBonus) * (1f + _placeable.speedBonusPerLevel);
            HandlePlaced(new Vector2Int(0,0) , new Vector2Int(0, 0));
            _placeable.speedBonusPerLevel = _placeable.speedBonusPerLevel * (1f + _placeable.speedBonusPerLevel);
        }
        //else if (level <= 49)
        //{
        //    HandleRemoved();
        //    capacityBonus = (level + capacityBonus) * 1.02f;
        //    regenBonus = (level + regenBonus) * 1.02f;
        //    HandlePlaced(new Vector2Int(0, 0), new Vector2Int(0, 0));
        //    _placeable.speedBonusPerLevel = _placeable.speedBonusPerLevel * (1 + _placeable.speedBonusPerLevel);
        //}
        //else if (level <= 74)
        //{
        //    HandleRemoved();
        //    capacityBonus = (level + capacityBonus) * 1.03f;
        //    regenBonus = (level + regenBonus) * 1.03f;
        //    HandlePlaced(new Vector2Int(0, 0), new Vector2Int(0, 0));
        //    _placeable.speedBonusPerLevel = _placeable.speedBonusPerLevel * (1 + _placeable.speedBonusPerLevel);
        //}
        //else if (level <= 100)
        //{
        //    HandleRemoved();
        //    capacityBonus = (level + capacityBonus) * 1.04f;
        //    regenBonus = (level + regenBonus) * 0.04f;
        //    HandlePlaced(new Vector2Int(0, 0), new Vector2Int(0, 0));
        //    _placeable.speedBonusPerLevel = _placeable.speedBonusPerLevel * (1 + _placeable.speedBonusPerLevel);
        //}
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
