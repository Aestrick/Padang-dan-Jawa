using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Mendeteksi objek IInteractable menggunakan Physics.Raycast dari Main Camera
/// serta memperbarui HUD Canvas (prompt, nama teknisi, sekring, timer, baterai & mode senter).
/// Berlangganan GameEvents.OnBatteryChanged di OnEnable/OnDisable agar decoupled dari FirstPersonController.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("Pengaturan Raycast")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private float interactDistance = 3.5f;

    [Header("Referensi HUD (Screen Space - Overlay)")]
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text fuseCounterText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text timerText;

    [Header("Referensi HUD Baterai & Mode Senter")]
    [SerializeField] private UnityEngine.UI.Slider batterySlider;
    [SerializeField] private TMP_Text batteryText;

    private IInteractable _currentTarget;

    private void OnEnable()
    {
        // Subscribe ke Event Bus baterai di OnEnable agar selalu aman saat replay scene
        GameEvents.OnBatteryChanged += HandleBatteryChanged;
    }

    private void OnDisable()
    {
        // Wajib unsubscribe di OnDisable untuk mencegah MissingReferenceException
        GameEvents.OnBatteryChanged -= HandleBatteryChanged;
    }

    private void Start()
    {
        if (playerController == null) playerController = GetComponent<FirstPersonController>();

        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.StartRunTimer();
        }

        if (promptText != null) promptText.text = string.Empty;
        if (statusText != null) statusText.text = "Cari 3 Sekring dan pasang di FuseBox dekat pintu keluar.";
        RefreshHUD();

        if (playerController != null)
        {
            HandleBatteryChanged(playerController.BatteryNormalized, playerController.IsUVMode);
        }
    }

    private void Update()
    {
        RefreshHUD();

        // Jangan raycast / interaksi dunia saat panel UI (Keypad / Catatan) sedang terbuka
        if (playerController != null && playerController.IsInputLocked)
        {
            _currentTarget = null;
            if (promptText != null) promptText.text = string.Empty;
            return;
        }

        ScanInteractable();

        // Tekan tombol E untuk berinteraksi dengan objek yang dibidik
        if (_currentTarget != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            _currentTarget.Interact();
            RefreshHUD();
        }
    }

    private void HandleBatteryChanged(float normalizedBattery, bool isUVMode)
    {
        if (batterySlider != null)
        {
            batterySlider.value = Mathf.Clamp01(normalizedBattery);
        }

        if (batteryText != null)
        {
            int pct = Mathf.RoundToInt(normalizedBattery * 100f);
            string modeLabel = "OFF";
            Color modeColor = new Color(0.68f, 0.72f, 0.75f, 1f);

            if (isUVMode)
            {
                modeLabel = "UV";
                modeColor = new Color(0.76f, 0.48f, 1.0f, 1f);
            }
            else if (playerController != null && playerController.IsFlashlightOn)
            {
                modeLabel = "NORMAL";
                modeColor = new Color(1.0f, 0.94f, 0.76f, 1f);
            }

            batteryText.text = $"Baterai: {pct}%  [{modeLabel}]  (F: Normal | Q: UV)";
            batteryText.color = modeColor;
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
