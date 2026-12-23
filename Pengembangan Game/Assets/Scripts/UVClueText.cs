using TMPro;
using UnityEngine;

/// <summary>
/// Menampilkan kode 4-digit rahasia pada dinding koridor HANYA ketika pemain menyorotnya
/// dengan Senter Mode UV (Q), berada dalam jarak < 8m, sudut pandang kamera mengarah ke teks,
/// dan tidak terhalang dinding. Alasan: Memaksa pemain mengambil risiko memakai mode UV yang boros baterai.
/// </summary>
public class UVClueText : MonoBehaviour
{
    [Header("Referensi Player & Teks 3D")]
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private TMP_Text clueText;

    [Header("Bagian Kode Terpecah (1 = 2 digit awal, 2 = 2 digit akhir, 0 = penuh)")]
    [SerializeField] private int partIndex = 1;

    [Header("Parameter Deteksi Sinar UV")]
    [SerializeField] private float maxRevealDistance = 8.0f;
    [SerializeField] private float maxViewAngle = 35.0f;
    [SerializeField] private Color uvRevealColor = new Color(0.62f, 0.78f, 1.0f, 1f);

    private bool _hasBeenScanned = false;

    public int PartIndex => partIndex;

    private void Awake()
    {
        if (clueText == null) clueText = GetComponent<TMP_Text>();
        SetAlpha(0f);
    }

    /// <summary>
    /// Menerima kode 4-digit acak yang dihasilkan oleh KeypadDoor saat Start()
    /// dan memformatnya sesuai bagian (2+2 digit terpecah).
    /// </summary>
    public void SetCode(string fourDigitCode)
    {
        if (clueText == null || string.IsNullOrEmpty(fourDigitCode)) return;

        string padded = fourDigitCode.PadLeft(4, '0');
        if (partIndex == 1)
        {
            clueText.text = $"KODE BAG. 1: {padded.Substring(0, 2)}--";
        }
        else if (partIndex == 2)
        {
            clueText.text = $"KODE BAG. 2: --{padded.Substring(2, 2)}";
        }
        else
        {
            clueText.text = $"KODE PINTU:\n{padded}";
        }
    }

    private void Update()
    {
        bool shouldReveal = CanBeRevealedByUV();
        SetAlpha(shouldReveal ? 1f : 0f);

        if (shouldReveal && !_hasBeenScanned)
        {
            _hasBeenScanned = true;
            GameDataManager.EnsureInstance().MarkUVPartScanned(partIndex);
            Debug.Log($"[UVClueText] Kode UV Bagian {partIndex} berhasil di-scan!");
        }
    }

    private bool CanBeRevealedByUV()
    {
        if (playerController == null || !playerController.IsUVMode) return false;

        Camera cam = playerController.PlayerCamera;
        if (cam == null) return false;

        Vector3 camPos = cam.transform.position;
        Vector3 toClue = transform.position - camPos;
        float dist = toClue.magnitude;
        if (dist > maxRevealDistance || dist < 0.05f) return false;

        Vector3 dir = toClue / dist;
        float angle = Vector3.Angle(cam.transform.forward, dir);
        if (angle > maxViewAngle) return false;

        // Pastikan tidak terhalang tembok di antara kamera dan teks dinding
        if (Physics.Raycast(camPos, dir, out RaycastHit hit, dist - 0.15f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform != transform && !hit.transform.IsChildOf(transform) &&
                hit.transform != playerController.transform && !hit.transform.IsChildOf(playerController.transform))
            {
                return false;
            }
        }

        return true;
    }

    private void SetAlpha(float alpha)
    {
        if (clueText == null) return;
        Color c = uvRevealColor;
        c.a = alpha;
        clueText.color = c;
    }
}
