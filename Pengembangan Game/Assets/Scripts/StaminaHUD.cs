using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menampilkan bar Stamina pemain pada HUDCanvas (tepat di atas bar Baterai, pojok kiri bawah).
/// Berlangganan GameEvents.OnStaminaChanged agar decoupled dari FirstPersonController.
/// </summary>
public class StaminaHUD : MonoBehaviour
{
    [SerializeField] private Slider staminaSlider;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text staminaText;
    [SerializeField] private FirstPersonController playerController;

    private static readonly Color NormalColor = new Color(0.32f, 0.85f, 0.92f, 1f);
    private static readonly Color ExhaustedColor = new Color(0.95f, 0.35f, 0.28f, 1f);

    private void OnEnable()
    {
        GameEvents.OnStaminaChanged += HandleStaminaChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnStaminaChanged -= HandleStaminaChanged;
    }

    private void Start()
    {
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<FirstPersonController>();
        }

        if (playerController != null)
        {
            HandleStaminaChanged(playerController.StaminaNormalized, playerController.IsStaminaExhausted);
        }
    }

    private void HandleStaminaChanged(float normalized, bool isExhausted)
    {
        float clamped = Mathf.Clamp01(normalized);
        if (staminaSlider != null)
        {
            staminaSlider.value = clamped;
        }

        if (fillImage != null)
        {
            fillImage.color = isExhausted ? ExhaustedColor : NormalColor;
        }

        if (staminaText != null)
        {
            int pct = Mathf.RoundToInt(clamped * 100f);
            staminaText.text = isExhausted
                ? $"STAMINA: {pct}% [LELAH]"
                : $"STAMINA: {pct}% (Shift: Lari)";
            staminaText.color = isExhausted
                ? new Color(1f, 0.55f, 0.48f, 1f)
                : new Color(0.76f, 0.94f, 0.98f, 1f);
        }
    }
}
