using TMPro;
using UnityEngine;

/// <summary>
/// Item "ID Card Teknisi" di atas meja Sayap Barat (Ruang Generator).
/// Diperlukan untuk membuka LockedDoor menuju Sayap Utara (Gudang Gelap).
/// </summary>
public class KeycardItem : MonoBehaviour, IInteractable
{
    [SerializeField] private string itemDisplayName = "ID Card Teknisi";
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
        return $"[E] Ambil {itemDisplayName}";
    }

    public void Interact()
    {
        GameDataManager data = GameDataManager.EnsureInstance();
        data.SetHasKeycard(true);

        if (statusText != null)
        {
            statusText.text = $"{itemDisplayName} diambil! Pintu Sayap Utara (Gudang Gelap) kini bisa dibuka.";
        }

        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayPickupFuse();
        }

        Debug.Log($"[KeycardItem] {itemDisplayName} diambil oleh pemain.");
        Destroy(gameObject);
    }
}
