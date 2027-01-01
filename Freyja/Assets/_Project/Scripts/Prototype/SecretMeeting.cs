using System;
using System.Collections.Generic;
using Freyja.Audio;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    /// <summary>
    /// A morte às escondidas (spec 258): às 16h30 o possuído chama a vítima para trás de uma casa, e ao pôr do sol a mata ali.
    /// Quem seguiu os dois vê o rosto; quem não seguiu acha a faca. Criado pelo <see cref="CampaignDirector"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SecretMeeting : MonoBehaviour
    {
        internal const float CallHour = 16.5f, VictimHour = 16.8f, LateHour = 17.4f;
        internal const float SightDistance = 16f;
        private const string HiddenScene = "M02_Faca", SeenScene = "M02_FacaVista", KnifeTitle = "Faca de cozinha";
        private const float CheckSeconds = .2f, KillerSpeed = 1.7f, VictimSpeed = 1.5f, Arrival = .5f, StuckSeconds = 4f, SearchSeconds = 8f;
        private const float Earshot = 6f, NoticeDistance = 20f;

        private sealed class Walker
        {
            public NpcActivityController Routine;
            public IslandWaypointWalker Legs;
            public NpcAnimationDriver Motion;
            public bool Held;
            public float Stuck;
        }

        private CinematicDirector scenes;
        private CampaignDirector campaign;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private Walker killer, prey;
        private string preyName;
        private (Vector3 Spot, string House)? corner;
        private int day, witnessed;
        private float nextCheck, searchAt;
        private bool open, told, pointed;
        // Onde cada faca ficou, para a partida retomada.
        private readonly Dictionary<int, Vector3> knives = new();
        private readonly Dictionary<int, string> houses = new();

        internal void Init(CinematicDirector director, CampaignDirector owner, IslandInterfacePanels panel, CoastalDayNight time)
        {
            scenes = director;
            campaign = owner;
            panels = panel;
            clock = time;
            // As conversas ainda não nasceram neste quadro.
            StartCoroutine(Listen());
        }

        private System.Collections.IEnumerator Listen()
        {
            while (panels.Dialogue == null || panels.Dialogue.ResidentModel(Campaign.Possessed(1)) == null) yield return null;
            foreach (string name in Campaign.Victims)
                panels.Dialogue.AddMood(name, () => open && name == preyName && prey.Held ? "Me chamaram ali atrás. Já volto." : null);
            foreach (string name in Campaign.Killers)
                panels.Dialogue.AddMood(name, () => open && name == Campaign.Possessed(day) && killer.Held ? "Agora não. Depois. Depois." : null);
        }

        /// <summary>Hora da isca: do meio da tarde ao pôr do sol, sem cura.</summary>
        internal static bool Calls(float hour, bool cured) => !cured && hour >= CallHour && hour < CoastalDayNight.DayEnd;

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            if (panels == null || panels.Dialogue == null || panels.Player == null) return;
            if (campaign.Day > Campaign.LastDay || scenes.AtNight || !Calls(clock.Hour, campaign.CuredToday))
            {
                // O sol acabou de se pôr: o que Nilo vê agora vale para a cena, que ainda pode esperar a vez.
                Testify();
                if (open) Close();
                return;
            }
            if (scenes.Staged) return;
            if (!open && !Open()) return;
            Lead(killer, KillerPlace, KillerSpeed);
            if (clock.Hour >= VictimHour) Lead(prey, corner.Value.Spot, VictimSpeed);
            Notice();
        }

        private bool Open()
        {
            // Procurar um canto é caro: sem achar, tenta de novo de onde os dois estiverem daqui a pouco.
            if (Time.unscaledTime < searchAt) return false;
            searchAt = Time.unscaledTime + SearchSeconds;
            string hunted = campaign.Hunted;
            killer = Find(Campaign.Possessed(campaign.Day));
            prey = Find(hunted);
            if (killer == null || prey == null) return false;
            day = campaign.Day;
            preyName = hunted;
            Choose();
            told = pointed = false;
            return open = corner != null;
        }

        private void Choose()
        {
            corner = null;
            if (killer != null && prey != null)
                corner = SceneStage.Behind(HiddenScene, SeenScene, prey.Routine.transform.position, killer.Routine.transform.position);
        }

        private Walker Find(string resident)
        {
            Animator model = resident != null ? panels.Dialogue.ResidentModel(resident) : null;
            NpcActivityController routine = model != null ? model.GetComponentInParent<NpcActivityController>() : null;
            return routine == null || !routine.TryGetComponent(out IslandWaypointWalker legs) ? null
                : new Walker { Routine = routine, Legs = legs, Motion = routine.GetComponent<NpcAnimationDriver>() };
        }

        // Espera a vítima encostado na casa, um passo ao lado do lugar dela.
        private Vector3 KillerPlace =>
            NavMesh.SamplePosition(corner.Value.Spot + Vector3.right * .9f, out NavMeshHit ground, .8f, NavMesh.AllAreas) ? ground.position : corner.Value.Spot;

        private void Lead(Walker who, Vector3 goal, float speed)
        {
            NpcActivityController routine = who.Routine;
            if (routine == null || !routine.isActiveAndEnabled) return;
            if (!who.Held)
            {
                // A chuva, uma cena ou a conversa ainda segura a rotina: a isca espera.
                if (!routine.IsReady || routine.Suspended || panels.Dialogue.Partner == routine.transform) return;
                who.Held = true;
                routine.Suspend("isca");
            }
            Vector3 here = routine.transform.position, left = goal - here;
            if (panels.Dialogue.Partner == routine.transform || left.x * left.x + left.z * left.z < Arrival * Arrival && Mathf.Abs(left.y) < 1f)
            {
                who.Legs.Halt();
                who.Stuck = 0f;
                return;
            }
            if (who.Motion != null && who.Motion.IsPerformingAction || routine.CurrentActivitySnapshot?.HasResidualOwnership == true) return;
            if (!who.Legs.Following) who.Legs.BeginFollowing(30);
            if (!who.Legs.Following) return;
            who.Stuck = who.Legs.Steer(goal, speed, true) && who.Legs.Velocity.sqrMagnitude > .09f ? 0f : who.Stuck + CheckSeconds;
            // Preso ou atrasado, e longe de Nilo: chega pelo atalho de quem ninguém vê.
            if ((who.Stuck >= StuckSeconds || clock.Hour >= LateHour) && Far(here) && Far(goal) && who.Legs.PlaceAt(goal, routine.transform.rotation))
                who.Stuck = 0f;
        }

        private bool Far(Vector3 place) => (place - panels.Player.position).sqrMagnitude > 30f * 30f;

        // A vítima avisa quem encontra, e Breno estranha o rumo dela.
        private void Notice()
        {
            if (!prey.Held || !scenes.Quiet) return;
            float away = (prey.Routine.transform.position - panels.Player.position).sqrMagnitude;
            string first = preyName.Split(' ')[0];
            if (!told && away <= Earshot * Earshot)
            {
                told = true;
                scenes.Voice.Say(first, "Me chamaram ali atrás. Já volto.");
            }
            else if (!told && !pointed && away <= NoticeDistance * NoticeDistance && scenes.Party != null &&
                scenes.Party.CanTalk(CompanionHints.Breno, panels.Player.position, CompanionVoice.EarshotDistance))
            {
                pointed = true;
                Walker who = prey;
                scenes.Voice.Say(CompanionHints.Breno, $"{first} foi pra trás de uma casa com pressa. Estranho.",
                    () => who.Routine != null ? who.Routine.transform.position : (Vector3?)null);
            }
        }

        private void Close()
        {
            open = false;
            Free(killer);
            Free(prey);
        }

        private static void Free(Walker who)
        {
            if (who == null || !who.Held) return;
            who.Held = false;
            who.Stuck = 0f;
            if (who.Routine == null) return;
            who.Legs.EndFollowing();
            if (who.Legs.IsWalking) who.Legs.Stop();
            who.Routine.EndSuspension();
        }

        private void OnDisable()
        {
            if (open) Close();
        }

        // O fim

        /// <summary>Nilo está perto e nada lhe tapa a vista dos dois.</summary>
        private bool Watching
        {
            get
            {
                if (!open || !killer.Held || !prey.Held) return false;
                Vector3 eye = panels.Player.position + Vector3.up * 1.5f, scene = corner.Value.Spot + Vector3.up * 1.4f;
                return Near(prey) && Near(killer) && (eye - scene).sqrMagnitude <= SightDistance * SightDistance &&
                    BuildingReveal.At(panels.Player.position) == null && !SceneStage.Blocked(eye, scene);
            }
        }

        /// <summary>Fixa se Nilo viu, antes de a partida ser gravada no pôr do sol: continuar dali mantém o que ele viu.</summary>
        internal void Testify()
        {
            if (clock.Hour >= CoastalDayNight.DayEnd && !campaign.CuredToday && Watching) witnessed = day;
        }

        private bool Near(Walker who) => (who.Routine.transform.position - corner.Value.Spot).sqrMagnitude < 9f;

        /// <summary>O ponto sem volta. A vila ouve um grito que ninguém reconhece; só Nilo pode saber de quem foi.</summary>
        /// <param name="next">O que vem depois, com ou sem câmera.</param>
        /// <param name="queue">Tenta a cena até ela caber.</param>
        internal void End(string fallen, Action next, Action<Func<bool>> queue)
        {
            int today = campaign.Day;
            bool seen = witnessed == today;
            if (open) Close();
            // Hora adiantada ou partida retomada: o canto ainda não foi escolhido.
            if (corner == null || day != today || preyName != fallen)
            {
                day = today;
                preyName = fallen;
                killer = Find(Campaign.Possessed(today));
                prey = Find(fallen);
                Choose();
            }
            Vector3 place = corner?.Spot ?? CinematicTake.Ground((prey != null ? prey.Routine.transform : panels.Player).position);
            string house = corner?.House;
            corner = null;
            string script = seen ? SeenScene : HiddenScene;
            SceneStage stage = house == null ? null : SceneStage.Find(script, place, fallen);
            // O plano de longe pede mais espaço: sem ele, vale o de perto, e o caderno diz quem era.
            if (stage == null && seen && house != null) stage = SceneStage.Find(script = HiddenScene, place, fallen);
            void Heard() => Write(today, fallen, seen, place, house);
            if (stage != null && panels.Dialogue.PossessedModel != null)
            {
                queue(() => scenes.Perform(script, Heard, stage, next));
                return;
            }
            // Sem lugar para a câmera, o grito se ouve do mesmo jeito.
            FreyjaAudio.Play("Grito", AudioBus.Effects, .8f);
            Heard();
            next();
        }

        private void Write(int today, string fallen, bool seen, Vector3 place, string house)
        {
            IslandDialogue talk = panels.Dialogue;
            string where = house != null ? "Atrás da " + house : IslandDialogue.PlaceNear(place), first = fallen.Split(' ')[0];
            scenes.MarkPlayed(Campaign.Scream(today));
            if (seen)
            {
                string who = Campaign.Possessed(today);
                scenes.MarkPlayed(Campaign.Saw(today));
                talk.Note("vi_" + today, false, who, where, $"Cheguei tarde. {who} estava atrás de {first}, com uma faca. Só eu vi.");
                return;
            }
            talk.Note(Campaign.Scream(today), false, "Uma voz ao pôr do sol", where,
                $"Um grito, com uma voz que ninguém reconheceu. Veio de: {where}. As portas se trancaram.");
            knives[today] = place;
            houses[today] = where;
            // Do Dia 3 a história vai direto para a mesa: Nilo acha a faca no caminho.
            if (today == Campaign.LastDay)
            {
                talk.Note(Campaign.Knife(today), false, KnifeTitle, where, KnifeMarks.Fact(Campaign.Possessed(today)));
                return;
            }
            Drop(today);
            talk.AddLead(Campaign.Scream(today), $"Ver o que ficou no lugar do grito. {where}.");
        }

        private void Drop(int of)
        {
            var thing = new GameObject("Faca do dia " + of);
            thing.transform.position = knives[of] + Vector3.up * .03f;
            if (Resources.Load<GameObject>("Faca_Cozinha") is { } model)
                Instantiate(model, thing.transform).transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(90f, 35f, 0f));
            string who = Campaign.Possessed(of);
            ReadableClue.Leave(thing, Campaign.Knife(of), KnifeTitle, KnifeMarks.Lines(who), houses[of], KnifeMarks.Fact(who)).Scene = Campaign.Scream(of);
        }

        // Guardar

        internal void Capture(SavedGame game, SavedPage page)
        {
            page.Write("viu", witnessed);
            foreach (var (of, place) in knives)
            {
                page.Write("faca" + of, true);
                page.Write("faca" + of + "x", place.x);
                page.Write("faca" + of + "y", place.y);
                page.Write("faca" + of + "z", place.z);
                game.Reasons.Add(new SavedGame.Said { Who = "faca" + of, Text = houses[of] });
            }
        }

        /// <summary>Chamar depois de o possuído do primeiro dia voltar a ser o da partida guardada.</summary>
        internal void Restore(SavedGame game, SavedPage page)
        {
            witnessed = page.Count("viu");
            for (int of = 1; of < Campaign.LastDay; of++)
            {
                if (!page.Is("faca" + of)) continue;
                knives[of] = new Vector3(page.Number("faca" + of + "x"), page.Number("faca" + of + "y"), page.Number("faca" + of + "z"));
                string key = "faca" + of;
                houses[of] = game.Reasons?.Find(said => said.Who == key).Text ?? IslandDialogue.PlaceNear(knives[of]);
                Drop(of);
            }
        }
    }

    /// <summary>De que cozinha a faca saiu: uma marca do ofício de cada um no cabo.</summary>
    internal static class KnifeMarks
    {
        private static readonly Dictionary<string, (string Mark, string Whose)> marks = new()
        {
            ["Artur Marçal"] = ("Cabo manchado da tinta azul do livro do porto.", "Só Artur escreve com aquela tinta."),
            ["Rosa Marçal"] = ("Cabo amarrado com linha de rede, num nó bem apertado.", "É o nó que Rosa dá nas redes."),
            ["Nuno Pires"] = ("Um número de casa riscado no cabo, com régua.", "É o número da casa de Nuno."),
            ["Rita Nogueira"] = ("Um preço a lápis no cabo. Alguém já o corrigiu.", "É a letra de Rita."),
            ["Luana Batista"] = ("Pó de giz nas ranhuras do cabo.", "É a faca com que Luana aponta o giz e corta a merenda."),
            ["Ivo Batista"] = ("Cabo de madeira nova, torneado à mão, com serragem.", "Ivo fez esse cabo. Há outros iguais na cozinha dele.")
        };

        internal static string[] Lines(string resident) => new[] { "Caída na terra, no lugar do grito.", marks[resident].Mark, marks[resident].Whose };

        internal static string Fact(string resident) =>
            $"Uma faca no lugar do grito. {marks[resident].Mark} {marks[resident].Whose} Ninguém aqui acreditaria em mim.";
    }
}
