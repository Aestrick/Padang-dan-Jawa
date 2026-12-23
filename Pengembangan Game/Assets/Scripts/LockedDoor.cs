using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Pintu keamanan terkunci menuju Sayap Utara (Gudang Gelap) yang mengimplementasikan IInteractable.
/// Hanya dapat dibuka jika pemain sudah mengambil ID Card Teknisi (KeycardItem).
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class LockedDoor : MonoBehaviour, IInteractable
{
    [Header("Konfigurasi Pintu Terkunci")]
    [SerializeField] private string requiredItemName = "ID Card Teknisi";
    [SerializeField] private Vector3 doorOpenOffset = new Vector3(0f, 3.8f, 0f);
    [SerializeField] private float doorOpenDuration = 1.4f;
    [SerializeField] private TMP_Text statusText;

    private bool _isUnlocked = false;
    private bool _isOpening = false;

    public bool IsUnlocked => _isUnlocked;

    private void Awake()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col != null)
        {
            col.enabled = true;
            col.isTrigger = false;
        }
    }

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
        if (_isUnlocked)
        {
            return "Pintu Gudang Terbuka";
        }

        bool hasKeycard = GameDataManager.Instance != null && GameDataManager.Instance.hasKeycard;
        if (hasKeycard)
        {
            return $"[E] Buka Pintu Gudang ({requiredItemName})";
        }

        return $"Terkunci — Butuh {requiredItemName} (Ruang Generator)";
    }

    public void Interact()
    {
        if (_isUnlocked || _isOpening) return;

        GameDataManager data = GameDataManager.EnsureInstance();
        if (!data.hasKeycard)
        {
            if (statusText != null)
            {
                statusText.text = $"Pintu Sayap Utara terkunci! Cari {requiredItemName} di Sayap Barat (Ruang Generator).";
            }

            if (HorrorAudioManager.Instance != null)
            {
                HorrorAudioManager.Instance.PlayFlashlightClick();
            }
            return;
        }

        _isUnlocked = true;
        _isOpening = true;

        if (statusText != null)
        {
            statusText.text = "Akses diterima! Pintu Sayap Utara (Gudang Gelap) terbuka.";
        }

        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayDoorOpen();
        }

        StartCoroutine(OpenDoorRoutine());
    }

    private IEnumerator OpenDoorRoutine()
    {
        Vector3 startPos = transform.position;
        Vector3 targetPos = startPos + doorOpenOffset;
        float duration = Mathf.Max(0.05f, doorOpenDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            transform.position = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }

        transform.position = targetPos;
        _isOpening = false;

        foreach (Collider col in GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }
    }
}
