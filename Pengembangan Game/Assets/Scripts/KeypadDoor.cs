using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Panel Keypad di dekat ExitDoor yang mengimplementasikan IInteractable.
/// - Menghasilkan kode 4-digit acak (1000..9999) saat Start() dan mengirimnya ke UVClueText.
/// - Berlangganan GameEvents.OnPowerRestored di OnEnable/OnDisable agar hanya aktif setelah listrik menyala.
/// - Membuka ExitDoor secara halus menggunakan Coroutine (Vector3.Lerp) saat kode benar.
/// </summary>
public class KeypadDoor : MonoBehaviour, IInteractable
{
    [Header("Referensi Puzzle & Pintu")]
    [SerializeField] private UVClueText uvClueText;
    [SerializeField] private UVClueText[] uvClueTexts;
    [SerializeField] private KeypadUI keypadUI;
    [SerializeField] private Transform exitDoor;
    [SerializeField] private Vector3 doorOpenOffset = new Vector3(0f, 3.6f, 0f);
    [SerializeField] private float doorOpenDuration = 1.8f;
    [SerializeField] private TMP_Text statusText;

    private string _passcode = "4902";
    private bool _isPowerRestored = false;
    private bool _isDoorUnlocked = false;

    public string Passcode => _passcode;

    private void OnEnable()
    {
        // Subscribe di OnEnable dan unsubscribe di OnDisable untuk mencegah event ganda/MissingReference
        GameEvents.OnPowerRestored += HandlePowerRestored;
    }

    private void OnDisable()
    {
        GameEvents.OnPowerRestored -= HandlePowerRestored;
    }

    private void Start()
    {
        // Generate kode acak 4-digit (1000..9999) setiap kali permainan dimulai agar tidak bisa dihafal
        _passcode = Random.Range(1000, 10000).ToString();

        // Distribusikan kode 4-digit ke seluruh UVClueText (2 digit awal + 2 digit akhir)
        UVClueText[] targets = uvClueTexts;
        if (targets == null || targets.Length == 0)
        {
            targets = FindObjectsByType<UVClueText>(FindObjectsSortMode.None);
        }

        bool assignedAny = false;
        if (targets != null && targets.Length > 0)
        {
            foreach (UVClueText clue in targets)
            {
                if (clue != null)
                {
                    clue.SetCode(_passcode);
                    assignedAny = true;
                }
            }
        }

        if (!assignedAny)
        {
            if (uvClueText == null) uvClueText = FindFirstObjectByType<UVClueText>();
            if (uvClueText != null) uvClueText.SetCode(_passcode);
        }

        if (keypadUI == null)
        {
            keypadUI = FindFirstObjectByType<KeypadUI>(FindObjectsInactive.Include);
        }

        if (exitDoor == null)
        {
            GameObject foundDoor = GameObject.Find("ExitDoor");
            if (foundDoor != null)
            {
                exitDoor = foundDoor.transform;
            }
        }
    }

    private void HandlePowerRestored()
    {
        _isPowerRestored = true;
    }

    public string GetPromptText()
    {
        if (_isDoorUnlocked)
        {
            return "PINTU TERBUKA";
        }

        if (!_isPowerRestored)
        {
            return "Butuh Listrik (Pasang 3 Sekring Dulu)";
        }

        return "[E] Buka Keypad Pintu";
    }

    public void Interact()
    {
        if (_isDoorUnlocked) return;

        if (!_isPowerRestored)
        {
            if (statusText != null)
            {
                statusText.text = "Keypad belum menyala! Pasang 3 sekring di FuseBox terlebih dahulu.";
            }
            return;
        }

        if (keypadUI != null)
        {
            keypadUI.OpenKeypad(this);
        }
    }

    /// <summary>
    /// Memvalidasi kode 4-digit yang dimasukkan pemain pada KeypadUI.
    /// </summary>
    public bool TrySubmitCode(string enteredCode)
    {
        if (!_isPowerRestored || _isDoorUnlocked) return false;

        string sanitized = string.IsNullOrEmpty(enteredCode) ? string.Empty : enteredCode.Trim();
        if (sanitized == _passcode)
        {
            UnlockAndOpenDoor();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Membuka ExitDoor dari KeypadDoor agar Coroutine berjalan di objek aktif (bukan di KeypadUI yang ditutup).
    /// </summary>
    public void UnlockAndOpenDoor()
    {
        if (_isDoorUnlocked) return;
        _isDoorUnlocked = true;

        GameDataManager.EnsureInstance().SetExitDoorUnlocked(true);
        Debug.Log("[KeypadDoor] KODE BENAR! Membuka ExitDoor...");

        if (statusText != null)
        {
            statusText.text = "KODE BENAR! PINTU KELUAR TERBUKA — MASUK KE ELEVATOR BAY!";
        }

        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayDoorOpen();
        }

        if (exitDoor == null)
        {
            GameObject foundDoor = GameObject.Find("ExitDoor");
            if (foundDoor != null)
            {
                exitDoor = foundDoor.transform;
            }
        }

        if (exitDoor != null)
        {
            exitDoor.gameObject.SetActive(true);
            StartCoroutine(OpenExitDoorRoutine());
        }
        else
        {
            Debug.LogError("[KeypadDoor] Referensi exitDoor masih null! Pastikan objek ExitDoor ada dan terhubung di BunkerScene.");
        }
    }

    private IEnumerator OpenExitDoorRoutine()
    {
        Vector3 startPos = exitDoor.position;
        Vector3 targetPos = startPos + doorOpenOffset;
        float duration = Mathf.Max(0.05f, doorOpenDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            exitDoor.position = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }

        exitDoor.position = targetPos;

        // Nonaktifkan semua Collider milik ExitDoor setelah terbuka agar tidak menghalangi jalan ke ElevatorBay
        foreach (Collider col in exitDoor.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }
    }
}
