using TMPro;
using UnityEngine;

/// <summary>
/// Item baterai cadangan yang tersebar di atas meja (Sayap Timur & Sayap Utara).
/// Menambah +45% baterai senter saat pemain menekan [E].
/// </summary>
public class BatteryPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private float batteryRestoreAmount = 45f;
    [SerializeField] private TMP_Text statusText;

    private void Start()
    {
        if (statusText == null)
        {
            GameObject statusObj = GameObject.Find("StatusText");
            if (statusObj != null) statusText = statusObj.GetComponent<TMP_Text>();
        }
    }

    public string GetPromptText()
    {
        return $"[E] Ambil Baterai Cadangan (+{Mathf.RoundToInt(batteryRestoreAmount)}%)";
    }

    public void Interact()
    {
        FirstPersonController player = FindFirstObjectByType<FirstPersonController>();
        if (player != null)
        {
            player.AddBattery(batteryRestoreAmount);
        }

        if (statusText != null)
        {
            statusText.text = $"Baterai senter terisi +{Mathf.RoundToInt(batteryRestoreAmount)}%!";
        }

        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayPickupFuse();
        }

        Debug.Log($"[BatteryPickup] Baterai senter ditambah +{batteryRestoreAmount}%.");
        Destroy(gameObject);
    }
}
