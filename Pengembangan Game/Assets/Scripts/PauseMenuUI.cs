using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pause Menu (Esc) pada HUDCanvas (Screen Space - Overlay).
/// Menyediakan Resume, Slider Mouse Sensitivity, Slider Master Volume, dan Main Menu,
/// serta otomatis menyimpan dan memuat pengaturan ke blindspot_save.json via GameDataManager.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    [Header("Referensi Panel & Player")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private KeypadUI keypadUI;
    [SerializeField] private NoteReaderUI noteReaderUI;

    [Header("Kontrol Pengaturan")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TMP_Text sensitivityValueText;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeValueText;

    [Header("Navigasi Scene")]
    [SerializeField] private string mainMenuSceneName = "MainMenuScene";

    private bool _isPaused = false;
    private bool _isInitializingSliders = false;

    public bool IsPaused => _isPaused;

    private void Start()
    {
        if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
        if (keypadUI == null) keypadUI = FindFirstObjectByType<KeypadUI>(FindObjectsInactive.Include);
        if (noteReaderUI == null) noteReaderUI = FindFirstObjectByType<NoteReaderUI>(FindObjectsInactive.Include);

        LoadAndBindSettings();

        if (pausePanel != null) pausePanel.SetActive(false);
        _isPaused = false;
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        // Jangan buka Pause Menu saat Jumpscare, atau jika Keypad/Note sedang terbuka / baru ditutup di frame ini
        if (playerController != null && playerController.IsLockedForJumpscare) return;
        if (keypadUI != null && keypadUI.IsOpen) return;
        if (noteReaderUI != null && noteReaderUI.IsOpen) return;
        if (KeypadUI.LastClosedWithEscFrame == Time.frameCount || NoteReaderUI.LastClosedWithEscFrame == Time.frameCount) return;

        if (_isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    private void LoadAndBindSettings()
    {
        GameDataManager data = GameDataManager.EnsureInstance();
        _isInitializingSliders = true;

        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.03f;
            sensitivitySlider.maxValue = 0.50f;
            sensitivitySlider.value = Mathf.Clamp(data.mouseSensitivity, sensitivitySlider.minValue, sensitivitySlider.maxValue);
            sensitivitySlider.onValueChanged.RemoveListener(OnSensitivityChanged);
            sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        }
        UpdateSensitivityLabel(data.mouseSensitivity);

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.value = Mathf.Clamp01(data.masterVolume);
            volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
            volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }
        UpdateVolumeLabel(data.masterVolume);

        // Terapkan pengaturan awal ke sistem aktif
        if (playerController != null) playerController.SetMouseSensitivity(data.mouseSensitivity);
        AudioListener.volume = data.masterVolume;
        if (HorrorAudioManager.Instance != null) HorrorAudioManager.Instance.SetMasterVolume(data.masterVolume);

        _isInitializingSliders = false;
    }

    public void PauseGame()
    {
        _isPaused = true;
        Time.timeScale = 0f;
        if (pausePanel != null) pausePanel.SetActive(true);
        if (playerController != null) playerController.SetInputLocked(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        _isPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (playerController != null) playerController.SetInputLocked(false);

        GameDataManager.EnsureInstance().SaveGame();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OnSensitivityChanged(float value)
    {
        if (_isInitializingSliders) return;

        GameDataManager data = GameDataManager.EnsureInstance();
        data.SetMouseSensitivity(value, saveImmediately: true);
        if (playerController != null) playerController.SetMouseSensitivity(data.mouseSensitivity);
        UpdateSensitivityLabel(data.mouseSensitivity);
    }

    public void OnVolumeChanged(float value)
    {
        if (_isInitializingSliders) return;

        GameDataManager data = GameDataManager.EnsureInstance();
        data.SetMasterVolume(value, saveImmediately: true);
        UpdateVolumeLabel(data.masterVolume);
    }

    public void ReturnToMainMenu()
    {
        _isPaused = false;
        Time.timeScale = 1f;
        GameDataManager.EnsureInstance().SaveGame();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void UpdateSensitivityLabel(float value)
    {
        if (sensitivityValueText != null)
        {
            sensitivityValueText.text = $"Sensitivitas Mouse: {value:0.00}";
        }
    }

    private void UpdateVolumeLabel(float value)
    {
        if (volumeValueText != null)
        {
            volumeValueText.text = $"Master Volume: {Mathf.RoundToInt(value * 100f)}%";
        }
    }
}
