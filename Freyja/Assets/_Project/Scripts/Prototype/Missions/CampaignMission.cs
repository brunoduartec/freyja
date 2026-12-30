using System;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>Uma missão da campanha (spec 243). Guarda só o estado da partida: reiniciar a cena zera tudo.</summary>
    public abstract class CampaignMission : MonoBehaviour
    {
        internal MissionBoard Board { get; private set; }
        internal CinematicDirector Scenes => Board.Scenes;
        internal IslandInterfacePanels Panels => Board.Panels;
        internal CoastalDayNight Clock => Board.Clock;
        internal IslandDialogue Dialogue => Board.Panels.Dialogue;
        internal Transform Player => Board.Panels.Player;
        internal CampaignDirector Campaign => Board.Scenes.Campaign;

        /// <summary>Desafio em andamento: cenas e pôr do sol esperam.</summary>
        internal virtual bool Running => false;
        /// <summary>Contador do desafio, ou nulo.</summary>
        internal virtual MissionMeter? Meter => null;
        /// <summary>Onde a ronda não passa enquanto dura um desafio desta missão, ou nulo (spec 249).</summary>
        internal virtual QuietZone? Quiet => null;
        /// <summary>Dicas de Lara e Breno para um próximo passo desta missão, pelo id dele.</summary>
        internal virtual CompanionHints.Hint HintFor(string lead) => null;
        /// <summary>Atalhos do painel F3: nome e o que cada um prepara.</summary>
        internal virtual IEnumerable<(string Name, Action Go)> Rehearsals { get { yield break; } }

        /// <summary>A missão ainda segura esta cena: ela só toca depois do desafio.</summary>
        internal virtual bool Holds(string scene) => false;

        internal void Join(MissionBoard board)
        {
            Board = board;
            Prepare();
        }

        protected abstract void Prepare();

        /// <summary>O que esta missão guarda da partida (spec 245). Os próximos passos e os registros já vão com o caderno.</summary>
        internal virtual void Capture(SavedPage page) { }

        /// <summary>Deixa a missão como estava, sem som, faixa nem aviso. O que estava em movimento volta ao repouso.</summary>
        internal virtual void Restore(SavedPage page) { }

        internal MissionSpot Spot(Func<Vector3> place, float range, Func<string> label, Action act, bool reaching = false) =>
            Board.Add(new MissionSpot(place, range, label, act) { Reaching = reaching });

        internal MissionSpot Spot(Vector3 place, float range, Func<string> label, Action act, bool reaching = false) =>
            Spot(() => place, range, label, act, reaching);

        internal void Talk(string resident, string question, string answer, string record = null, Func<bool> when = null,
            Action then = null, Action instead = null, bool observation = false, string plain = null) =>
            Dialogue.AddTalk(new MissionTalk(resident, question, answer)
            {
                Record = record, When = when, Then = then, Do = instead, Observation = observation, Plain = plain
            });

        /// <summary>Copia um modelo de Resources/Missions para o mundo.</summary>
        internal static GameObject Put(string model, Vector3 place, float turn = 0f, Transform parent = null, float scale = 1f)
        {
            var source = Resources.Load<GameObject>("Missions/" + model);
            if (source == null)
            {
                Debug.LogError("Falta o modelo Missions/" + model);
                return new GameObject(model);
            }
            GameObject made = Instantiate(source, place, Quaternion.Euler(0f, turn, 0f) * source.transform.rotation, parent);
            made.transform.localScale = source.transform.localScale * scale;
            made.name = model;
            Material paint = Resources.Load<Material>("Missions/Missoes243");
            foreach (Renderer part in made.GetComponentsInChildren<Renderer>()) part.sharedMaterial = paint;
            return made;
        }

        /// <summary>Calha de pedra de um ponto a outro; cada pedaço acompanha a queda do chão.</summary>
        internal static void Channel(Vector3 start, Vector3 end)
        {
            Vector3 way = end - start;
            int pieces = Mathf.Max(1, Mathf.RoundToInt(way.magnitude));
            for (int k = 0; k < pieces; k++)
            {
                Vector3 from = Ground(start + way * ((float)k / pieces)), to = Ground(start + way * ((k + 1f) / pieces));
                Transform piece = Put("Canal", (from + to) * .5f + Vector3.up * .03f).transform;
                piece.rotation = Quaternion.LookRotation(to - from);
                piece.localScale = Vector3.Scale(piece.localScale, new Vector3(1f, 1f, (to - from).magnitude * 1.03f));
            }
        }

        /// <summary>Um objeto do mundo que vai para a bolsa.</summary>
        /// <param name="sound">Som de pegar, pelo material.</param>
        internal GameObject Item(string id, string name, string action, Vector3 place, float turn, string notice, string sound = "Bolsa",
            Func<bool> when = null, Action after = null, float range = 1.8f, float scale = 1f)
        {
            GameObject thing = Put(id, place, turn, null, scale);
            Board.Track(id, thing);
            MissionItem call = thing.AddComponent<MissionItem>();
            call.Player = Player;
            call.Ready = when;
            MissionSpot spot = Spot(() => thing.transform.position, range, () => thing.activeInHierarchy && (when == null || when()) ? action : null, () =>
            {
                thing.SetActive(false);
                MissionBoard.Sound(sound);
                MissionBurst.Sparks(thing.transform.position, 8);
                Dialogue.Give(id, name, notice);
                after?.Invoke();
            }, reaching: true);
            spot.Once = true;
            spot.Thing = () => thing.transform;
            return thing;
        }

        /// <summary>Um item que alguém guarda em casa. Quem mora ali também o entrega em conversa; o que vier primeiro vale.</summary>
        internal GameObject Kept(string id, string name, string action, Vector3 place, float turn, string notice, Func<bool> when, Func<bool> gone,
            Action after)
        {
            GameObject thing = Item(id, name, action, place, turn, notice, "Bolsa", () => !Dialogue.Has(id) && when() && BuildingReveal.Shares(Player.position, place), after, 2.4f);
            thing.GetComponent<MissionItem>().Gone = () => Dialogue.Has(id) || gone();
            return thing;
        }

        /// <summary>Faz o objeto brilhar com as próprias cores: chama, seta, marcador.</summary>
        internal static void Glow(GameObject thing)
        {
            Material bright = Resources.Load<Material>("Missions/Missoes243_Brilho");
            foreach (Renderer part in thing.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterial = bright;
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private static readonly RaycastHit[] hits = new RaycastHit[16];

        /// <summary>O chão sob um ponto: o terreno ou o piso mais alto até <paramref name="above"/> dele, sem contar gente.</summary>
        internal static Vector3 Ground(Vector3 place, float above = 1.5f)
        {
            int count = Physics.RaycastNonAlloc(place + Vector3.up * above, Vector3.down, hits, above + 6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
                if (hits[i].point.y > best && hits[i].collider.GetComponentInParent<Animator>() == null &&
                    hits[i].collider.GetComponentInParent<CharacterController>() == null) best = hits[i].point.y;
            return float.IsNegativeInfinity(best) ? place : new Vector3(place.x, best, place.z);
        }

        internal static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>Nilo está perto deste lugar, no mesmo piso.</summary>
        internal bool Near(Vector3 place, float distance) => Mathf.Abs(Player.position.y - place.y) < 2.5f && Flat(Player.position, place) <= distance;
    }
}
