using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pengendali UI Main Menu: membaca nama teknisi, menyimpan ke GameDataManager, dan memuat BunkerScene.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Referensi UI")]
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private string bunkerSceneName = "BunkerScene";

    private void Start()
    {
        // Pastikan kursor selalu bebas dan terlihat di Main Menu
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Tampilkan nama terakhir yang tersimpan jika ada
        if (nameInputField != null && GameDataManager.Instance != null)
        {
            nameInputField.text = GameDataManager.Instance.playerName;
        }
    }

    /// <summary>
    /// Dipanggil saat tombol PLAY ditekan pada Canvas Main Menu.
    /// </summary>
    public void OnPlayClicked()
    {
        string inputName = nameInputField != null ? nameInputField.text : "Teknisi 09";

        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.SetPlayerName(inputName);
        }

        SceneManager.LoadScene(bunkerSceneName);
    }
}
