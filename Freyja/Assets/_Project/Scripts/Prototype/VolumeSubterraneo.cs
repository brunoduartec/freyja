using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Spec 183: marca um volume abaixo do mar (o túnel da mina) onde a sessão não deve tratar o jogador
    /// como caído. Registra os limites dos renderers filhos em <see cref="CaisSessionController.SafeVolumes"/>.
    /// </summary>
    public sealed class VolumeSubterraneo : MonoBehaviour
    {
        Bounds registered;
        bool active;

        void OnEnable()
        {
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            registered = renderers[0].bounds;
            foreach (var r in renderers) registered.Encapsulate(r.bounds);
            registered.Expand(1f);
            CaisSessionController.SafeVolumes.Add(registered);
            active = true;
        }

        void OnDisable()
        {
            if (active) CaisSessionController.SafeVolumes.Remove(registered);
            active = false;
        }
    }
}
