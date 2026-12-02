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

        float payout = palette.Data != null ? palette.Data.GetSellValue() : 1f;
        ResourceManager.Instance?.AddMoney(payout);

        Debug.Log($"Sold {palette.Data?.GetResultLabel()} palette for +{payout}.");
        Destroy(palette.gameObject);
    }

    public void SellPlaceable(PlaceableItem item)
    {
        if (item == null) return;

        
        ResourceManager.Instance?.RefundPlaceable(item.moneyCost);
    

        Debug.Log($"Sold {item.itemId} for +{item.moneyCost * ResourceManager.Instance.RefundRate} money and freed {item.powerCost} power.");
        Destroy(item.gameObject);
    }
}