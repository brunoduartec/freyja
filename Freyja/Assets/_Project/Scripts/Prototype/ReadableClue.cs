using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Papel que o jogador lê com E, no painel de inspeção, e que entra no caderno como fato observado (spec 231).</summary>
    [DisallowMultipleComponent]
    public sealed class ReadableClue : MonoBehaviour
    {
        private static readonly List<ReadableClue> active = new List<ReadableClue>();
        internal static IReadOnlyList<ReadableClue> Active => active;

        [Tooltip("Registro no caderno.")]
        [SerializeField] private string id;
        [SerializeField] private string action = "Examinar";
        [SerializeField, Min(.5f)] private float range = 1.8f;
        [Header("Papel")]
        [SerializeField] private string heading;
        [Tooltip("Uma linha por item. Com ~ na frente, sai riscada.")]
        [SerializeField] private string[] lines = System.Array.Empty<string>();
        [Header("Caderno")]
        [SerializeField] private string source;
        [SerializeField] private string location;
        [SerializeField, TextArea] private string fact;
        [Tooltip("Próximo passo depois da primeira leitura.")]
        [SerializeField, TextArea] private string lead;

        public string Id => id;
        public string Action => action;
        public string Heading => heading;
        public string[] Lines => lines;
        public string Source => source;
        public string Location => location;
        public string Fact => fact;
        public string Lead => string.IsNullOrEmpty(NextStep) ? lead : NextStep;
        /// <summary>Próximo passo escolhido pelo que o jogador já fez, no lugar do escrito na pista.</summary>
        public string NextStep { get; set; }
        /// <summary>Cinematic que deixou a pista; ler encerra o próximo passo dela.</summary>
        public string Scene { get; set; }

        /// <summary>Pista que nasce durante o jogo, sem prefab.</summary>
        internal static ReadableClue Leave(GameObject thing, string record, string title, string[] written, string place, string found)
        {
            var clue = thing.AddComponent<ReadableClue>();
            clue.id = record;
            clue.heading = clue.source = title;
            clue.lines = written;
            clue.location = place;
            clue.fact = found;
            return clue;
        }

        /// <summary>A pista mais próxima ao alcance de <paramref name="player"/>, ou nulo.</summary>
        public static ReadableClue Nearest(Vector3 player)
        {
            ReadableClue result = null;
            float best = float.PositiveInfinity;
            foreach (ReadableClue clue in active)
            {
                float distance = (clue.transform.position - player).sqrMagnitude;
                if (distance > clue.range * clue.range || distance >= best) continue;
                result = clue;
                best = distance;
            }
            return result;
        }

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);
    }
}
