using UnityEngine;

/// <summary>
/// ScriptableObject untuk menyimpan data catatan cerita (judul & isi teks).
/// Alasan memakai ScriptableObject: Memisahkan data naratif dari logika MonoBehaviour
/// sehingga desainer bisa membuat ratusan dokumen cerita baru langsung sebagai asset (.asset)
/// tanpa menduplikasi prefab atau mengedit kode.
/// </summary>
[CreateAssetMenu(fileName = "NewNoteData", menuName = "BlindSpot/Note Data")]
public class NoteData : ScriptableObject
{
    public string noteTitle;

    [TextArea(5, 14)]
    public string noteContent;
}
