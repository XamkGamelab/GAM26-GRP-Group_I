using System.Collections.Generic;
using System.Linq;
using UnityEngine;


[RequireComponent(typeof(SpriteRenderer))]
public class SellArea : MonoBehaviour, IPaletteReceiver
{
    [Header("Visual Feedback")]
    public Color normalColor = new Color(1f, 0.85f, 0.2f, 0.35f);
    public Color highlightColor = new Color(1f, 0.4f, 0.2f, 0.65f);

    private SpriteRenderer _zoneRenderer;

    public bool CanAcceptPalette => true;

    private void Awake()
    {
        _zoneRenderer = GetComponent<SpriteRenderer>();
        SetHighlighted(false);
    }

    public void SetHighlighted(bool active)
    {
        if (_zoneRenderer != null)
            _zoneRenderer.color = active ? highlightColor : normalColor;
    }

    public bool ContainsWorldPoint(Vector3 worldPoint)
    {
        if (_zoneRenderer == null) return false;
        worldPoint.z = _zoneRenderer.bounds.center.z;
        return _zoneRenderer.bounds.Contains(worldPoint);
    }

    public bool AcceptPalette(PaletteItem palette)
    {
        if (palette == null) return false;
        SellPalette(palette);
        return true;
    }

    public void SellPalette(PaletteItem palette)
    {
        if (palette == null) return;

        List<ColorType> SlotColors = palette.Data.slots;
        List<float> Slotvalues = palette.Data.SlotValues;

        Debug.Log(SlotColors.Count);
        Debug.Log(Slotvalues[0]);

        //special effect upgrades
        float SpcEffMultiplier = 0f;
        
        if (ProgressionManager.Instance != null)
        {
            //first slot color gets a bonus
            if (ProgressionManager.Instance.IsUpgradePurchased("palette_first_slot_bonus"))
            {
                if (Slotvalues.Count >= 2) 
                { 
                    var upgrade = ProgressionManager.Instance.upgrades.Find(u => u.id == "palette_first_slot_bonus");
                    Slotvalues[1] = Slotvalues[1] * (1f + upgrade.effectPerLevel);
                }
            }
            // if red is last added color adds a bonus to total palette sell value
            if (ProgressionManager.Instance.IsUpgradePurchased("red_last_bonus"))
            {
                if (SlotColors.Last() == 0 && SlotColors.Count > 0)
                {
                    var upgrade = ProgressionManager.Instance.upgrades.Find(u => u.id == "red_last_bonus");
                    SpcEffMultiplier += upgrade.effectPerLevel;
                }
            }
            // if there are 2+ reds on a palette, adds a bonus to total palette sell value
            if (ProgressionManager.Instance.IsUpgradePurchased("red_mult_bonus"))
            {

                float reds = 0;
                for (int i = 0; i < SlotColors.Count; i++)
                {
                    switch (SlotColors[i])
                    {
                        case ColorType.RED: reds++; break;
                    }
                }
                if (reds >= 2)
                {
                    var upgrade = ProgressionManager.Instance.upgrades.Find(u => u.id == "red_mult_bonus");
                    SpcEffMultiplier += upgrade.effectPerLevel;
                }
                reds = 0;
            }
            // if there are 2+ greens on a palette, adds a bonus to total palette sell value
            if (ProgressionManager.Instance.IsUpgradePurchased("green_mult_bonus"))
            {

                float greens = 0;
                for (int i = 0; i < SlotColors.Count; i++)
                {
                    switch (SlotColors[i])
                    {
                        case ColorType.RED: greens++; break;
                    }
                }
                if (greens >= 2)
                {
                    var upgrade = ProgressionManager.Instance.upgrades.Find(u => u.id == "green_mult_bonus");
                    SpcEffMultiplier += upgrade.effectPerLevel;
                }
                greens = 0;
            }
            // if there are 2+ greens on a palette, adds a bonus to total palette sell value
            if (ProgressionManager.Instance.IsUpgradePurchased("blue_mult_bonus"))
            {

                float blues = 0;
                for (int i = 0; i < SlotColors.Count; i++)
                {
                    switch (SlotColors[i])
                    {
                        case ColorType.RED: blues++; break;
                    }
                }
                if (blues >= 2)
                {
                    var upgrade = ProgressionManager.Instance.upgrades.Find(u => u.id == "blue_mult_bonus");
                    SpcEffMultiplier += upgrade.effectPerLevel;
                }
                blues = 0;
            }

        }



        //float basePayout = palette.Data != null ? palette.Data.SlotValues.Sum() : 1f;

        float basePayout = Slotvalues != null ? Slotvalues.Sum() : 1f;


        float multiplier = ProgressionManager.Instance != null ? ProgressionManager.Instance.SellValueMultiplier : 1f;
        float payout = basePayout * (multiplier + SpcEffMultiplier);
        ResourceManager.Instance?.AddMoney(payout);        
        string colorLabel = palette.Data != null ? palette.Data.GetResultLabel() : "Blank";
        ProgressionManager.Instance?.RecordPaletteSold(colorLabel);
       
        AnalyticsManager.Instance?.QueueCurrencyEarned("palette_sale", payout);
        // Only log color_mixed if at least one colour was added to the palette
        if (palette.Data != null && palette.Data.slots != null && palette.Data.slots.Count > 0)
        {
            AnalyticsManager.Instance?.TrackColorMixed(colorLabel, palette.Data.slots.Count, payout);
        }

        Debug.Log($"Sold {palette.Data?.GetResultLabel()} palette for +{payout} with {palette.Data?.GetUniqueColorCount()} unique colors.");
        Destroy(palette.gameObject);
    }

    public void SellPlaceable(PlaceableItem item)
    {
        if (item == null) return;

        
        ResourceManager.Instance?.RefundPlaceable(item.TotalInvestedMoney);
        
        float refunded = item.TotalInvestedMoney * ResourceManager.Instance.RefundRate;
        AnalyticsManager.Instance?.QueueCurrencyEarned("machine_refund", refunded);
    

        Debug.Log($"Sold {item.itemId} for +{refunded} money and freed {item.powerCost} power.");
        Destroy(item.gameObject);
    }
}