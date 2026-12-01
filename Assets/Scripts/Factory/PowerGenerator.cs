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
