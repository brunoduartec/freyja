using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Freyja.Environment;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M05 · O cerco na calha: o lagarto corre por cinco trechos e foge de quem chega. Cada tampa fechada encurta o
    /// caminho dele. Se a boca de baixo ficar do lado dele, ele sai por ela e tudo recomeça.
    /// </summary>
    internal sealed class GutterMission : CampaignMission
    {
        private const string Lead = "M05_Calha";
        private const int Cells = 5;
        private const float Threat = 2.35f, Nerve = 1f, Trot = 3.2f, Dash = 5.6f;

        private static readonly Vector3[] Line = { At(411.5f, 12.8f), At(413.6f, 12.8f), At(415.7f, 12.8f), At(415.7f, 10.7f), At(415.7f, 8.6f), At(415.7f, 6.6f) };
        private static Vector3 At(float x, float z) => new Vector3(x, 10.3f, z);

        private readonly bool[] shut = new bool[Cells];
        private readonly Transform[] lids = new Transform[Cells];
        private readonly Vector3[] seats = new Vector3[Cells];
        private readonly Quaternion[] flat = new Quaternion[Cells];
        private GameObject alert;
        private int cell, target;
        private float cornered, wander;
        private bool active, moving, nina, met, before;

        private LizardKeeper Keeper => Scenes.Lizard;
        private LizardPatrol Animal => Keeper.Animal;
        private bool Wanted => Campaign.Day == 2 && !Keeper.Held && !Campaign.CuredToday && Clock.Hour >= CoastalDayNight.DayStart && Clock.Hour < CoastalDayNight.DayEnd;
        // A última tampa é a boca de baixo.
        private int Mouth => Cells - 1;
        private int Low { get { int i = cell; while (i > 0 && !shut[i - 1]) i--; return i; } }
        private int High { get { int i = cell; while (i < Cells - 1 && !shut[i]) i++; return i; } }
        internal bool Trapped => active && !moving && Low == High && (cell < Mouth || shut[Mouth]);
        private int Closed => Array.FindAll(shut, lid => lid).Length;
        internal bool WithNina => nina;
        // A dupla interroga gente junto do poço. Com Nilo na calha, ela desce; com o cerco começado, não o vê.
        internal override QuietZone? Quiet => !active || !Near(Line[2], 14f) ? (QuietZone?)null : new QuietZone(Line[2], 12f, nina || Closed > 0);

        internal override MissionMeter? Meter => !active || !Near(Line[2], 9f) ? (MissionMeter?)null
            : new MissionMeter("Item_Tampa", Trapped ? "Cercado! Pegue o lagarto" : cornered > .05f ? "Feche a tampa atrás dele!" : $"Tampas fechadas: {Closed}",
                share: 1f - (High - Low) / (float)(Cells - 1));

        protected override void Prepare()
        {
            for (int i = 0; i < Line.Length - 1; i++) Channel(Line[i], Line[i + 1]);
            for (int i = 0; i < Cells; i++)
            {
                int index = i;
                Vector3 way = Line[i + 1] - Line[i];
                seats[i] = Ground(Line[i] + way * (i == Mouth ? .85f : .5f));
                lids[i] = Put("Tampa", seats[i], Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg).transform;
                flat[i] = Quaternion.LookRotation(Ground(seats[i] + way * .15f) - Ground(seats[i] - way * .15f));
                Lay(i, 0f);
                Spot(seats[i], 1.5f, () => !active || Trapped && !shut[index] ? null : shut[index] ? index == Mouth && nina ? null : "Abrir a tampa" : "Fechar a tampa",
                    () => Toggle(index), reaching: true).Thing = () => lids[index];
            }
            alert = Put("Marcador", Line[0], 0f, null, .8f);
            Glow(alert);
            alert.SetActive(false);
            Talk("Nina Marçal", "Me ajuda a cercar o lagarto na calha?",
                "Agora! Eu fecho a boca de baixo com a mão. Você fecha as outras tampas, uma de cada vez. Uma! De cada! Vez! Se ele voltar, eu aviso.",
                when: () => active && !nina, then: () =>
                {
                    nina = true;
                    if (!shut[Mouth]) StartCoroutine(Move(Mouth, true));
                    Dialogue.Tell("Nina fechou a boca de baixo.");
                });
        }

        private int NextLid => Enumerable.Range(0, Cells).OrderBy(i => shut[i]).ThenBy(i => (seats[i] - Player.position).sqrMagnitude).First();

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null : CompanionHints.Make("M05-calha",
            CompanionHints.Says("Breno", "Vai por baixo e fecha as tampas atrás dele. Senão ele sai pela boca. Eu sairia."),
            CompanionHints.Says("Lara", "A Nina conhece essa calha e segura a boca de baixo. Vai te dar ordem. Aceita."),
            CompanionHints.Says("Breno", "Os dois param no poço para perguntar. Espera eles descerem.")).Toward(() => seats[NextLid] + Vector3.up * .3f);

        // As tampas

        // Aberta, a tampa fica em pé ao lado da calha.
        private void Lay(int index, float closed)
        {
            Vector3 aside = flat[index] * Vector3.right;
            lids[index].SetPositionAndRotation(seats[index] + Vector3.up * Mathf.Lerp(.30f, .2f, closed) + aside * Mathf.Lerp(.62f, 0f, closed),
                Quaternion.AngleAxis(Mathf.Lerp(-78f, 0f, closed), flat[index] * Vector3.forward) * flat[index]);
        }

        private IEnumerator Move(int index, bool close)
        {
            shut[index] = close;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 6f)
            {
                Lay(index, close ? t : 1f - t);
                yield return null;
            }
            Lay(index, close ? 1f : 0f);
            MissionBoard.Sound(close ? "Pedra_Encaixe" : "Madeira", .7f);
            if (close) MissionBurst.Dust(seats[index] + Vector3.up * .2f, 7);
        }

        private void Toggle(int index)
        {
            if (moving && (index == Mathf.Min(cell, target) || index == Mathf.Max(cell, target) - 1))
            {
                Dialogue.Tell("Ele está passando bem aqui.");
                return;
            }
            StartCoroutine(Move(index, !shut[index]));
            cornered = 0f;
            if (!shut[index] || !Trapped) return;
            MissionBoard.Sound("Etapa");
            Dialogue.Tell("Sem saída. Agora ele se deixa pegar.");
        }

        // O lagarto

        private void Update()
        {
            if (Board.Paused || Scenes.IsPlaying || Animal == null) return;
            if (Wanted != active)
            {
                if (active) Stop();
                else Begin();
            }
            if (!active) return;
            if (!met && Near(Line[2], 8f))
            {
                met = true;
                Dialogue.Tell(before ? "Ele voltou à calha. Uma tampa ficou fechada." : "O lagarto corre pela calha e foge de quem chega perto.");
                Dialogue.SetLead(Lead, "Cercar o lagarto na calha perto do poço: fechar as tampas da boca para dentro, até sobrar um trecho.");
            }
            alert.SetActive(Trapped || cornered > .05f);
            if (alert.activeSelf)
                alert.transform.SetPositionAndRotation(Animal.transform.position + Vector3.up * (.55f + .06f * Mathf.Sin(Time.time * 12f)), Quaternion.Euler(0f, Time.time * 180f, 0f));
            if (moving)
            {
                if (!Animal.Arrived) return;
                moving = false;
                if (target >= Cells)
                {
                    Escape();
                    return;
                }
                cell = target;
                wander = Time.time + UnityEngine.Random.Range(1.8f, 3.6f);
            }
            if (Trapped)
            {
                Animal.Gaze(Player.position - Animal.transform.position);
                return;
            }
            Animal.Lead(Seat(cell), Trot);
            if (!Near(Animal.transform.position, Threat))
            {
                cornered = 0f;
                if (Time.time > wander) Run(UnityEngine.Random.value < .5f ? cell - 1 : cell + 1, Trot, false);
                return;
            }
            // Foge para o trecho mais longe de quem chega; sem para onde ir, junta coragem e passa correndo.
            float here = Flat(Player.position, Line[cell]);
            int away = -1;
            foreach (int next in new[] { cell - 1, cell + 1 })
                if (Open(next) && Flat(Player.position, Line[next]) > here + .3f) away = next;
            if (away >= 0)
            {
                Run(away, Dash, true);
                return;
            }
            cornered += Time.deltaTime;
            Animal.Gaze(Player.position - Animal.transform.position);
            if (cornered < Nerve) return;
            Run(cell == Low ? cell + 1 : cell - 1, Dash, true);
        }

        private Vector3 Seat(int index) => Ground(Line[Mathf.Min(index, Line.Length - 1)]) + Vector3.up * .06f;

        // Dá para passar da casa atual à vizinha.
        private bool Open(int next) => next >= 0 && (next > cell ? !shut[cell] : !shut[next]) && (next < Cells || Near(Animal.transform.position, Threat));

        private void Run(int next, float speed, bool scared)
        {
            wander = Time.time + UnityEngine.Random.Range(1.8f, 3.6f);
            if (!Open(next) || next >= Cells && !scared) return;
            cornered = 0f;
            target = next;
            moving = true;
            Animal.Lead(Seat(next), speed);
            if (scared) MissionBoard.Sound("Lagarto_Fuga", .45f);
        }

        // Saiu pela boca de baixo: volta ao começo e as tampas soltam.
        private void Escape()
        {
            Dialogue.Tell("Saiu pela boca de baixo e deu a volta. As tampas soltaram.");
            MissionBoard.Sound("Negar", .5f);
            MissionBurst.Dust(Animal.transform.position, 10);
            for (int i = 0; i < Cells; i++)
                if (shut[i] && !(i == Mouth && nina)) StartCoroutine(Move(i, false));
            cell = 0;
            target = 0;
            moving = true;
            Animal.Lead(Seat(0), 7f);
        }

        private void Begin()
        {
            active = true;
            met = moving = false;
            cornered = 0f;
            cell = 0;
            wander = Time.time + 2f;
            for (int i = 0; i < Cells; i++)
            {
                shut[i] = i == Mouth && (nina || before);
                Lay(i, shut[i] ? 1f : 0f);
            }
            Keeper.Shy = () => !Trapped;
            Animal.LeadFrom(Seat(0));
        }

        private void Stop()
        {
            active = false;
            alert.SetActive(false);
            Dialogue.SetLead(Lead, null);
            if (Keeper.Held)
            {
                before = true;
                Board.Win("Lagarto cercado", "Ele subiu no seu ombro", Player.position + Vector3.up * .6f);
                return;
            }
            Keeper.Shy = null;
            Animal.Release();
        }

        // As tampas recomeçam: o lagarto volta ao alto da calha.
        internal override void Capture(SavedPage page)
        {
            page.Write("nina", nina);
            page.Write("antes", before);
        }

        internal override void Restore(SavedPage page)
        {
            nina = page.Is("nina");
            before = page.Is("antes");
        }

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("M05: lagarto cercado", () =>
                {
                    if (!active) return;
                    for (int i = 0; i < Cells; i++) if (!shut[i]) StartCoroutine(Move(i, true));
                });
            }
        }
    }
}
