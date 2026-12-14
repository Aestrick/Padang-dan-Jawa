using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pengendali UI pada GameOverScene bernuansa merah gelap saat pemain tertangkap Subjek 09.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    private void Start()
    {
        // Pastikan kursor bebas dan terlihat
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OnRetryClicked()
    {
        SceneManager.LoadScene("BunkerScene");
    }

    public void OnMainMenuClicked()
    {
        SceneManager.LoadScene("MainMenuScene");
    }
}
