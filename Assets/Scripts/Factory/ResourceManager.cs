using UnityEngine;
using System;

public enum PowerMode
{
    CapacityCeiling,
    DrainablePool
}

public class ResourceManager : MonoBehaviour
{
   public static ResourceManager Instance { get; private set; }

    [Header("Starting Money")]
    [SerializeField] private float startingMoney = 100;

    

    [Header("Default Power Settings (Overridden by ABTestManager)")]
    [SerializeField] private PowerMode defaultPowerMode = PowerMode.CapacityCeiling;
    [SerializeField] private float startingMaxPower = 100;
    [SerializeField] private float startingRegenPerSecond = 10;

    [SerializeField] private float refundRate = 0.1f;
    public float RefundRate => refundRate;

    private float _powerConsumedInWindow;
    private float _rateWindowTimer;

    // --- State ---


    public float Money { get; private set; }

    

    public PowerMode Mode { get; private set; }
    public float MaxPower { get; private set; }
    public float UsedPower { get; private set; }           // Group A
    public float CurrentPower { get; private set; }        // Group B
    public float PowerRegenPerSecond { get; private set; } // Group B

    public float AvailablePower => Mode == PowerMode.CapacityCeiling
        ? Mathf.Max(0f, MaxPower - UsedPower)
        : CurrentPower;

    // --- Rule 1: Separate Events (prevents Group B regen from redrawing Money UI) ---
    public event Action<float> OnMoneyChanged;
    public event Action<float, float> OnPowerChanged; // (displayedValue, maxPower)

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        Money = startingMoney;
        ConfigurePower(defaultPowerMode, startingMaxPower, startingRegenPerSecond);
    }

    private void Update()
{
    if (Mode != PowerMode.DrainablePool) return;

    if (CurrentPower < MaxPower && PowerRegenPerSecond > 0)
    {
        CurrentPower = Mathf.Min(MaxPower, CurrentPower + PowerRegenPerSecond * Time.deltaTime);
        NotifyPowerChanged();
    }

    // Group B: check if 1-second consumption rate exceeds production (regen) rate
    _rateWindowTimer += Time.deltaTime;
    if (_rateWindowTimer >= 1f)
    {
        float consumptionRate = _powerConsumedInWindow / _rateWindowTimer;
        if (consumptionRate > PowerRegenPerSecond)
        {
            AnalyticsManager.Instance?.TrackEnergyLimitReached(
                "consumption_exceeds_production",
                consumptionRate,
                PowerRegenPerSecond
            );
        }

        _powerConsumedInWindow = 0f;
        _rateWindowTimer = 0f;
    }
}

    // --- Rule 3: External Configuration (called by ABTestManager / SaveLoader / Upgrades) ---

    public void ConfigurePower(PowerMode mode, float maxPower, float regenPerSecond = 0)
    {
        Mode = mode;
        MaxPower = Mathf.Max(0f, maxPower);
        PowerRegenPerSecond = Mathf.Max(0f, regenPerSecond);
        CurrentPower = MaxPower;
        NotifyPowerChanged();
    }

    public void SetMoney(float amount)
    {
        Money = Mathf.Max(0f, amount);
        OnMoneyChanged?.Invoke(Money);
    }

    public void AddMaxPower(float amount)
    {
        if (amount <= 0) return;
        MaxPower += amount;
        if (Mode == PowerMode.DrainablePool)
            CurrentPower = Mathf.Min(MaxPower, CurrentPower + amount);

        NotifyPowerChanged();
    }

    public void AddPowerRegen(float amount)
    {
        if (amount <= 0) return;
        PowerRegenPerSecond += amount;
    }

    public void RemoveMaxPower(float amount)
{
    if (amount <= 0) return;
        MaxPower = Mathf.Max(0f, MaxPower - amount);

    if (Mode == PowerMode.DrainablePool)
            CurrentPower = Mathf.Min(CurrentPower, MaxPower);

    NotifyPowerChanged();
}

