using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Ajustes da missão dos caranguejos (spec 243). O gatilho ainda depende de decisão de roteiro: trocar o marco
    /// aqui basta.
    /// </summary>
    [CreateAssetMenu(menuName = "Freyja/Missão dos caranguejos")]
    public sealed class CrabHuntSettings : ScriptableObject
    {
        [Header("Gatilho provisório")]
        [Tooltip("Marco da partida que muda a rotina do menino.")]
        [SerializeField] private string after = FirstMission.WalkDone;
        [Tooltip("Sinal do dia que liga a exceção de rotina em NpcScheduling/Data/overrides.")]
        [SerializeField] private string flag = "caranguejos_tomas";
        [Tooltip("Ponto de IslandWorkplaces na praia.")]
        [SerializeField] private string place = "vida_caranguejo";

        [Header("Desafio")]
        [SerializeField, Min(1)] private int goal = 5;
        [SerializeField, Min(10f)] private float seconds = 40f;
        [Tooltip("Distância para pegar um caranguejo.")]
        [SerializeField, Min(.5f)] private float reach = 1.35f;
        [Tooltip("Depois desta hora ele não começa outra tentativa.")]
        [SerializeField] private float lastHour = 17f;

        [Header("Chapéu, no espaço do osso da cabeça")]
        [SerializeField] private GameObject hat;
        [SerializeField] private Vector3 hatPosition;
        [SerializeField] private Vector3 hatAngles;
        [SerializeField] private Vector3 hatScale = Vector3.one;

        public string After => after;
        public string Flag => flag;
        public string Place => place;
        public int Goal => goal;
        public float Seconds => seconds;
        public float Reach => reach;
        public float LastHour => lastHour;

        /// <summary>O mesmo chapéu, largado no chão, para quem chega à noite sem ele (spec 258).</summary>
        internal GameObject DropHat(Vector3 place)
        {
            if (hat == null) return null;
            GameObject lost = Instantiate(hat, place, Quaternion.Euler(0f, 35f, 0f) * hat.transform.rotation);
            lost.name = "Chapéu de palha";
            return lost;
        }

        internal GameObject PutHatOn(Transform head)
        {
            if (hat == null || head == null) return null;
            GameObject worn = Instantiate(hat, head);
            worn.name = "Chapéu de palha";
            worn.transform.localPosition = hatPosition;
            worn.transform.localRotation = Quaternion.Euler(hatAngles);
            worn.transform.localScale = hatScale;
            return worn;
        }
    }
}
