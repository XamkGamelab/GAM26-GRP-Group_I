using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResourceHUD : MonoBehaviour
{
   [Header("Money UI")]
    public TextMeshProUGUI moneyLabel;

    [Header("Power UI")]
    public Slider powerSlider;
    public TextMeshProUGUI powerLabel;

    private void OnEnable()
    {
        Subscribe();
        RefreshAll();
    }

    private void Start()
    {
        // Safety net in case ResourceManager.Awake ran after OnEnable
        Subscribe();
        RefreshAll();
    }

    private void OnDisable()
    {
        if (ResourceManager.Instance == null) return;
        ResourceManager.Instance.OnMoneyChanged -= RefreshMoney;
        ResourceManager.Instance.OnPowerChanged -= RefreshPower;
    }

    private void Subscribe()
    {
        if (ResourceManager.Instance == null) return;
        ResourceManager.Instance.OnMoneyChanged -= RefreshMoney;
        ResourceManager.Instance.OnMoneyChanged += RefreshMoney;

        ResourceManager.Instance.OnPowerChanged -= RefreshPower;
        ResourceManager.Instance.OnPowerChanged += RefreshPower;
    }

    private void RefreshAll()
    {
        if (ResourceManager.Instance == null) return;
        RefreshMoney(ResourceManager.Instance.Money);
        RefreshPower(0, ResourceManager.Instance.MaxPower);
    }

    private void RefreshMoney(float currentMoney)
    {
        if (moneyLabel != null)
            moneyLabel.text = $"${currentMoney:F0}";
    }

    private void RefreshPower(float displayedPower, float maxPower)
    {
        var rm = ResourceManager.Instance;
        if (rm == null) return;

        if (powerSlider != null)
            powerSlider.value = rm.GetPowerFillRatio();

        if (powerLabel != null)
            powerLabel.text = rm.GetPowerStatusText();
    }
}
