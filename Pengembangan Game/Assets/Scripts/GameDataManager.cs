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
    public float mouseSensitivity = 0.15f;
    public float masterVolume = 0.85f;
}

/// <summary>
/// Singleton pengelola data lintas scene: nama pemain, jumlah sekring, progres puzzle,
/// pengaturan sensitivitas/volume, timer kabur, rekor terbaik, transisi Escape/GameOver,
/// dan penyimpanan JSON permanen.
/// </summary>
public class GameDataManager : MonoBehaviour
{
    public static GameDataManager Instance { get; private set; }

    [Header("Data Sesi Pemain")]
    public string playerName = "Teknisi 09";
    public int fuseCount = 0;
    public int totalFusesCollected = 0;
    public int installedFuses = 0;
    public float currentEscapeTime = 0f;

    [Header("Progres Eksplorasi & Puzzle")]
    public bool hasKeycard = false;
    public bool isObserverAwakened = false;
    public bool isPowerRestored = false;
    public bool isExitDoorUnlocked = false;
    public bool uvPart1Scanned = false;
    public bool uvPart2Scanned = false;

    [Header("Pengaturan Pemain (Disimpan ke JSON)")]
    public float mouseSensitivity = 0.15f;
    public float masterVolume = 0.85f;

    [Header("Rekor Terbaik")]
    public float bestEscapeTime = 0f;
    public string bestPlayerName = "-";

    private bool _isTimerRunning = false;
    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "blindspot_save.json");

    public bool IsTimerRunning => _isTimerRunning;
    public int ScannedUVCount => (uvPart1Scanned ? 1 : 0) + (uvPart2Scanned ? 1 : 0);

    /// <summary>
    /// Memastikan instance GameDataManager selalu tersedia meskipun BunkerScene dijalankan langsung di Editor.
    /// </summary>
    public static GameDataManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        GameDataManager existing = FindFirstObjectByType<GameDataManager>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        GameObject go = new GameObject("GameDataManager");
        Instance = go.AddComponent<GameDataManager>();
        return Instance;
    }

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
        AudioListener.volume = masterVolume;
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
        ResetSessionProgress();
        _isTimerRunning = false;
        SaveGame();
    }

    /// <summary>
    /// Memulai sesi baru di BunkerScene (reset progres sesi & mulai menghitung waktu kabur).
    /// </summary>
    public void StartRunTimer()
    {
        ResetSessionProgress();
        _isTimerRunning = true;
    }

    private void ResetSessionProgress()
    {
        fuseCount = 0;
        totalFusesCollected = 0;
        installedFuses = 0;
        currentEscapeTime = 0f;
        hasKeycard = false;
        isObserverAwakened = false;
        isPowerRestored = false;
        isExitDoorUnlocked = false;
        uvPart1Scanned = false;
        uvPart2Scanned = false;
    }

    /// <summary>
    /// Menambah jumlah sekring yang dibawa pemain dan menyimpannya ke JSON.
    /// </summary>
    public void AddFuse(int amount = 1)
    {
        if (amount <= 0) return;
        fuseCount += amount;
        totalFusesCollected += amount;
        SaveGame();
        GameEvents.RaiseFuseCollected(totalFusesCollected);

        // Bangunkan The Observer tepat saat sekring pertama diambil
        if (!isObserverAwakened && totalFusesCollected >= 1)
        {
            isObserverAwakened = true;
            GameEvents.RaiseObserverAwakened();
        }
    }

    /// <summary>
    /// Menggunakan sekring dari inventori pemain saat dipasang ke FuseBox.
    /// </summary>
    public bool ConsumeFuse(int amount = 1)
    {
        if (fuseCount < amount) return false;
        fuseCount -= amount;
        installedFuses += amount;
        SaveGame();
        return true;
    }

    public void SetHasKeycard(bool value)
    {
        if (hasKeycard == value) return;
        hasKeycard = value;
        if (hasKeycard)
        {
            GameEvents.RaiseKeycardCollected();
        }
    }

    public void MarkUVPartScanned(int partIndex)
    {
        bool changed = false;
        if (partIndex == 1 && !uvPart1Scanned)
        {
            uvPart1Scanned = true;
            changed = true;
        }
        else if (partIndex == 2 && !uvPart2Scanned)
        {
            uvPart2Scanned = true;
            changed = true;
        }
        else if (partIndex == 0 && (!uvPart1Scanned || !uvPart2Scanned))
        {
            uvPart1Scanned = true;
            uvPart2Scanned = true;
            changed = true;
        }

        if (changed)
        {
            GameEvents.RaiseUVClueScanned(partIndex);
        }
    }

    public void SetPowerRestored(bool value)
    {
        isPowerRestored = value;
    }

    public void SetExitDoorUnlocked(bool value)
    {
        if (isExitDoorUnlocked == value) return;
        isExitDoorUnlocked = value;
        if (isExitDoorUnlocked)
        {
            GameEvents.RaiseExitDoorUnlocked();
        }
    }

    public void SetMouseSensitivity(float value, bool saveImmediately = true)
    {
        mouseSensitivity = Mathf.Clamp(value, 0.02f, 1.0f);
        if (saveImmediately) SaveGame();
        GameEvents.RaiseSettingsChanged(mouseSensitivity, masterVolume);
    }

    public void SetMasterVolume(float value, bool saveImmediately = true)
    {
        masterVolume = Mathf.Clamp01(value);
        AudioListener.volume = masterVolume;
        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.SetMasterVolume(masterVolume);
        }
        if (saveImmediately) SaveGame();
        GameEvents.RaiseSettingsChanged(mouseSensitivity, masterVolume);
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
            bestPlayerName = bestPlayerName,
            mouseSensitivity = mouseSensitivity,
            masterVolume = masterVolume
        };

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SaveFilePath, json);
    }

    /// <summary>
    /// Memuat data pemain, pengaturan, & rekor terbaik dari file blindspot_save.json jika tersedia.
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

            if (json.Contains("\"mouseSensitivity\""))
            {
                mouseSensitivity = Mathf.Clamp(data.mouseSensitivity, 0.02f, 1.0f);
            }
            if (json.Contains("\"masterVolume\""))
            {
                masterVolume = Mathf.Clamp01(data.masterVolume);
            }
        }
    }
}
