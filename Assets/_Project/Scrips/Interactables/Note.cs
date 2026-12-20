using UnityEngine;

// Readable lore note / technician log.
public class Note : Interactable
{
    [SerializeField] private string noteTitle = "Note";
    [SerializeField, TextArea(4, 12)] private string noteBody = "";
    [SerializeField] private string readPrompt = "Read";

    public void Configure(string title, string body)
    {
        noteTitle = title;
        noteBody = body;
    }

    public override string GetPrompt(PlayerInteractor interactor)
    {
        return $"{readPrompt} {DisplayName}";
    }

    public override void Interact(PlayerInteractor interactor)
    {
        interactor.OpenNote(noteTitle, noteBody);
    }
}
