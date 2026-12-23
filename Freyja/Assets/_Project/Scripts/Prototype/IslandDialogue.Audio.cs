namespace Freyja.Prototype
{
    // Estado do caderno, do mapa e da conversa lido pelo diretor de áudio (spec 228).
    public sealed partial class IslandDialogue
    {
        internal bool AudioNotebook => readingNotebook;
        internal bool AudioMap => readingNotebook && notebookView == NotebookView.Map;
        internal int AudioNotebookView => (int)notebookView;
        internal int AudioNotebookCount => notebook.Count;
        internal bool AudioConversation => speaker != null;
        internal int AudioChoice => focusedChoice;
        internal bool AudioEvidence => choosingEvidence;
        internal bool AudioInventory => readingInventory;
        internal int InventoryCount => inventory != null ? inventory.CollectedCount : 0;
    }
}
