using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype.Cinematics
{
    /// <summary>
    /// Roteiro de uma cinematic (spec 229): planos de câmera, atores, gestos e falas, tudo relativo a uma âncora
    /// do mundo. O executor (<see cref="CinematicTake"/>) só interpreta estes dados.
    /// </summary>
    [CreateAssetMenu(menuName = "Freyja/Cinemática", fileName = "Cinematica")]
    public sealed class CinematicScript : ScriptableObject
    {
        public enum Move
        {
            /// <summary>Toca um gesto por cima da animação do ator e volta a ela.</summary>
            Clip,
            /// <summary>Gira o ator até <see cref="Beat.Yaw"/>.</summary>
            Turn,
            /// <summary>Vira a cabeça para outro papel, para um ponto ou, sem alvo, de volta à frente.</summary>
            Look,
            /// <summary>Tira o ator do plano.</summary>
            Exit
        }

        [Serializable]
        public struct Shot
        {
            [Tooltip("Anotação de direção; não aparece no jogo.")]
            public string Note;
            [Min(0f)] public float Start;
            [Tooltip("Câmera e foco relativos à âncora, no começo e no fim do plano.")]
            public Vector3 Eye, EyeEnd, Focus, FocusEnd;
            [Range(10f, 70f)] public float Fov, FovEnd;
        }

        [Serializable]
        public struct Actor
        {
            public string Role;
            [Tooltip("Posição relativa à âncora.")]
            public Vector3 Position;
            [Range(-360f, 360f)] public float Yaw;
            [Tooltip("No fim, o personagem verdadeiro fica onde a cena o deixou.")]
            public bool Stays;
        }

        [Serializable]
        public struct Prop
        {
            public GameObject Prefab;
            [Tooltip("Papel que segura o objeto entre as mãos. Vazio: fica parado na posição.")]
            public string Role;
            [Tooltip("Relativa à âncora ou, nas mãos, ao ponto médio entre elas.")]
            public Vector3 Position;
            [Range(-360f, 360f)] public float Yaw;
            [Tooltip("Nas mãos: dobra o pano, abrindo e juntando os braços, até este segundo da cena.")]
            [Min(0f)] public float FoldUntil;
        }

        /// <summary>Quando a cena toca sozinha (spec 230). Só as condições preenchidas contam, e todas precisam valer.</summary>
        [Serializable]
        public struct Trigger
        {
            private const float HeightReach = 4f;

            [Tooltip("Lugar ao ar livre, no mundo. Raio 0 ignora.")]
            public Vector3 Center;
            [Min(0f)] public float Radius;
            [Tooltip("Nome do prédio (BuildingReveal). Vazio ignora.")]
            public string Place;
            [Tooltip("Janela de horário. Iguais ignoram; pode atravessar a meia-noite.")]
            [Range(0f, 24f)] public float FromHour, ToHour;
            [Tooltip("Id da cena que precisa ter tocado antes.")]
            public string After;

            private bool HasHours => !Mathf.Approximately(FromHour, ToHour);

            public bool IsSet => Radius > 0f || HasHours || !string.IsNullOrEmpty(Place) || !string.IsNullOrEmpty(After);

            /// <param name="building">Prédio onde o jogador está; nulo ao ar livre.</param>
            public bool Met(Vector3 player, string building, float hour, HashSet<string> played)
            {
                if (!IsSet) return false;
                if (!string.IsNullOrEmpty(After) && !played.Contains(After)) return false;
                if (HasHours && !(FromHour < ToHour ? hour >= FromHour && hour < ToHour
                        : hour >= FromHour || hour < ToHour)) return false;
                if (!string.IsNullOrEmpty(Place) && Place != building) return false;
                if (Radius <= 0f) return true;
                Vector3 offset = player - Center;
                if (string.IsNullOrEmpty(Place) && building != null || Mathf.Abs(offset.y) > HeightReach) return false;
                return offset.x * offset.x + offset.z * offset.z <= Radius * Radius;
            }
        }

        [Serializable]
        public struct Beat
        {
            public string Role;
            [Min(0f)] public float Start;
            public Move Kind;
            public AnimationClip Clip;
            [Tooltip("Clip: repete até completar os segundos.")]
            public bool Loop;
            [Tooltip("Clip: velocidade (0 = 1). Abaixo de 1 alonga o gesto.")]
            [Min(0f)] public float Speed;
            [Tooltip("Clip: duração (0 = um ciclo). Turn: tempo do giro.")]
            [Min(0f)] public float Seconds;
            public float Yaw;
            [Tooltip("Look: papel observado. Vazio usa o ponto.")]
            public string TargetRole;
            [Tooltip("Look: ponto relativo à âncora. Zero e sem papel solta o olhar.")]
            public Vector3 Target;
        }

        [Serializable]
        public struct Line
        {
            public string Speaker;
            [TextArea] public string Text;
            [Min(0f)] public float Start;
            [Min(.5f)] public float Seconds;
        }

        [SerializeField] private string id;
        [SerializeField, Min(.5f)] private float duration = 10f;
        [SerializeField, Min(0f)] private float fadeIn = .5f;
        [SerializeField, Min(0f)] private float fadeOut = .5f;
        [SerializeField] private Trigger trigger;
        [Tooltip("Âncora no mundo das cenas com gatilho. As outras usam a de quem as chama.")]
        [SerializeField] private Vector3 anchor;
        [Tooltip("Vai para o caderno se o jogador pular a cena.")]
        [SerializeField, TextArea] private string objective;
        [SerializeField] private Shot[] shots = Array.Empty<Shot>();
        [SerializeField] private Actor[] actors = Array.Empty<Actor>();
        [SerializeField] private Prop[] props = Array.Empty<Prop>();
        [SerializeField] private Beat[] beats = Array.Empty<Beat>();
        [SerializeField] private Line[] lines = Array.Empty<Line>();

        public string Id => id;
        public float Duration => duration;
        public Trigger Start => trigger;
        public Vector3 Anchor => anchor;
        public string Objective => objective;
        public Shot[] Shots => shots;
        public Actor[] Actors => actors;
        public Prop[] Props => props;
        public Beat[] Beats => beats;
        public Line[] Lines => lines;

        public int ShotAt(float time)
        {
            int index = 0;
            for (int i = 1; i < shots.Length; i++)
                if (shots[i].Start <= time) index = i;
            return index;
        }

        /// <summary>Enquadramento no instante <paramref name="time"/>, relativo à âncora.</summary>
        public void Frame(float time, out Vector3 eye, out Vector3 focus, out float fov)
        {
            int index = ShotAt(time);
            Shot shot = shots[index];
            float end = index + 1 < shots.Length ? shots[index + 1].Start : duration;
            float progress = end > shot.Start ? Mathf.Clamp01((time - shot.Start) / (end - shot.Start)) : 1f;
            eye = Vector3.Lerp(shot.Eye, shot.EyeEnd, progress);
            focus = Vector3.Lerp(shot.Focus, shot.FocusEnd, progress);
            fov = Mathf.Lerp(shot.Fov, shot.FovEnd, progress);
        }

        /// <summary>Opacidade do preto de entrada e saída.</summary>
        public float Shade(float time)
        {
            float enter = fadeIn > 0f ? 1f - time / fadeIn : 0f;
            float leave = fadeOut > 0f ? (time - duration + fadeOut) / fadeOut : 0f;
            return Mathf.Clamp01(Mathf.Max(enter, leave));
        }

        public void Configure(string sceneId, float length, float enter, float leave, Shot[] cameraShots, Actor[] cast,
            Beat[] moves, Line[] subtitles)
        {
            id = sceneId;
            duration = length;
            fadeIn = enter;
            fadeOut = leave;
            shots = cameraShots;
            actors = cast;
            beats = moves;
            lines = subtitles;
        }

        public void ConfigureTrigger(Trigger when, Vector3 worldAnchor, string skippedObjective, Prop[] objects)
        {
            trigger = when;
            anchor = worldAnchor;
            objective = skippedObjective;
            props = objects;
        }

        private void OnValidate()
        {
            if (shots.Length > 0) shots[0].Start = 0f;
            Array.Sort(beats, (a, b) => a.Start.CompareTo(b.Start));
        }
    }
}
