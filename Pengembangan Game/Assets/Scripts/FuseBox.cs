using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Panel FuseBox yang membutuhkan 3 sekring. Setiap sekring yang dipasang memunculkan
/// indikator kubus hijau, dan saat mencapai 3 sekring akan membuka ExitDoor secara halus.
/// </summary>
public class FuseBox : MonoBehaviour, IInteractable
{
    [Header("Konfigurasi Sekring")]
    [SerializeField] private int requiredFuses = 3;
    [SerializeField] private GameObject greenIndicatorPrefab;
    [SerializeField] private Transform[] indicatorSlots;

    [Header("Referensi Pintu Keluar & HUD")]
    [SerializeField] private Transform exitDoor;
    [SerializeField] private Vector3 doorOpenOffset = new Vector3(0f, 3.6f, 0f);
    [SerializeField] private float doorOpenDuration = 1.8f;
    [SerializeField] private TMP_Text statusText;

    private int _installedFuses = 0;
    private bool _isPowerActive = false;

    public string GetPromptText()
    {
        if (_isPowerActive)
        {
            return "LISTRIK AKTIF";
        }

        int carried = GameDataManager.Instance != null ? GameDataManager.Instance.fuseCount : 0;
        if (carried > 0)
        {
            return $"[E] Pasang Sekring ({_installedFuses}/{requiredFuses})";
        }

        return $"Butuh Sekring ({_installedFuses}/{requiredFuses} terpasang)";
    }

    public void Interact()
    {
        if (_isPowerActive) return;

        if (GameDataManager.Instance == null || !GameDataManager.Instance.ConsumeFuse(1))
        {
            if (statusText != null)
            {
                statusText.text = $"Sekring tidak cukup! Cari sekring kuning di ruangan ({_installedFuses}/{requiredFuses} terpasang).";
            }
            return;
        }

        // Instantiate indikator kubus hijau pada slot panel FuseBox
        SpawnGreenIndicator(_installedFuses);
        _installedFuses++;

        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayPickupFuse();
        }

        if (_installedFuses >= requiredFuses)
        {
            _isPowerActive = true;
            if (statusText != null)
            {
                statusText.text = "LISTRIK AKTIF! PINTU KELUAR TERBUKA";
            }

            if (HorrorAudioManager.Instance != null)
            {
                HorrorAudioManager.Instance.PlayDoorOpen();
            }

            if (exitDoor != null)
            {
                StartCoroutine(OpenExitDoorRoutine());
            }
        }
        else if (statusText != null)
        {
            statusText.text = $"Sekring terpasang ({_installedFuses}/{requiredFuses}). Pasang sisanya!";
        }
    }

    private void SpawnGreenIndicator(int slotIndex)
    {
        if (greenIndicatorPrefab == null) return;

        Transform slot = (indicatorSlots != null && slotIndex < indicatorSlots.Length && indicatorSlots[slotIndex] != null)
            ? indicatorSlots[slotIndex]
            : transform;

        Instantiate(greenIndicatorPrefab, slot.position, slot.rotation, slot);
    }

    private IEnumerator OpenExitDoorRoutine()
    {
        Vector3 startPos = exitDoor.position;
        Vector3 targetPos = startPos + doorOpenOffset;
        float elapsed = 0f;

        while (elapsed < doorOpenDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / doorOpenDuration);
            exitDoor.position = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }

        exitDoor.position = targetPos;
    }
}
