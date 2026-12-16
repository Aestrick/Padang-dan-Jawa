using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pengendali UI pada EscapeScene: menampilkan status berhasil kabur, nama teknisi,
/// waktu kabur, serta rekor terbaik, dengan tombol PLAY AGAIN dan MAIN MENU.
/// </summary>
public class EscapeUI : MonoBehaviour
{
    [Header("Referensi Teks Hasil")]
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text escapeTimeText;
    [SerializeField] private TMP_Text bestRecordText;

    private void Start()
    {
        // Pastikan kursor bebas dan terlihat
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (GameDataManager.Instance != null)
        {
            if (playerNameText != null)
            {
                playerNameText.text = $"Nama Teknisi: {GameDataManager.Instance.playerName}";
            }

            if (escapeTimeText != null)
            {
                escapeTimeText.text = $"Waktu Kabur: {GameDataManager.FormatTime(GameDataManager.Instance.currentEscapeTime)}";
            }

            if (bestRecordText != null)
            {
                string bestTimeStr = GameDataManager.Instance.bestEscapeTime > 0f
                    ? GameDataManager.FormatTime(GameDataManager.Instance.bestEscapeTime)
                    : "--:--.--";
                bestRecordText.text = $"Rekor Terbaik: {bestTimeStr} ({GameDataManager.Instance.bestPlayerName})";
            }
        }
    }

    public void OnPlayAgainClicked()
    {
        SceneManager.LoadScene("BunkerScene");
    }

    public void OnMainMenuClicked()
    {
        SceneManager.LoadScene("MainMenuScene");
    }
}
