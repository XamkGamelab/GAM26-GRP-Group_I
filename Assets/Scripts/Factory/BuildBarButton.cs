using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuildBarButton : MonoBehaviour
{
    [Header("UI References")]
    public Button button;
    public Image iconImage;
    public Image backgroundImage;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI costText;

    [Header("Selection Visuals")]
    public Color normalColor = new Color(0.2f, 0.2f, 0.2f, 0.9f);
    public Color selectedColor = new Color(0.25f, 0.65f, 0.35f, 1f);

    public PlaceableItem Prefab { get; private set; }

    public void Setup(PlaceableItem prefab, System.Action<PlaceableItem> onClicked)
    {
        Prefab = prefab;

        if (nameText != null)
            nameText.text = string.IsNullOrEmpty(prefab.itemId) ? prefab.name : prefab.itemId;

        if (costText != null)
            costText.text = $"${prefab.moneyCost:F0} | {prefab.powerCost:F0}W";

        if (iconImage != null)
        {
            var sr = prefab.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                iconImage.sprite = sr.sprite;
                iconImage.preserveAspect = true;
                iconImage.color = sr.color;
            }
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClicked?.Invoke(Prefab));

        SetSelected(false);
    }

    public void SetSelected(bool isSelected)
    {
        if (backgroundImage != null)
            backgroundImage.color = isSelected ? selectedColor : normalColor;
    }
}
