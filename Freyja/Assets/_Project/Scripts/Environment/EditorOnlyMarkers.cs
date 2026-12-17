using UnityEngine;

namespace Freyja.Environment
{
    // Marcadores de planejamento: aparecem na edição e somem ao jogar. A tag EditorOnly os tira das builds.
    [DisallowMultipleComponent]
    public sealed class EditorOnlyMarkers : MonoBehaviour
    {
        private void Awake() => gameObject.SetActive(false);
    }
}
