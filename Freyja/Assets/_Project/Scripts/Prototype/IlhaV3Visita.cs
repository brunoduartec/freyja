using System.Collections;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Teste da ilha v3 (spec 174): com este objeto ativo, o jogo começa no cais da ilha v3 com a câmera de
    /// exploração e a recuperação de queda valendo lá. Desativado (padrão na cena), a ilha atual segue igual.
    /// </summary>
    public sealed class IlhaV3Visita : MonoBehaviour
    {
        [SerializeField] private CaisSessionController session;
        [SerializeField] private string islandName = "Ilha v3 — teste";
        [SerializeField] private Vector2 arrival = new Vector2(-28.5f, -44.5f); // no cais de pedra, fora do bloco do galpão
        [SerializeField] private Vector2 lookAt = new Vector2(-5f, -9f);
        [SerializeField] private Bounds area = new Bounds(new Vector3(0f, 15f, 22f), new Vector3(160f, 60f, 200f));

        public bool Arrived { get; private set; }

        private IEnumerator Start()
        {
            if (session == null) session = FindAnyObjectByType<CaisSessionController>();
            var island = GameObject.Find(islandName);
            if (session == null || island == null)
            {
                Debug.LogWarning("Ilha v3: sessão ou ilha ausente; o jogo segue na ilha atual.", this);
                yield break;
            }
            while (!session.IsInitialized) yield return null;

            Vector3 origin = island.transform.position;
            Vector3 top = origin + new Vector3(arrival.x, 60f, arrival.y);
            if (!Physics.Raycast(top, Vector3.down, out RaycastHit ground, 120f, ~0, QueryTriggerInteraction.Ignore))
            {
                Debug.LogWarning("Ilha v3: cais sem piso; o jogo segue na ilha atual.", this);
                yield break;
            }
            Vector2 dir = lookAt - arrival;
            var rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0f);
            var bounds = new Bounds(origin + area.center, area.size);
            Arrived = session.Relocate(ground.point, rotation, bounds);
            if (!Arrived) Debug.LogWarning("Ilha v3: não foi possível levar a sessão ao cais.", this);
        }
    }
}
