using UnityEngine;

/// <summary>
/// Objek kertas/tablet catatan cerita di dunia game yang mengimplementasikan IInteractable.
/// Memegang referensi ke asset ScriptableObject NoteData dan membukanya lewat NoteReaderUI saat [E] ditekan.
/// </summary>
public class StoryNote : MonoBehaviour, IInteractable
{
    [Header("Data Catatan & Panel Baca")]
    [SerializeField] private NoteData noteData;
    [SerializeField] private NoteReaderUI noteReaderUI;

    public string GetPromptText()
    {
        string title = noteData != null && !string.IsNullOrWhiteSpace(noteData.noteTitle)
            ? noteData.noteTitle
            : "Catatan";
        return $"[E] Baca: {title}";
    }

    public void Interact()
    {
        if (noteData != null && noteReaderUI != null)
        {
            noteReaderUI.OpenNote(noteData);
        }
    }
}
