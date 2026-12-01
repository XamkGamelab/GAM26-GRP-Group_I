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

    [SerializeField] private float refundRate = 0.1f;

    [Header("Default Power Settings (Overridden by ABTestManager)")]
    [SerializeField] private PowerMode defaultPowerMode = PowerMode.CapacityCeiling;
    [SerializeField] private float startingMaxPower = 100;
    [SerializeField] private float startingRegenPerSecond = 10;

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
        if (CurrentPower >= MaxPower || PowerRegenPerSecond <= 0) return;

        CurrentPower = Mathf.Min(MaxPower, CurrentPower + PowerRegenPerSecond * Time.deltaTime);
        NotifyPowerChanged();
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

    public void ReservePower(float powerCost)
    {
        if (Mode != PowerMode.CapacityCeiling || powerCost <= 0) return;
        UsedPower += powerCost;
        NotifyPowerChanged();
    }

    public void ReleasePower(float powerCost)
    {
        if (Mode != PowerMode.CapacityCeiling || powerCost <= 0) return;
        UsedPower = Mathf.Max(0f, UsedPower - powerCost);
        NotifyPowerChanged();
    }

    public void SetUsedCapacity(float used)
{
    if (Mode != PowerMode.CapacityCeiling) return;
    UsedPower = Mathf.Max(0f, used);
    NotifyPowerChanged();
}

    /// <summary>
    /// Used by Group B (DrainablePool) when a machine or combiner runs an action.
    /// Always returns true in Group A.
    /// </summary>
    public bool TryConsumePower(float amount)
    {
        if (Mode != PowerMode.DrainablePool || amount <= 0)
            return true;

        if (CurrentPower < amount)
            return false;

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
        if (!CanAffordPlaceable(moneyCost, powerCost))
            return false;

        if (moneyCost > 0)
        {
            Money -= moneyCost;
            OnMoneyChanged?.Invoke(Money);
        }

        if (Mode == PowerMode.CapacityCeiling && powerCost > 0)
        {
            UsedPower += powerCost;
            NotifyPowerChanged();
        }

        return true;
    }

    public void RefundPlaceable(float moneyRefund, float powerCost)
    {
        if (moneyRefund > 0)
            AddMoney(moneyRefund * refundRate);

        if (powerCost > 0)
            ReleasePower(powerCost);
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
