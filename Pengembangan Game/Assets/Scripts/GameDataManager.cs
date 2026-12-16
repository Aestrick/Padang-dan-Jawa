using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Struktur data yang disimpan ke file JSON (termasuk rekor waktu kabur terbaik).
/// </summary>
[System.Serializable]
public class GameSaveData
{
    public string playerName = "Teknisi 09";
    public int fuseCount = 0;
    public float bestEscapeTime = 0f;
    public string bestPlayerName = "-";
}

/// <summary>
/// Singleton pengelola data lintas scene: nama pemain, jumlah sekring, timer kabur,
/// rekor terbaik, transisi Escape/GameOver, dan penyimpanan JSON permanen.
/// </summary>
public class GameDataManager : MonoBehaviour
{
    public static GameDataManager Instance { get; private set; }

    [Header("Data Sesi Pemain")]
    public string playerName = "Teknisi 09";
    public int fuseCount = 0;
    public float currentEscapeTime = 0f;

    [Header("Rekor Terbaik")]
    public float bestEscapeTime = 0f;
    public string bestPlayerName = "-";

    private bool _isTimerRunning = false;
    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "blindspot_save.json");

    public bool IsTimerRunning => _isTimerRunning;

    private void Awake()
    {
        // Terapkan pola Singleton agar hanya ada satu instance dan bertahan saat pindah scene
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadGame();
    }

    private void Update()
    {
        if (_isTimerRunning)
        {
            currentEscapeTime += Time.deltaTime;
        }
    }

    /// <summary>
    /// Menyimpan nama pemain dari Main Menu dan mereset progres sekring sesi baru.
    /// </summary>
    public void SetPlayerName(string newName)
    {
        playerName = string.IsNullOrWhiteSpace(newName) ? "Teknisi 09" : newName.Trim();
        fuseCount = 0;
        currentEscapeTime = 0f;
        _isTimerRunning = false;
        SaveGame();
    }

    /// <summary>
    /// Memulai sesi baru di BunkerScene (reset sekring & mulai menghitung waktu kabur).
    /// </summary>
    public void StartRunTimer()
    {
        fuseCount = 0;
        currentEscapeTime = 0f;
        _isTimerRunning = true;
    }

    /// <summary>
    /// Menambah jumlah sekring yang dibawa pemain dan menyimpannya ke JSON.
    /// </summary>
    public void AddFuse(int amount = 1)
    {
        fuseCount += amount;
        SaveGame();
    }

    /// <summary>
    /// Menggunakan sekring dari inventori pemain saat dipasang ke FuseBox.
    /// </summary>
    public bool ConsumeFuse(int amount = 1)
    {
        if (fuseCount < amount) return false;
        fuseCount -= amount;
        SaveGame();
        return true;
    }

    /// <summary>
    /// Dipanggil saat pemain berhasil masuk ke ElevatorBay: simpan rekor jika lebih cepat & buka EscapeScene.
    /// </summary>
    public void TriggerEscape()
    {
        _isTimerRunning = false;

        if (bestEscapeTime <= 0f || currentEscapeTime < bestEscapeTime)
        {
            bestEscapeTime = currentEscapeTime;
            bestPlayerName = string.IsNullOrWhiteSpace(playerName) ? "Teknisi 09" : playerName;
        }

        SaveGame();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("EscapeScene");
    }

    /// <summary>
    /// Dipanggil saat pemain tertangkap The Observer: buka GameOverScene.
    /// </summary>
    public void TriggerGameOver()
    {
        _isTimerRunning = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("GameOverScene");
    }

    /// <summary>
    /// Memformat detik menjadi teks MM:SS.ff.
    /// </summary>
    public static string FormatTime(float seconds)
    {
        if (seconds < 0f) seconds = 0f;
        int minutes = Mathf.FloorToInt(seconds / 60f);
        float remSeconds = seconds % 60f;
        return $"{minutes:00}:{remSeconds:00.00}";
    }

    /// <summary>
    /// Menyimpan data pemain & rekor terbaik ke file blindspot_save.json di persistentDataPath.
    /// </summary>
    public void SaveGame()
    {
        GameSaveData data = new GameSaveData
        {
            playerName = playerName,
            fuseCount = fuseCount,
            bestEscapeTime = bestEscapeTime,
            bestPlayerName = bestPlayerName
        };

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SaveFilePath, json);
    }

    /// <summary>
    /// Memuat data pemain & rekor terbaik dari file blindspot_save.json jika tersedia.
    /// </summary>
    public void LoadGame()
    {
        if (!File.Exists(SaveFilePath)) return;

        string json = File.ReadAllText(SaveFilePath);
        if (string.IsNullOrWhiteSpace(json)) return;

        GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
        if (data != null)
        {
            playerName = string.IsNullOrWhiteSpace(data.playerName) ? "Teknisi 09" : data.playerName;
            fuseCount = Mathf.Max(0, data.fuseCount);
            bestEscapeTime = Mathf.Max(0f, data.bestEscapeTime);
            bestPlayerName = string.IsNullOrWhiteSpace(data.bestPlayerName) ? "-" : data.bestPlayerName;
        }
    }
}
