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

    [Header("Parameter Deteksi Sinar UV")]
    [SerializeField] private float maxRevealDistance = 8.0f;
    [SerializeField] private float maxViewAngle = 28.0f;
    [SerializeField] private Color uvRevealColor = new Color(0.72f, 0.52f, 1.0f, 1f);

    private void Awake()
    {
        if (clueText == null) clueText = GetComponent<TMP_Text>();
        SetAlpha(0f);
    }

    /// <summary>
    /// Menerima kode 4-digit acak yang dihasilkan oleh KeypadDoor saat Start().
    /// </summary>
    public void SetCode(string fourDigitCode)
    {
        if (clueText != null)
        {
            clueText.text = $"KODE PINTU:\n{fourDigitCode}";
        }
    }

    private void Update()
    {
        bool shouldReveal = CanBeRevealedByUV();
        SetAlpha(shouldReveal ? 1f : 0f);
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
