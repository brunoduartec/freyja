using System;
using System.Collections.Generic;
using Freyja.Environment;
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
            Exit,
            /// <summary>Anda em linha reta até <see cref="Beat.Target"/> em <see cref="Beat.Seconds"/>, com o clipe em laço.</summary>
            Walk,
            /// <summary>Baixa a cabeça, até o próximo Look.</summary>
            Bow,
            /// <summary>A mão direita risca o que a esquerda segura.</summary>
            Write,
            /// <summary>A mão direita arranca o objeto dela de cima do que a esquerda segura.</summary>
            Tear,
            /// <summary>Solta o objeto da mão direita, que plana até <see cref="Beat.Target"/>.</summary>
            Drop,
            /// <summary>Estende a mão direita, palma para cima, até <see cref="Beat.Target"/> por <see cref="Beat.Seconds"/>.</summary>
            Offer,
            /// <summary>O ator, um animal pequeno, sobe pela mão direita de <see cref="Beat.TargetRole"/> até o ombro.</summary>
            Climb,
            /// <summary>Sacode as plantas junto ao ator.</summary>
            Rustle,
            /// <summary>O animal acende aos poucos durante <see cref="Beat.Seconds"/> e se apaga no fim.</summary>
            Glow,
            /// <summary>Rema com as duas mãos por <see cref="Beat.Seconds"/>.</summary>
            Row,
            /// <summary>Abraça <see cref="Beat.TargetRole"/> por <see cref="Beat.Seconds"/>.</summary>
            Hug,
            /// <summary>A mão direita ajeita a manga esquerda, onde vai a tira.</summary>
            Sleeve,
            /// <summary>O animal salta do ombro ao de <see cref="Beat.TargetRole"/> ou ao chão, em <see cref="Beat.Target"/>.</summary>
            Leap,
            /// <summary>Pousa em <see cref="Beat.Target"/> o que tem entre as mãos ou pendurado na direita.</summary>
            Put,
            /// <summary>O corpo começa a tremer e piora durante <see cref="Beat.Seconds"/>; não para sozinho.</summary>
            Tremble,
            /// <summary>Grita por <see cref="Beat.Seconds"/>: cabeça para trás, braços abertos e câmera sacudida.</summary>
            Scream,
            /// <summary>Vira uma silhueta preta até o fim da cena.</summary>
            Shroud,
            /// <summary>Ergue a mão direita durante <see cref="Beat.Seconds"/> e então a desce de um golpe.</summary>
            Stab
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
            [Tooltip("Com Stays: volta à rotina na mesma hora, em vez de esperar o jogador.")]
            public bool Leaves;
            [Tooltip("Se o morador não estiver por perto, a cena toca sem ele e sem as falas dele.")]
            public bool Optional;
            [Tooltip("Vai a bordo do objeto de cena com este número (1 é o primeiro) e anda com ele. A posição passa a ser relativa ao objeto. 0: em terra.")]
            [Min(0)] public int Aboard;
        }

        public enum Hand
        {
            /// <summary>Esticado entre as duas mãos.</summary>
            Both,
            /// <summary>Aberto na mão esquerda, na altura do peito.</summary>
            Left,
            /// <summary>Na mão direita; só aparece quando ela o arranca (<see cref="Move.Tear"/>).</summary>
            Right,
            /// <summary>Pendurado na mão direita, com o braço solto.</summary>
            Side,
            /// <summary>Um par: o primeiro é o remo esquerdo, o segundo o direito. Mexem com <see cref="Move.Row"/>.</summary>
            Oar,
            /// <summary>Mostrado entre as duas mãos, à frente do peito.</summary>
            Show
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
            public Hand Hand;
            [Tooltip("Inclinação do objeto numa das mãos.")]
            [Range(-180f, 180f)] public float Pitch;
            [Tooltip("Soma o giro ao do próprio prefab, para modelos importados deitados.")]
            public bool KeepRotation;
        }

        /// <summary>Leva um objeto de cena de um ponto a outro, como um barco (spec 237).</summary>
        [Serializable]
        public struct Glide
        {
            [Tooltip("Número do objeto de cena; 1 é o primeiro.")]
            [Min(1)] public int Prop;
            [Min(0f)] public float Start, Seconds;
            [Tooltip("Relativos à âncora.")]
            public Vector3 From, To;
            [Range(-360f, 360f)] public float YawFrom, YawTo;
        }

        /// <summary>O que a cena escreve no caderno, vista ou pulada (spec 237).</summary>
        [Serializable]
        public struct Record
        {
            public string Id, Source, Location;
            [TextArea] public string Text;
            [Tooltip("Depoimento, em vez de fato observado.")]
            public bool Testimony;
            [Tooltip("Próximo passo. Vazio não deixa nenhum.")]
            [TextArea] public string Lead;
        }

        /// <summary>Efeito sonoro da biblioteca de áudio num instante da cena.</summary>
        [Serializable]
        public struct Sound
        {
            public string Key;
            [Min(0f)] public float Start;
            [Range(0f, 1f)] public float Volume;
        }

        /// <summary>O que a cena deixa no mundo. Aparece no fim dela ou quando o fato acontece sem câmera (spec 231).</summary>
        [Serializable]
        public struct Trace
        {
            public ReadableClue Prefab;
            [Tooltip("Relativa à âncora.")]
            public Vector3 Position;
            [Range(-360f, 360f)] public float Yaw;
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
            [Tooltip("Prédio que também vale, além do lugar ao ar livre. Vazio ignora.")]
            public string AlsoInside;
            [Tooltip("Janela de horário. Iguais ignoram; pode atravessar a meia-noite.")]
            [Range(0f, 24f)] public float FromHour, ToHour;
            [Tooltip("Id da cena que precisa ter tocado antes.")]
            public string After;
            [Tooltip("Id da cena ou do marco que dispensa a hora inicial da janela, no mesmo dia. Vazio ignora.")]
            public string EarlyAfter;
            [Tooltip("Se a janela de horário acabar sem o jogador no lugar, o fato acontece sem câmera e deixa o rastro.")]
            public bool HappensUnseen;
            [Tooltip("Outros marcos que precisam valer, como hoje_2 ou cura_1 (spec 237).")]
            public string[] Also;
            [Tooltip("Marco que impede a cena. Vazio ignora.")]
            public string Unless;

            private bool HasHours => !Mathf.Approximately(FromHour, ToHour);

            public bool IsSet => Radius > 0f || HasHours || !string.IsNullOrEmpty(Place) || !string.IsNullOrEmpty(After) ||
                Also != null && Also.Length > 0;

            /// <param name="building">Prédio onde o jogador está; nulo ao ar livre.</param>
            public bool Met(Vector3 player, string building, float hour, HashSet<string> played)
            {
                if (!IsSet || !Due(hour, played)) return false;
                if (!string.IsNullOrEmpty(Place) && Place != building) return false;
                if (Radius <= 0f || building != null && building == AlsoInside) return true;
                Vector3 offset = player - Center;
                if (string.IsNullOrEmpty(Place) && building != null || Mathf.Abs(offset.y) > HeightReach) return false;
                return offset.x * offset.x + offset.z * offset.z <= Radius * Radius;
            }

            /// <summary>Valem a cena anterior e o horário, sem olhar o lugar.</summary>
            public bool Due(float hour, HashSet<string> played) =>
                (string.IsNullOrEmpty(After) || played.Contains(After)) &&
                (string.IsNullOrEmpty(Unless) || !played.Contains(Unless)) &&
                (Also == null || Array.TrueForAll(Also, played.Contains)) &&
                (!HasHours || Early(hour, played) ||
                    (FromHour < ToHour ? hour >= FromHour && hour < ToHour : hour >= FromHour || hour < ToHour));

            private bool Early(float hour, HashSet<string> played) =>
                !string.IsNullOrEmpty(EarlyAfter) && FromHour < ToHour && hour >= CoastalDayNight.DayStart && hour < ToHour &&
                played.Contains(EarlyAfter);

            /// <summary>
            /// A janela abriu e acabou de se fechar sem a cena. <paramref name="open"/> guarda se ela esteve aberta: quem só
            /// cumpre a cena anterior depois do horário espera a janela do dia seguinte.
            /// </summary>
            public bool Lapsed(float hour, HashSet<string> played, ref bool open)
            {
                if (!HappensUnseen || !HasHours) return false;
                bool due = Due(hour, played), lapsed = open && !due;
                open = due;
                return lapsed;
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
            [Tooltip("Clip: começa em LoopFrom, em segundos do clipe. Em laço, repete dali até LoopTo; iguais usam o clipe inteiro.")]
            [Min(0f)] public float LoopFrom, LoopTo;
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
            [NonSerialized] internal string Introduces;
            [TextArea] public string Text;
            [Min(0f)] public float Start;
            [Min(.5f)] public float Seconds;
            [Tooltip("Cartela no centro da tela, em vez de legenda. {alvo} vira o nome de quem a cena recebe.")]
            public bool Card;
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
        [Tooltip("Some com quem tem rotina e está a esta distância da âncora, para ninguém atravessar o plano. 0 não esconde.")]
        [SerializeField, Min(0f)] private float clearRadius;
        [SerializeField] private Trace trace;
        [SerializeField] private Sound[] sounds = Array.Empty<Sound>();
        [SerializeField] private Shot[] shots = Array.Empty<Shot>();
        [SerializeField] private Actor[] actors = Array.Empty<Actor>();
        [SerializeField] private Prop[] props = Array.Empty<Prop>();
        [SerializeField] private Beat[] beats = Array.Empty<Beat>();
        [SerializeField] private Line[] lines = Array.Empty<Line>();
        [SerializeField] private Glide[] glides = Array.Empty<Glide>();
        [SerializeField] private Record record;
        [Tooltip("Acontece no mundo, sem câmera e sem tirar o controle do jogador.")]
        [SerializeField] private bool live;
        [Tooltip("Hora mostrada durante a cena. Negativa mantém a do relógio.")]
        [SerializeField, Range(-1f, 24f)] private float showHour = -1f;

        public string Id => id;
        public float Duration => duration;
        public Trigger Start => trigger;
        public Vector3 Anchor => anchor;
        public string Objective => objective;
        public float ClearRadius => clearRadius;
        public Trace Left => trace;
        public Sound[] Sounds => sounds;
        public Shot[] Shots => shots;
        public Actor[] Actors => actors;
        public Prop[] Props => props;
        public Beat[] Beats => beats;
        public Line[] Lines => lines;
        public Glide[] Glides => glides;
        public Record Notes => record;
        public bool Live => live;
        public float ShowHour => showHour;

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

        public void ConfigureTrace(Trace left, Sound[] effects, float clear = 0f)
        {
            clearRadius = clear;
            trace = left;
            sounds = effects;
        }

        public void ConfigureWorld(Glide[] paths, Record notes, bool withoutCamera, float hourShown)
        {
            glides = paths;
            record = notes;
            live = withoutCamera;
            showHour = hourShown;
        }

        private void OnValidate()
        {
            if (shots.Length > 0) shots[0].Start = 0f;
            Array.Sort(beats, (a, b) => a.Start.CompareTo(b.Start));
            Array.Sort(sounds, (a, b) => a.Start.CompareTo(b.Start));
        }
    }
}
