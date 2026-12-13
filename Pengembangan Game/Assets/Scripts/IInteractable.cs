/// <summary>
/// Kontrak antarmuka untuk semua objek di dunia game yang dapat diinteraksi dengan tombol [E].
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// Menjalankan aksi interaksi saat pemain menekan tombol [E].
    /// </summary>
    void Interact();

    /// <summary>
    /// Mengembalikan teks petunjuk yang ditampilkan di tengah layar HUD.
    /// </summary>
    string GetPromptText();
}
