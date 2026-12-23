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
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text timerText;

    [Header("Referensi HUD Baterai & Mode Senter")]
    [SerializeField] private UnityEngine.UI.Slider batterySlider;
    [SerializeField] private TMP_Text batteryText;

    private IInteractable _currentTarget;

    private void OnEnable()
    {
        // Subscribe ke Event Bus di OnEnable agar selalu aman saat replay scene
        GameEvents.OnBatteryChanged += HandleBatteryChanged;
        GameEvents.OnKeycardCollected += HandleProgressChanged;
        GameEvents.OnFuseCollected += HandleFuseCollected;
        GameEvents.OnFuseInstalled += HandleFuseInstalled;
        GameEvents.OnPowerRestored += HandleProgressChanged;
        GameEvents.OnUVClueScanned += HandleUVClueScanned;
        GameEvents.OnExitDoorUnlocked += HandleProgressChanged;
        GameEvents.OnObserverAwakened += HandleObserverAwakened;
    }

    private void OnDisable()
    {
        // Wajib unsubscribe di OnDisable untuk mencegah MissingReferenceException
        GameEvents.OnBatteryChanged -= HandleBatteryChanged;
        GameEvents.OnKeycardCollected -= HandleProgressChanged;
        GameEvents.OnFuseCollected -= HandleFuseCollected;
        GameEvents.OnFuseInstalled -= HandleFuseInstalled;
        GameEvents.OnPowerRestored -= HandleProgressChanged;
        GameEvents.OnUVClueScanned -= HandleUVClueScanned;
        GameEvents.OnExitDoorUnlocked -= HandleProgressChanged;
        GameEvents.OnObserverAwakened -= HandleObserverAwakened;
    }

    private void Start()
    {
        if (playerController == null) playerController = GetComponent<FirstPersonController>();

        if (objectiveText == null)
        {
            GameObject objGo = GameObject.Find("ObjectiveText");
            if (objGo != null) objectiveText = objGo.GetComponent<TMP_Text>();
        }

        GameDataManager data = GameDataManager.EnsureInstance();
        data.StartRunTimer();

        if (promptText != null) promptText.text = string.Empty;
        if (statusText != null) statusText.text = "Eksplorasi bunker dengan tenang. Cari ID Card Teknisi di Sayap Barat.";
        RefreshHUD();
        RefreshObjectiveTracker();

        if (playerController != null)
        {
            HandleBatteryChanged(playerController.BatteryNormalized, playerController.IsUVMode);
        }
    }

    private void HandleProgressChanged()
    {
        RefreshObjectiveTracker();
        RefreshHUD();
    }

    private void HandleFuseCollected(int totalCollected)
    {
        RefreshObjectiveTracker();
        RefreshHUD();
    }

    private void HandleFuseInstalled(int installed, int required)
    {
        RefreshObjectiveTracker();
        RefreshHUD();
    }

    private void HandleUVClueScanned(int partIndex)
    {
        if (statusText != null)
        {
            int scanned = GameDataManager.Instance != null ? GameDataManager.Instance.ScannedUVCount : 1;
            statusText.text = $"Kode UV Bagian {partIndex} ditemukan! ({scanned}/2 bagian ter-scan)";
        }
        RefreshObjectiveTracker();
    }

    private void HandleObserverAwakened()
    {
        if (statusText != null)
        {
            statusText.text = "PERINGATAN: The Observer terbangun! Tetap sorot dengan senter!";
        }
        RefreshObjectiveTracker();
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
            int installed = GameDataManager.Instance != null ? GameDataManager.Instance.installedFuses : 0;
            bool hasCard = GameDataManager.Instance != null && GameDataManager.Instance.hasKeycard;
            string cardTag = hasCard ? " | ID Card: ADA" : "";
            fuseCounterText.text = $"Sekring: {fuses} dibawa ({installed}/3 terpasang){cardTag}";
        }

        if (timerText != null)
        {
            timerText.text = $"Waktu: {GameDataManager.FormatTime(elapsed)}";
        }
    }

    /// <summary>
    /// Memperbarui teks misi dinamis di bagian atas-tengah layar sesuai progres pemain.
    /// </summary>
    public void RefreshObjectiveTracker()
    {
        if (objectiveText == null) return;

        GameDataManager data = GameDataManager.Instance;
        if (data == null)
        {
            objectiveText.text = "MISI: Cari ID Card Teknisi di Sayap Barat (Ruang Generator)";
            return;
        }

        if (data.isExitDoorUnlocked)
        {
            objectiveText.text = "MISI: Pintu Lift Terbuka! Masuk ke Elevator Bay untuk Kabur!";
            objectiveText.color = new Color(0.45f, 1.0f, 0.58f, 1f);
            return;
        }

        if (!data.hasKeycard)
        {
            objectiveText.text = "MISI: Cari ID Card Teknisi di Sayap Barat (Ruang Generator)";
            objectiveText.color = new Color(1.0f, 0.92f, 0.62f, 1f);
            return;
        }

        if (!data.isPowerRestored)
        {
            objectiveText.text = $"MISI: Kumpulkan & Pasang 3 Sekring di FuseBox ({data.installedFuses}/3 terpasang)";
            objectiveText.color = new Color(1.0f, 0.85f, 0.45f, 1f);
            return;
        }

        if (data.ScannedUVCount < 2)
        {
            objectiveText.text = $"MISI: Scan 2 Kode UV Terpecah dengan Senter [Q] ({data.ScannedUVCount}/2 ditemukan)";
            objectiveText.color = new Color(0.75f, 0.65f, 1.0f, 1f);
            return;
        }

        objectiveText.text = "MISI: Masukkan 4 Digit Kode UV pada Keypad untuk Membuka Lift";
        objectiveText.color = new Color(0.55f, 0.92f, 1.0f, 1f);
    }
}
