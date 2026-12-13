using System;
using System.Collections.Generic;
using UnityEngine;

public enum UpgradeEffectType
{
    SellValueMultiplier, // Increases money earned per sold palette
    MaxPowerBonus,       // Raises MaxPower (Group A ceiling / Group B tank)
    PowerRegenBonus,      // Raises Group B power regen per second
    SkillNode,           //raises node speed
    SkillNodeValue,      // raises node production value
    SkillNodeSpecial,     // used for upgrades which only apply under specific conditions
    UnlockMachine
}

public enum SkillTarget
{
    None,
    AllConveyors,
    PaletteGenerators,
    RedStampers,
    GreenStampers,
    BlueStampers,
    AllStampers
}

[Serializable]
public class UpgradeItem
{
    public string id = "sell_boost_1";
    public string displayName = "Better Pigments";
    public SkillTarget target = SkillTarget.None;
    public string prerequisiteId = ""; // Leave empty for root nodes
    public UpgradeEffectType effectType = UpgradeEffectType.SellValueMultiplier;

    [Header("Formula: baseCost * (costGrowth ^ level)")]
    public float baseCost = 50f;
    public float costGrowth = 1.5f;
    public float effectPerLevel = 0.25f; // e.g., +25% sell value, or +25 MaxPower
    public int maxLevel = 10;

    [HideInInspector] public int level = 0;

    public float CurrentCost => Mathf.Round(baseCost * Mathf.Pow(costGrowth, level));
    public bool IsMaxed => maxLevel > 0 && level >= maxLevel;
}

public enum MilestoneType
{
    TotalPalettesSold,
    UniqueColorsDiscovered,
    TotalMoneyReached
}

[Serializable]
public class MilestoneItem
{
    public string id = "milestone_first_10_sales";
    public string displayName = "Sell 10 Palettes";
    public MilestoneType type = MilestoneType.TotalPalettesSold;
    public float targetAmount = 10f;
    public float rewardMoney = 100f;

    [HideInInspector] public bool isCompleted = false;
}

public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance { get; private set; }

    [Header("Skill Tree Nodes (Edit Costs in Inspector)")]
