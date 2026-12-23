using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Pengendali panel Keypad 4-digit (Screen Space - Overlay).
/// Mengunci input FirstPersonController & membebaskan kursor saat terbuka,
/// lalu mengembalikan kursor terkunci saat ditutup atau kode berhasil diverifikasi.
/// </summary>
public class KeypadUI : MonoBehaviour
{
    [Header("Referensi Panel & Player")]
    [SerializeField] private GameObject keypadPanel;
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private TMP_Text codeDisplayText;
    [SerializeField] private TMP_Text feedbackText;

    private KeypadDoor _activeDoor;
    private string _currentInput = "";

    public bool IsOpen => keypadPanel != null && keypadPanel.activeSelf;
    public static int LastClosedWithEscFrame { get; private set; } = -1;

    private void Start()
    {
        if (keypadPanel != null) keypadPanel.SetActive(false);
    }

    private void Update()
    {
        if (keypadPanel == null || !keypadPanel.activeSelf) return;

        // Tekan Esc untuk menutup panel keypad kapan saja
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            LastClosedWithEscFrame = Time.frameCount;
            ClosePanel();
        }
    }

    public void OpenKeypad(KeypadDoor door)
    {
        _activeDoor = door;
        _currentInput = "";
        UpdateDisplay();

        if (feedbackText != null)
        {
            feedbackText.text = "MASUKKAN 4 DIGIT KODE UV";
            feedbackText.color = new Color(0.65f, 0.88f, 0.96f, 1f);
        }

        if (keypadPanel != null) keypadPanel.SetActive(true);
        if (playerController != null) playerController.SetInputLocked(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void PressDigit(int digit)
    {
        if (_currentInput.Length >= 4) return;
        _currentInput += digit.ToString();
        UpdateDisplay();

        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayFlashlightClick();
        }
    }

    public void PressClear()
    {
        _currentInput = "";
        UpdateDisplay();

        if (feedbackText != null)
        {
            feedbackText.text = "INPUT DIHAPUS";
            feedbackText.color = new Color(0.8f, 0.82f, 0.84f, 1f);
        }
    }

    public void PressEnter()
    {
        if (_activeDoor == null)
        {
            _activeDoor = FindFirstObjectByType<KeypadDoor>();
            if (_activeDoor == null) return;
        }

        // Validasi & buka pintu dijalankan langsung di KeypadDoor (bukan Coroutine di KeypadUI)
        if (_activeDoor.TrySubmitCode(_currentInput))
        {
            _currentInput = "";
            UpdateDisplay();
            ClosePanel();
        }
        else
        {
            _currentInput = "";
            UpdateDisplay();
            if (feedbackText != null)
            {
                feedbackText.text = "KODE SALAH";
                feedbackText.color = new Color(1f, 0.25f, 0.22f, 1f);
            }
        }
    }

    public void ClosePanel()
    {
        if (keypadPanel != null) keypadPanel.SetActive(false);
        if (playerController != null) playerController.SetInputLocked(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void UpdateDisplay()
    {
        if (codeDisplayText == null) return;

        string formatted = "";
        for (int i = 0; i < 4; i++)
        {
            if (i > 0) formatted += " ";
            formatted += i < _currentInput.Length ? _currentInput[i].ToString() : "_";
        }
        codeDisplayText.text = formatted;
    }
}
