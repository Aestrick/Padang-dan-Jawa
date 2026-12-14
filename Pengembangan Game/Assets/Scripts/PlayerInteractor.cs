using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Mendeteksi objek IInteractable menggunakan Physics.Raycast dari Main Camera
/// serta memperbarui teks prompt, nama teknisi, penghitung sekring, dan timer di HUD Canvas.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("Pengaturan Raycast")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float interactDistance = 3.5f;

    [Header("Referensi HUD (Screen Space - Overlay)")]
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text fuseCounterText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text timerText;

    private IInteractable _currentTarget;

    private void Start()
    {
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.StartRunTimer();
        }

        if (promptText != null) promptText.text = string.Empty;
        if (statusText != null) statusText.text = "Cari 3 Sekring dan pasang di FuseBox dekat pintu keluar.";
        RefreshHUD();
    }

    private void Update()
    {
        RefreshHUD();
        ScanInteractable();

        // Tekan tombol E untuk berinteraksi dengan objek yang dibidik
        if (_currentTarget != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            _currentTarget.Interact();
            RefreshHUD();
        }
    }

    private void ScanInteractable()
    {
        _currentTarget = null;
        if (mainCamera == null) return;

        Ray ray = new Ray(mainCamera.transform.position, mainCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
        {
            // Gunakan GetComponentInParent agar collider child tetap mendeteksi komponen utama
            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null)
            {
                _currentTarget = interactable;
            }
        }

        if (promptText != null)
        {
            promptText.text = _currentTarget != null ? _currentTarget.GetPromptText() : string.Empty;
        }
    }

    /// <summary>
    /// Memperbarui tampilan nama teknisi, jumlah sekring, dan timer berjalan pada HUD.
    /// </summary>
    public void RefreshHUD()
    {
        string techName = GameDataManager.Instance != null ? GameDataManager.Instance.playerName : "Teknisi 09";
        int fuses = GameDataManager.Instance != null ? GameDataManager.Instance.fuseCount : 0;
        float elapsed = GameDataManager.Instance != null ? GameDataManager.Instance.currentEscapeTime : Time.timeSinceLevelLoad;

        if (playerNameText != null)
        {
            playerNameText.text = $"Teknisi: {techName}";
        }

        if (fuseCounterText != null)
        {
            fuseCounterText.text = $"Sekring: {fuses} / 3";
        }

        if (timerText != null)
        {
            timerText.text = $"Waktu: {GameDataManager.FormatTime(elapsed)}";
        }
    }
}
