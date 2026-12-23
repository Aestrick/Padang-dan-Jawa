using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Pengendali panel baca catatan cerita (NotePanel di HUDCanvas, Screen Space - Overlay).
/// Mengunci input pemain & membuka kursor saat membaca, lalu menutup panel dengan tombol [E] atau [Esc].
/// </summary>
public class NoteReaderUI : MonoBehaviour
{
    [Header("Referensi Panel & Player")]
    [SerializeField] private GameObject notePanel;
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private TMP_Text noteTitleText;
    [SerializeField] private TMP_Text noteContentText;

    private int _openedFrame = -1;

    public bool IsOpen => notePanel != null && notePanel.activeSelf;
    public static int LastClosedWithEscFrame { get; private set; } = -1;

    private void Start()
    {
        if (notePanel != null) notePanel.SetActive(false);
    }

    private void Update()
    {
        if (notePanel == null || !notePanel.activeSelf) return;

        // Tunggu minimal 1 frame setelah dibuka agar tombol [E] saat membuka tidak langsung menutup panel
        if (Time.frameCount <= _openedFrame) return;

        if (Keyboard.current != null &&
            (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                LastClosedWithEscFrame = Time.frameCount;
            }
            CloseNote();
        }
    }

    public void OpenNote(NoteData data)
    {
        if (data == null) return;

        if (noteTitleText != null) noteTitleText.text = data.noteTitle;
        if (noteContentText != null) noteContentText.text = data.noteContent;

        _openedFrame = Time.frameCount;
        if (notePanel != null) notePanel.SetActive(true);
        if (playerController != null) playerController.SetInputLocked(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseNote()
    {
        if (notePanel != null) notePanel.SetActive(false);
        if (playerController != null) playerController.SetInputLocked(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
