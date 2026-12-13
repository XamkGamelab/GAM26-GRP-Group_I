using System;
using System.Collections;
using UnityEngine;

public interface IPaletteReceiver
{
    bool CanAcceptPalette {get;}
    bool AcceptPalette(PaletteItem item);

}

public class PlaceableItem : MonoBehaviour
{
[Header("Metadata")]
    public string itemId = "belt";
    public float moneyCost = 10;
    public float powerCost = 5;
    [Header("Local Machine Upgrades")]
    public int level = 0;
    public int maxLevel = 100;
    public float baseUpgradeCost = 5f;
    public float upgradeCostGrowth = 1.15f;
    public float speedBonusPerLevel = 0.25f; // +25% per level

    [Header("Skill Tree Unlock")]
[Tooltip("Leave empty if unlocked from the start. Otherwise match UpgradeItem.id (e.g., unlock_red_stamper).")]
public string requiredUnlockId = "";

    public float TotalInvestedMoney { get; private set; }



    public Vector2Int GridPosition { get; private set; }
    public Vector2Int FacingDirection { get; private set; } = Vector2Int.right;

 
    public bool IsPlaced { get; private set; }
    public FactoryGridManager Grid { get; private set; }

    public float NextUpgradeCost => Mathf.Round(baseUpgradeCost * Mathf.Pow(upgradeCostGrowth, level ));
    public bool CanUpgrade => level < maxLevel;
    public float LocalSpeedMultiplier => 1f + (level) * speedBonusPerLevel;

    public event Action<Vector2Int, Vector2Int> OnPlacedEvent;
    public event Action OnRemovedEvent;
    public event Action<Vector2Int> OnDirectionChangedEvent;

    private void Start()
    {
        TotalInvestedMoney = (float)moneyCost;
    }

    public bool TryUpgrade()
    {
        if (!CanUpgrade || ResourceManager.Instance == null) return false;

        float cost = NextUpgradeCost;
        if (!ResourceManager.Instance.TrySpendMoney(cost)) return false;

        level++;

        if (itemId == "color_stamper_blue" || itemId == "color_stamper_green" || itemId == "color_stamper_red")
            {
                GetComponentInParent<ColorStamper>().RaiseStampValue(level); 
            }

        if (itemId == "power_generator")
            {
                GetComponentInParent<PowerGenerator>().RaiseGeneration(level);
            }
                

        TotalInvestedMoney += cost;

        AnalyticsManager.Instance?.TrackUpgradePurchased($"machine_{itemId}", level, cost, "money");
        return true;
    }

    public void OnPlaced(FactoryGridManager grid, Vector2Int cell, Vector2Int direction)
    {
        Grid = grid;
        GridPosition = cell;
        IsPlaced = true;
        SetDirection(direction);

        OnPlacedEvent?.Invoke(cell, direction);
    }

    public void OnRemoved()
    {

        IsPlaced = false;
        OnRemovedEvent?.Invoke();
   
    }



    public void SetDirection(Vector2Int direction)
    {
        FacingDirection = direction;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        OnDirectionChangedEvent?.Invoke(direction);
    }

    public void RotateClockwise()
    {
        SetDirection(new Vector2Int(FacingDirection.y, -FacingDirection.x));
    }
}

