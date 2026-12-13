using System.IO;
using UnityEngine;

/// <summary>
/// Struktur data yang disimpan ke file JSON.
/// </summary>
[System.Serializable]
public class GameSaveData
{
    public string playerName = "Teknisi 09";
    public int fuseCount = 0;
}

/// <summary>
/// Singleton pengelola data lintas scene (nama pemain, jumlah sekring, dan penyimpanan JSON).
/// </summary>
public class GameDataManager : MonoBehaviour
{
    public static GameDataManager Instance { get; private set; }

    [Header("Data Pemain")]
    public string playerName = "Teknisi 09";
    public int fuseCount = 0;

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "blindspot_save.json");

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

    /// <summary>
    /// Menyimpan nama pemain dari Main Menu dan mereset progres sekring sesi baru.
    /// </summary>
    public void SetPlayerName(string newName)
    {
        playerName = string.IsNullOrWhiteSpace(newName) ? "Teknisi 09" : newName.Trim();
        fuseCount = 0;
        SaveGame();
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
    /// Menyimpan data pemain ke file blindspot_save.json di persistentDataPath.
    /// </summary>
    public void SaveGame()
    {
        GameSaveData data = new GameSaveData
        {
            playerName = playerName,
            fuseCount = fuseCount
        };

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SaveFilePath, json);
    }

    /// <summary>
    /// Memuat data pemain dari file blindspot_save.json jika tersedia.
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
        }
    }
}