public List<UpgradeItem> upgrades = new List<UpgradeItem>
{
    // --- Conveyors (2 speed nodes) ---
    new UpgradeItem { id = "belt_speed_1", displayName = "Belt Speed +10%", effectType = UpgradeEffectType.SkillNode, target = SkillTarget.AllConveyors, prerequisiteId = "unlock_red_stamper", baseCost = 50f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },
    new UpgradeItem { id = "belt_speed_2", displayName = "Belt Speed +10% II", effectType = UpgradeEffectType.SkillNode, target = SkillTarget.AllConveyors, prerequisiteId = "unlock_green_stamper", baseCost = 120f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },

    // --- Unlock Conveyor belt splitter
    new UpgradeItem { id = "unlock_splitter", displayName = "Unlock Conveyor Belt Splitter", effectType = UpgradeEffectType.UnlockMachine, target = SkillTarget.None, prerequisiteId = "", baseCost = 75f, costGrowth = 1f, effectPerLevel = 0f, maxLevel = 1 },

    // --- PALETTES

    // --- Palette Generators (2 speed nodes) ---
    new UpgradeItem { id = "gen_speed_1", displayName = "Generator Speed +10%", effectType = UpgradeEffectType.SkillNode, target = SkillTarget.PaletteGenerators, prerequisiteId = "palette_value_1", baseCost = 60f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },
    new UpgradeItem { id = "gen_speed_2", displayName = "Generator Speed +10% II", effectType = UpgradeEffectType.SkillNode, target = SkillTarget.PaletteGenerators, prerequisiteId = "gen_speed_1", baseCost = 150f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },

    // --- Base palette value (2 flat rate additions)
    new UpgradeItem { id = "palette_value_1", displayName = "palette value x2", effectType = UpgradeEffectType.SkillNodeValue, target = SkillTarget.PaletteGenerators, prerequisiteId = "unlock_red_stamper", baseCost = 60f, costGrowth = 1f, effectPerLevel = 2f, maxLevel = 1 },
    new UpgradeItem { id = "palette_value_2", displayName = "palette value x3", effectType = UpgradeEffectType.SkillNodeValue, target = SkillTarget.PaletteGenerators, prerequisiteId = "palette_value_1", baseCost = 60f, costGrowth = 1f, effectPerLevel = 3f, maxLevel = 1 },

    // --- first slot bonus
    new UpgradeItem { id = "palette_first_slot_bonus", displayName = "first color added +20% sell value", effectType = UpgradeEffectType.SkillNodeSpecial, target = SkillTarget.AllStampers, prerequisiteId = "palette_value_2", baseCost = 60f, costGrowth = 1f, effectPerLevel = 2f, maxLevel = 1 },


    // --- RED STAMPER

    // --- Unlock 
    new UpgradeItem { id = "unlock_red_stamper", displayName = "Unlock Red Stamper", effectType = UpgradeEffectType.UnlockMachine, target = SkillTarget.None, prerequisiteId = "", baseCost = 75f, costGrowth = 1f, effectPerLevel = 0f, maxLevel = 1 },

    // --- 2 speed nodes
    new UpgradeItem { id = "red_speed_1", displayName = "Red Speed +10%", effectType = UpgradeEffectType.SkillNode, target = SkillTarget.RedStampers, prerequisiteId = "unlock_red_stamper", baseCost = 100f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },
    new UpgradeItem { id = "red_speed_2", displayName = "Red Speed +10% II", effectType = UpgradeEffectType.SkillNode, target = SkillTarget.RedStampers, prerequisiteId = "red_speed_1", baseCost = 200f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },

    // --- 1 value upgrade
    new UpgradeItem { id = "red_value_1", displayName = "Red value +20%", effectType = UpgradeEffectType.SkillNodeValue, target = SkillTarget.RedStampers, prerequisiteId = "red_speed_1", baseCost = 200f, costGrowth = 1f, effectPerLevel = 0.20f, maxLevel = 1 },

    // --- 2 special effects
    new UpgradeItem { id = "red_last_bonus", displayName = "last color added red +20% sell value", effectType = UpgradeEffectType.SkillNodeSpecial, target = SkillTarget.RedStampers, prerequisiteId = "red_value_1", baseCost = 200f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },
    new UpgradeItem { id = "red_mult_bonus", displayName = "2+ red on palette +15% sell value", effectType = UpgradeEffectType.SkillNodeSpecial, target = SkillTarget.RedStampers, prerequisiteId = "red_speed_2", baseCost = 200f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },


    // --- GREEN STAMPER

    // --- Unlock
    new UpgradeItem { id = "unlock_green_stamper", displayName = "Unlock Green Stamper", effectType = UpgradeEffectType.UnlockMachine, target = SkillTarget.None, prerequisiteId = "", baseCost = 125f, costGrowth = 1f, effectPerLevel = 0f, maxLevel = 1 },

    // --- 2 speed nodes
    new UpgradeItem { id = "green_speed_1", displayName = "Green Speed +10%", effectType = UpgradeEffectType.SkillNode, target = SkillTarget.GreenStampers, prerequisiteId = "unlock_green_stamper", baseCost = 150f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },
    new UpgradeItem { id = "green_speed_2", displayName = "Green Speed +10% II", effectType = UpgradeEffectType.SkillNode, target = SkillTarget.GreenStampers, prerequisiteId = "green_speed_1", baseCost = 300f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },

    // --- 2 value upgrade
    new UpgradeItem { id = "green_value_1", displayName = "green value +20%", effectType = UpgradeEffectType.SkillNodeValue, target = SkillTarget.RedStampers, prerequisiteId = "green_speed_1", baseCost = 200f, costGrowth = 1f, effectPerLevel = 0.20f, maxLevel = 1 },
    new UpgradeItem { id = "green_value_2", displayName = "green value +20%", effectType = UpgradeEffectType.SkillNodeValue, target = SkillTarget.RedStampers, prerequisiteId = "green_value_1", baseCost = 200f, costGrowth = 1f, effectPerLevel = 0.20f, maxLevel = 1 },

    // --- 1 special effects
    new UpgradeItem { id = "green_mult_bonus", displayName = "2+ red on palette +15% sell value", effectType = UpgradeEffectType.SkillNodeSpecial, target = SkillTarget.RedStampers, prerequisiteId = "green_speed_2", baseCost = 200f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },


    // --- BLUE STAMPER

    // --- Unlock
    new UpgradeItem { id = "unlock_blue_stamper", displayName = "Unlock Blue Stamper", effectType = UpgradeEffectType.UnlockMachine, target = SkillTarget.None, prerequisiteId = "", baseCost = 175f, costGrowth = 1f, effectPerLevel = 0f, maxLevel = 1 },

    // --- 2 speed nodes
    new UpgradeItem { id = "blue_speed_1", displayName = "Blue Speed +10%", effectType = UpgradeEffectType.SkillNode, target = SkillTarget.BlueStampers, prerequisiteId = "unlock_blue_stamper", baseCost = 225f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },
    new UpgradeItem { id = "blue_speed_2", displayName = "Blue Speed +10% II", effectType = UpgradeEffectType.SkillNode, target = SkillTarget.BlueStampers, prerequisiteId = "blue_speed_1", baseCost = 400f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },

    // --- 2 value upgrade
    new UpgradeItem { id = "blue_value_1", displayName = "blue value +20%", effectType = UpgradeEffectType.SkillNodeValue, target = SkillTarget.RedStampers, prerequisiteId = "blue_speed_1", baseCost = 200f, costGrowth = 1f, effectPerLevel = 0.20f, maxLevel = 1 },
    new UpgradeItem { id = "blue_value_2", displayName = "blue value +20%", effectType = UpgradeEffectType.SkillNodeValue, target = SkillTarget.RedStampers, prerequisiteId = "blue_value_1", baseCost = 200f, costGrowth = 1f, effectPerLevel = 0.20f, maxLevel = 1 },
    
    // --- 1 special effects
     new UpgradeItem { id = "¨blue_mult_bonus", displayName = "2+ blue on palette +15% sell value", effectType = UpgradeEffectType.SkillNodeSpecial, target = SkillTarget.RedStampers, prerequisiteId = "blue_speed_2", baseCost = 200f, costGrowth = 1f, effectPerLevel = 0.10f, maxLevel = 1 },
};

    [Header("Placeholder Milestones (Edit in Inspector)")]
    public List<MilestoneItem> milestones = new List<MilestoneItem>
    {
        new MilestoneItem { id = "milestone_10_palettes", displayName = "Sell 10 Palettes", type = MilestoneType.TotalPalettesSold, targetAmount = 10, rewardMoney = 50 },
        new MilestoneItem { id = "milestone_3_colors", displayName = "Discover 3 Unique Colors", type = MilestoneType.UniqueColorsDiscovered, targetAmount = 3, rewardMoney = 100 },
        new MilestoneItem { id = "milestone_500_money", displayName = "Reach $500", type = MilestoneType.TotalMoneyReached, targetAmount = 500, rewardMoney = 150 }
    };

    

    // Multiplies palette payouts in SellArea
    public float SellValueMultiplier { get; private set; } = 1f;

    // Simple progress counters
    public int TotalPalettesSold { get; private set; }
    private readonly HashSet<string> _discoveredColors = new HashSet<string>();
    public int UniqueColorsCount => _discoveredColors.Count;

    public event Action OnProgressionChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        LoadProgress();
        RecalculateSellMultiplier();
    }

    public bool IsUnlocked(UpgradeItem node)
    {
        if (string.IsNullOrEmpty(node.prerequisiteId)) return true;
        var parent = upgrades.Find(u => u.id == node.prerequisiteId);
        return parent != null && parent.level > 0;
    }

    public bool IsUpgradePurchased(string upgradeId)
{
    if (string.IsNullOrEmpty(upgradeId)) return true;
    var upgrade = upgrades.Find(u => u.id == upgradeId);
    return upgrade != null && upgrade.level > 0;
}

    public float GetGlobalMultiplier(SkillTarget target)
    {
        float bonus = 0f;
        foreach (var u in upgrades)
        {
            if (u.target == target && u.level > 0 && u.effectType == UpgradeEffectType.SkillNode)
                bonus += u.level * u.effectPerLevel;
        }
        return 1f + bonus;
    }

    // --- Upgrades ---

    public bool TryBuyUpgrade(string upgradeId)
    {
        UpgradeItem upgrade = upgrades.Find(u => u.id == upgradeId);
        if (upgrade == null || upgrade.IsMaxed || !IsUnlocked(upgrade) || ResourceManager.Instance == null)
            return false;

        float cost = upgrade.CurrentCost;

        if (!ResourceManager.Instance.TrySpendMoney(cost))
            return false;

        upgrade.level++;
        ApplyUpgradeEffect(upgrade);

        PlayerPrefs.SetInt("Upg_" + upgrade.id, upgrade.level);
        PlayerPrefs.Save();

        AnalyticsManager.Instance?.TrackUpgradePurchased(upgrade.id, upgrade.level, cost, "money");
        OnProgressionChanged?.Invoke();
        return true;
    }
    private void ApplyUpgradeEffect(UpgradeItem upgrade)
    {
        switch (upgrade.effectType)
        {
            case UpgradeEffectType.SellValueMultiplier:
                RecalculateSellMultiplier();
                break;
            case UpgradeEffectType.MaxPowerBonus:
                ResourceManager.Instance?.AddMaxPower(upgrade.effectPerLevel);
                break;
            case UpgradeEffectType.PowerRegenBonus:
                ResourceManager.Instance?.AddPowerRegen(upgrade.effectPerLevel);
                break;
            //case UpgradeEffectType.SkillNode:

            //    switch (upgrade.target)
            //    {
            //        case SkillTarget.RedStampers:
            //            break;
            //        case SkillTarget.GreenStampers:
            //            break;
            //        case SkillTarget.BlueStampers:
            //            break;
            //        case SkillTarget.PaletteGenerators:
            //            PaletteGenerator.AddPaletteBaseValue(upgrade.effectPerLevel);
            //            break;
            //    }


           // case UpgradeEffectType
        }
    }

    public float GetColorSpecificValueMultiplier(SkillTarget target)
    {
        float bonus = 0f;
        foreach (var u in upgrades)
        {
            if (u.target == target && u.level > 0 && u.effectType == UpgradeEffectType.SkillNodeValue)
                bonus += u.level * u.effectPerLevel;
        }
        return 1f + bonus;
    }

    private void RecalculateSellMultiplier()
    {
        float mult = 1f;
        foreach (var u in upgrades)
        {
            if (u.effectType == UpgradeEffectType.SellValueMultiplier)
                mult += u.level * u.effectPerLevel;
        }
        SellValueMultiplier = mult;
    }

    // --- Milestones ---

    public void RecordPaletteSold(string colorLabel)
    {
        TotalPalettesSold++;
        PlayerPrefs.SetInt("Stat_PalettesSold", TotalPalettesSold);

        if (!string.IsNullOrEmpty(colorLabel) && colorLabel != "Blank")
        {
            if (_discoveredColors.Add(colorLabel))
            {
                // Save discovered colors as a comma-separated string
                PlayerPrefs.SetString("Stat_Colors", string.Join(",", _discoveredColors));
            }
        }

        CheckMilestones();
    }

    public void CheckMilestones()
    {
        bool anyCompleted = false;
        float currentMoney = ResourceManager.Instance != null ? ResourceManager.Instance.Money : 0f;

        foreach (var m in milestones)
        {
            if (m.isCompleted) continue;

            float progress = m.type switch
            {
                MilestoneType.TotalPalettesSold => TotalPalettesSold,
                MilestoneType.UniqueColorsDiscovered => _discoveredColors.Count,
                MilestoneType.TotalMoneyReached => currentMoney,
                _ => 0f
            };

            if (progress >= m.targetAmount)
            {
                m.isCompleted = true;
                anyCompleted = true;

                PlayerPrefs.SetInt("Mile_" + m.id, 1);

                if (m.rewardMoney > 0f)
                {
                    ResourceManager.Instance?.AddMoney(m.rewardMoney);
                    AnalyticsManager.Instance?.QueueCurrencyEarned("milestone_reward", m.rewardMoney);
                }

                AnalyticsManager.Instance?.TrackMilestoneCompleted(m.id, $"+${m.rewardMoney:F0}");
                Debug.Log($"[Milestone Completed] {m.displayName} (Reward: +${m.rewardMoney:F0})");
            }
        }

        if (anyCompleted)
        {
            PlayerPrefs.Save();
            OnProgressionChanged?.Invoke();
        }
    }

    // --- Persistence ---

    private void LoadProgress()
    {
        foreach (var u in upgrades)
            u.level = PlayerPrefs.GetInt("Upg_" + u.id, 0);

        foreach (var m in milestones)
            m.isCompleted = PlayerPrefs.GetInt("Mile_" + m.id, 0) == 1;

        TotalPalettesSold = PlayerPrefs.GetInt("Stat_PalettesSold", 0);

        string savedColors = PlayerPrefs.GetString("Stat_Colors", "");
        if (!string.IsNullOrEmpty(savedColors))
        {
            foreach (string c in savedColors.Split(','))
            {
                if (!string.IsNullOrEmpty(c)) _discoveredColors.Add(c);
            }
        }
    }
}