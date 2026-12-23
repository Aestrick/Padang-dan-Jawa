using TMPro;
using UnityEngine;

/// <summary>
/// Panel FuseBox yang membutuhkan 3 sekring. Setiap sekring yang dipasang memunculkan
/// indikator kubus hijau. Saat 3 sekring terpasang, FuseBox TIDAK langsung membuka ExitDoor,
/// melainkan memicu GameEvents.OnPowerRestored agar KeypadDoor aktif (Event-Driven Architecture).
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class FuseBox : MonoBehaviour, IInteractable
{
    [Header("Konfigurasi Sekring")]
    [SerializeField] private int requiredFuses = 3;
    [SerializeField] private GameObject greenIndicatorPrefab;
    [SerializeField] private Transform[] indicatorSlots;

    [Header("Referensi HUD")]
    [SerializeField] private TMP_Text statusText;

    private int _installedFuses = 0;
    private bool _isPowerActive = false;

    public int InstalledFuses => _installedFuses;
    public bool IsPowerActive => _isPowerActive;

    private void Awake()
    {
        requiredFuses = Mathf.Max(1, requiredFuses);
        _installedFuses = 0;
        _isPowerActive = false;

        BoxCollider col = GetComponent<BoxCollider>();
        if (col != null)
        {
            col.enabled = true;
            col.isTrigger = false;
        }
    }

    private void Start()
    {
        if (statusText == null)
        {
            GameObject statusObj = GameObject.Find("StatusText");
            if (statusObj != null)
            {
                statusText = statusObj.GetComponent<TMP_Text>();
            }
        }
    }

    public string GetPromptText()
    {
        if (_isPowerActive)
        {
            return "LISTRIK AKTIF (Gunakan Keypad Pintu)";
        }

        int carried = GameDataManager.Instance != null ? GameDataManager.Instance.fuseCount : 0;
        if (carried > 0)
        {
            return $"[E] Pasang Sekring ({_installedFuses}/{requiredFuses})";
        }

        return $"Butuh Sekring ({_installedFuses}/{requiredFuses} terpasang)";
    }

    public void Interact()
    {
        if (_isPowerActive)
        {
            Debug.Log("[FuseBox] Listrik sudah aktif.");
            return;
        }

        GameDataManager data = GameDataManager.EnsureInstance();
        int carried = data != null ? data.fuseCount : 0;

        if (carried <= 0)
        {
            if (statusText != null)
            {
                statusText.text = $"Sekring tidak cukup! Cari sekring kuning di ruangan ({_installedFuses}/{requiredFuses} terpasang).";
            }
            Debug.Log($"[FuseBox] Tidak ada sekring yang dibawa ({_installedFuses}/{requiredFuses} terpasang).");
            return;
        }

        int remainingNeeded = requiredFuses - _installedFuses;
        int toInstall = Mathf.Min(carried, remainingNeeded);
        if (toInstall <= 0 || !data.ConsumeFuse(toInstall))
        {
            return;
        }

        // Pasang semua sekring yang dibawa (hingga mencapai requiredFuses) dan munculkan indikator hijau
        for (int i = 0; i < toInstall; i++)
        {
            SpawnGreenIndicator(_installedFuses);
            _installedFuses++;
        }

        Debug.Log($"[FuseBox] Sekring terpasang: {_installedFuses}/{requiredFuses}");

        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayPickupFuse();
        }

        // Beritahu ObserverAI (eskalasi kecepatan) dan HUD Objective Tracker
        GameEvents.RaiseFuseInstalled(_installedFuses, requiredFuses);

        if (_installedFuses >= requiredFuses)
        {
            _isPowerActive = true;
            data.SetPowerRestored(true);
            if (statusText != null)
            {
                statusText.text = "LISTRIK AKTIF! CARI 2 KODE UV & BUKA KEYPAD PINTU";
            }

            Debug.Log("[FuseBox] Listrik menyala (3/3)! Memicu GameEvents.RaisePowerRestored().");
            // Pancarkan event ke KeypadDoor & sistem lain tanpa referensi langsung
            GameEvents.RaisePowerRestored();
        }
        else if (statusText != null)
        {
            statusText.text = $"Sekring terpasang ({_installedFuses}/{requiredFuses}). Pasang sisanya!";
        }
    }

    private void SpawnGreenIndicator(int slotIndex)
    {
        Transform slot = (indicatorSlots != null && slotIndex < indicatorSlots.Length && indicatorSlots[slotIndex] != null)
            ? indicatorSlots[slotIndex]
            : null;

        if (greenIndicatorPrefab != null)
        {
            Transform parent = slot != null ? slot : transform;
            Vector3 pos = slot != null ? slot.position : transform.TransformPoint(new Vector3(-0.28f + slotIndex * 0.28f, 0.25f, 0.55f));
            Quaternion rot = slot != null ? slot.rotation : transform.rotation;
            Instantiate(greenIndicatorPrefab, pos, rot, parent);
            return;
        }

        // Fallback indikator kubus hijau menyala jika prefab tidak terhubung
        GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Cube);
        indicator.name = $"FuseIndicator_{slotIndex + 1}";
        Collider col = indicator.GetComponent<Collider>();
        if (col != null) Destroy(col);
        indicator.transform.SetParent(transform, false);
        indicator.transform.localPosition = new Vector3(-0.28f + slotIndex * 0.28f, 0.28f, 0.56f);
        indicator.transform.localScale = new Vector3(0.16f, 0.16f, 0.12f);

        Renderer rend = indicator.GetComponent<Renderer>();
        if (rend != null)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = urpLit != null ? new Material(urpLit) : new Material(Shader.Find("Standard"));
            mat.SetColor("_BaseColor", new Color(0.15f, 1f, 0.35f, 1f));
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.2f, 2.2f, 0.5f, 1f));
            rend.material = mat;
        }
    }
}