public void RemovePowerRegen(float amount)
{
    if (amount <= 0) return;
    PowerRegenPerSecond = Mathf.Max(0f, PowerRegenPerSecond - amount);
}

    // --- Money Operations ---

    public bool CanAffordMoney(float cost) => cost <= 0 || Money >= cost;

    public void AddMoney(float amount)
    {
        if (amount <= 0) return;
        Money += amount;
        OnMoneyChanged?.Invoke(Money);
    }

    public bool TrySpendMoney(float cost)
    {
        if (!CanAffordMoney(cost)) return false;
        if (cost > 0)
        {
            Money -= cost;
            OnMoneyChanged?.Invoke(Money);
        }
        return true;
    }

    // --- Power Operations ---

    public bool CanPlaceWithPower(float powerCost)
    {
        if (Mode == PowerMode.DrainablePool || powerCost <= 0)
            return true;

        return UsedPower + powerCost <= MaxPower;
    }


public void SetUsedCapacity(float used)
{
    if (Mode != PowerMode.CapacityCeiling) return;

    float previous = UsedPower;
    UsedPower = Mathf.Max(0f, used);
    NotifyPowerChanged();

    if (MaxPower > 0f && UsedPower >= MaxPower && previous < MaxPower)
    {
        AnalyticsManager.Instance?.TrackEnergyLimitReached(
            "factory_capacity_reached",
            UsedPower,
            MaxPower
        );
    }
}

    /// <summary>
    /// Used by Group B (DrainablePool) when a machine or combiner runs an action.
    /// Always returns true in Group A.
    /// </summary>
    public bool TryConsumePower(float amount, string actionSource = "machine_action")
{
    if (Mode != PowerMode.DrainablePool || amount <= 0)
        return true;

    _powerConsumedInWindow += amount;

    if (CurrentPower < amount)
    {
        AnalyticsManager.Instance?.TrackEnergyLimitReached(
            $"power_pool_depleted:{actionSource}",
            amount,
            CurrentPower
        );
        return false;
    }

    CurrentPower -= amount;
    NotifyPowerChanged();
    return true;
}

    // --- Rule 2: Combined Atomic Placement Helpers ---

    public bool CanAffordPlaceable(float moneyCost, float powerCost)
    {
        return CanAffordMoney(moneyCost) && CanPlaceWithPower(powerCost);
    }

    public bool TryPurchasePlaceable(float moneyCost, float powerCost)
{
    if (!CanAffordMoney(moneyCost))
        return false;

    if (!CanPlaceWithPower(powerCost))
    {
        AnalyticsManager.Instance?.TrackEnergyLimitReached(
            "factory_capacity_exceeded",
            UsedPower + powerCost,
            MaxPower
        );
        return false;
    }

    if (moneyCost > 0)
    {
        Money -= moneyCost;
        OnMoneyChanged?.Invoke(Money);
    }

    return true;
}

   public float RefundPlaceable(float originalMoneyCost)
    {
        if (originalMoneyCost <= 0) return 0f;

        float refund = originalMoneyCost * refundRate;
        AddMoney(refund);
        return refund;
    }

    // --- UI Helpers ---

    public float GetPowerFillRatio()
    {
        if (MaxPower <= 0) return 0f;
        float value = Mode == PowerMode.CapacityCeiling ? UsedPower : CurrentPower;
        return Mathf.Clamp01(value / MaxPower);
    }

    public string GetPowerStatusText()
    {
        return Mode == PowerMode.CapacityCeiling
            ? $"Power: {UsedPower:F0} / {MaxPower:F0}"
            : $"Power: {CurrentPower:F0} / {MaxPower:F0}";
    }

    private void NotifyPowerChanged()
    {
        float primary = Mode == PowerMode.CapacityCeiling ? UsedPower : CurrentPower;
        OnPowerChanged?.Invoke(primary, MaxPower);
    }
}
