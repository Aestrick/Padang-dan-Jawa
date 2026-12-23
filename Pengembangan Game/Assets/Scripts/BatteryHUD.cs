using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menampilkan status baterai senter dan mode aktif (NORMAL / UV / OFF) pada HUDCanvas.
/// Berlangganan GameEvents.OnBatteryChanged agar terpisah dari FirstPersonController.
/// </summary>
public class BatteryHUD : MonoBehaviour
{
    [SerializeField] private Slider batterySlider;
    [SerializeField] private TMP_Text batteryText;
    [SerializeField] private FirstPersonController playerController;

    private void OnEnable()
    {
        GameEvents.OnBatteryChanged += HandleBatteryChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnBatteryChanged -= HandleBatteryChanged;
    }

    private void Start()
    {
        if (playerController != null)
        {
            HandleBatteryChanged(playerController.BatteryNormalized, playerController.IsUVMode);
        }
    }

    private void HandleBatteryChanged(float normalized, bool isUV)
    {
        float clamped = Mathf.Clamp01(normalized);
        if (batterySlider != null)
        {
            batterySlider.value = clamped;
        }

        if (batteryText != null)
        {
            int pct = Mathf.RoundToInt(clamped * 100f);
            string modeLabel = "OFF";
            if (playerController != null)
            {
                switch (playerController.CurrentFlashlightMode)
                {
                    case FirstPersonController.FlashlightMode.Normal:
                        modeLabel = "NORMAL";
                        break;
                    case FirstPersonController.FlashlightMode.UV:
                        modeLabel = "UV";
                        break;
                    default:
                        modeLabel = "OFF";
                        break;
                }
            }
            else if (isUV)
            {
                modeLabel = "UV";
            }

            batteryText.text = $"BATERAI: {pct}% | MODE: {modeLabel}";
            batteryText.color = modeLabel == "UV"
                ? new Color(0.8f, 0.55f, 1f, 1f)
                : modeLabel == "NORMAL"
                    ? new Color(1f, 0.95f, 0.8f, 1f)
                    : new Color(0.75f, 0.78f, 0.8f, 1f);
        }
    }
}
