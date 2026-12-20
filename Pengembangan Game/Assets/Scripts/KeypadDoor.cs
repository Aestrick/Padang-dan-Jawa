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

        if (uvClueText != null)
        {
            uvClueText.SetCode(_passcode);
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

        if (enteredCode == _passcode)
        {
            _isDoorUnlocked = true;

            if (statusText != null)
            {
                statusText.text = "KODE BENAR! PINTU KELUAR TERBUKA — MASUK KE ELEVATOR BAY!";
            }

            if (HorrorAudioManager.Instance != null)
            {
                HorrorAudioManager.Instance.PlayDoorOpen();
            }

            if (exitDoor != null)
            {
                StartCoroutine(OpenExitDoorRoutine());
            }

            return true;
        }

        return false;
    }

    private IEnumerator OpenExitDoorRoutine()
    {
        Vector3 startPos = exitDoor.position;
        Vector3 targetPos = startPos + doorOpenOffset;
        float elapsed = 0f;

        while (elapsed < doorOpenDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / doorOpenDuration);
            exitDoor.position = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }

        exitDoor.position = targetPos;
    }
}
