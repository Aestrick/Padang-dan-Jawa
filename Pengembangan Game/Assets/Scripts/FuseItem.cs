using UnityEngine;

/// <summary>
/// Objek sekring yang dapat diambil oleh pemain dengan tombol [E].
/// </summary>
public class FuseItem : MonoBehaviour, IInteractable
{
    [SerializeField] private string promptMessage = "[E] Ambil Sekring";

    public string GetPromptText()
    {
        return promptMessage;
    }

    public void Interact()
    {
        GameDataManager data = GameDataManager.EnsureInstance();
        data.AddFuse(1);
        Debug.Log($"[FuseItem] Sekring diambil! Total dibawa: {data.fuseCount}");

        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayPickupFuse();
        }

        // Hancurkan objek sekring setelah berhasil diambil
        Destroy(gameObject);
    }
}
