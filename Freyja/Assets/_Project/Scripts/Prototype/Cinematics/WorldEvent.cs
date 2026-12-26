using UnityEngine;

namespace Freyja.Prototype.Cinematics
{
    /// <summary>
    /// Acontecimento que não tira o controle do jogador (spec 232). O sinal liga a exceção de rotina do morador, em
    /// NpcScheduling/Data/overrides; aqui ficam o que o dispara, o lugar e o que sobra para quem não viu.
    /// </summary>
    [CreateAssetMenu(menuName = "Freyja/Evento no mundo", fileName = "Evento")]
    public sealed class WorldEvent : ScriptableObject
    {
        [Tooltip("Cinematic que precisa ter acontecido, vista ou não.")]
        [SerializeField] private string after;
        [Tooltip("Sinal do dia que muda a rotina do morador.")]
        [SerializeField] private string flag;
        [SerializeField] private string resident;
        [Tooltip("Aonde ele vai, no mundo.")]
        [SerializeField] private Vector3 place;
        [SerializeField, Min(.5f)] private float reach = 3f;
        [Tooltip("Hora em que o evento termina.")]
        [SerializeField, Range(0f, 24f)] private float untilHour = 19f;
        [Tooltip("Horas de jogo que a chegada do morador pode levar. Depois disso, o que dependia dela acontece sem ele.")]
        [SerializeField, Min(0f)] private float patienceHours = 1.5f;
        [Header("Rastro")]
        [SerializeField] private ReadableClue trace;
        [SerializeField] private Vector3 tracePosition;
        [SerializeField, Range(-360f, 360f)] private float traceYaw;
        [Header("Lagarto rosa")]
        [Tooltip("Raio do passeio em torno do ponto. 0 deixa o lagarto na volta pela ilha.")]
        [SerializeField, Min(0f)] private float lizardRadius;
        [SerializeField] private Vector3 lizardPosition;

        public string After => after;
        public string Flag => flag;
        public string Resident => resident;
        public Vector3 Place => place;
        public float Reach => reach;
        public float UntilHour => untilHour;
        public ReadableClue Trace => trace;
        public Vector3 TracePosition => tracePosition;
        public float TraceYaw => traceYaw;
        public float LizardRadius => lizardRadius;
        public Vector3 LizardPosition => lizardPosition;

        /// <summary>Começa no mesmo dia da cena, depois que ela devolve o controle e antes da hora final.</summary>
        public bool Starts(bool sceneHappened, bool scenePlaying, float hour) =>
            sceneHappened && !scenePlaying && hour < untilHour;

        /// <summary>O morador demorou demais: a história segue sem ele.</summary>
        public bool Overdue(float startedAt, float hour) => hour >= startedAt + patienceHours;

        public bool Arrived(Vector3 position) => (position - place).sqrMagnitude <= reach * reach;
    }
}
