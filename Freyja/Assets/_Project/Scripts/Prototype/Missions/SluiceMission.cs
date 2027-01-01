using System;
using System.Collections;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M07 · A água por baixo: três comportas presas por corrente dividem um fio de água. Girar uma mexe também na
    /// vizinha. Só um ramal aberto junta água que chegue ao canteiro, e o lagarto sai onde a terra molha.
    /// </summary>
    internal sealed class SluiceMission : CampaignMission
    {
        internal const string Crank = "Manivela";
        private const string Lead = "M07", Dry = "M07_Barro", Told = "M07_Terra", Tools = "M07_Escada";
        private const int Gates = 3;
        private const float MainZ = -14.2f, GateZ = -15.05f, EndZ = -17.4f, BedZ = -18.3f, High = 5.6f, Wide = .46f;

        private static readonly float[] Lanes = { 424.4f, 427f, 429.6f };
        private static readonly Vector3 Mouth = new Vector3(422.6f, High, MainZ), Clay = new Vector3(421.3f, High, -12.9f),
            Bench = new Vector3(376f, 2.83f, -41.0f), Steps = new Vector3(408.3f, 7f, 3.4f);

        private readonly bool[] open = new bool[Gates];
        private readonly float[] raised = new float[Gates], reach = new float[Gates], flow = new float[Gates], moist = new float[Gates];
        private readonly Transform[] leaves = new Transform[Gates], handles = new Transform[Gates];
        private readonly Transform[][] streams = new Transform[Gates][];
        private readonly Renderer[][] beds = new Renderer[Gates][];
        private readonly Transform[] foam = new Transform[Gates * 3];
        private readonly Queue<Vector3> route = new Queue<Vector3>();
        private MaterialPropertyBlock tint;
        private Transform[] main;
        private Transform prints;
        private bool active, turning, out_, solved, searched;
        /// <summary>A água voltou a correr até a horta.</summary>
        internal bool Watered => solved;
        private int at = -1;
        private float mainFlow, settled;

        private LizardKeeper Keeper => Scenes.Lizard;
        private LizardPatrol Animal => Keeper.Animal;
        private bool Today => Campaign.Day == 3;
        private bool Wanted => Today && !Keeper.Held && !Campaign.CuredToday && Clock.Hour >= CoastalDayNight.DayStart && Clock.Hour < CoastalDayNight.DayEnd;
        internal static int OpenGates(bool[] gates) => Array.FindAll(gates, gate => gate).Length;
        private int OpenCount => OpenGates(open);
        /// <summary>O canteiro molhado, ou −1.</summary>
        internal int Wet => OpenCount == 1 && reach[Array.IndexOf(open, true)] >= 1f ? Array.IndexOf(open, true) : -1;

        /// <summary>A corrente prende cada comporta à vizinha: girar uma mexe nas duas ou nas três.</summary>
        internal static bool Moves(int crank, int gate) => Mathf.Abs(crank - gate) <= 1;

        // A primeira comporta girada marca o começo: daí em diante, a horta fica livre.
        internal override QuietZone? Quiet => !active || !Near(new Vector3(Lanes[1], High, GateZ), 14f) ? (QuietZone?)null
            : new QuietZone(new Vector3(Lanes[1], High, GateZ), 12f, searched);

        internal override MissionMeter? Meter => !active || !Near(new Vector3(Lanes[1], High, GateZ), 7.5f) ? (MissionMeter?)null
            : new MissionMeter("Item_" + Crank, Wet >= 0 ? "A água chegou ao canteiro" : OpenCount == 0 ? "Ramais abertos: nenhum" : OpenCount == 1 ? "A água está chegando" : $"Água dividida em {OpenCount}",
                share: OpenCount == 0 ? 0f : 1f / OpenCount);

        protected override void Prepare()
        {
            tint = new MaterialPropertyBlock();
            Put("Bueiro", Ground(Mouth) + Vector3.left * .3f, -90f);
            Channel(Mouth, new Vector3(Lanes[2] + .35f, High, MainZ));
            main = Course("Água da calha", 8);
            for (int i = 0; i < Gates; i++)
            {
                int index = i;
                var top = new Vector3(Lanes[i], High, MainZ - .35f);
                var end = new Vector3(Lanes[i], High, EndZ);
                Channel(top, end);
                Vector3 gate = Ground(new Vector3(Lanes[i], High, GateZ));
                Put("Comporta_Quadro", gate);
                leaves[i] = Put("Comporta_Folha", gate).transform;
                handles[i] = Put(Crank, gate + new Vector3(.62f, .95f, 0f), 90f).transform;
                handles[i].gameObject.SetActive(false);
                streams[i] = Course("Água do ramal", 5);
                for (int k = 0; k < 3; k++) foam[i * 3 + k] = Strip("Espuma", MissionBurst.Foam);
                beds[i] = Put("Canteiro", Ground(new Vector3(Lanes[i], High, BedZ)), 0f, null, 1.15f).GetComponentsInChildren<Renderer>();
                Spot(gate, 1.7f, () => turning ? null : !Dialogue.Has(Crank) ? "Examinar a comporta" : open[index] ? "Baixar a comporta" : "Erguer a comporta",
                    () => Turn(index), reaching: true).Thing = () => leaves[index];
            }
            // A corrente passa por cima das três.
            for (int i = 0; i < Gates - 1; i++)
            {
                Vector3 from = Ground(new Vector3(Lanes[i], High, GateZ)) + Vector3.up * 1.12f, to = Ground(new Vector3(Lanes[i + 1], High, GateZ)) + Vector3.up * 1.12f;
                const int links = 9;
                for (int k = 0; k <= links; k++)
                {
                    float t = (float)k / links;
                    GameObject link = Put("Elo", Vector3.Lerp(from, to, t) + Vector3.down * (.9f * t * (1f - t)), k % 2 == 0 ? 90f : 0f);
                    link.transform.Rotate(0f, 0f, k % 2 == 0 ? 0f : 90f, Space.Self);
                }
            }
            // Os pedaços de barro juntos, para o contorno marcar o rastro inteiro.
            Transform trail = new GameObject("Barro claro").transform;
            for (int i = 0; i < 5; i++)
            {
                GameObject clay = Put("Terra_Clara", Ground(Vector3.Lerp(Clay, Mouth + new Vector3(.5f, 0f, .8f), i / 4f) + Vector3.right * (.18f * (i % 2 * 2 - 1))), 70f * i, trail, .8f);
                clay.transform.localScale = Vector3.Scale(clay.transform.localScale, new Vector3(1f, .45f, 1f));
            }
            // Fora do grupo do barro: o contorno de interação desenharia o retângulo de cada pata.
            GroundMarks.PawTrail("Patas no barro claro", Clay, Mouth + new Vector3(.5f, 0f, .8f), GroundMarks.ClayPaw, .12f,
                point => Ground(point));
            prints = Put("Terra_Clara", Mouth, 0f, null, .7f).transform;
            prints.gameObject.SetActive(false);
            Spot(Clay, 1.7f, () => Today && !Dialogue.HasEntry(Dry) ? "Examinar o barro claro" : null, ExamineClay, reaching: true).Thing = () => trail;
            Item(Crank, "Manivela", "Pegar a manivela", Bench, 35f, "Manivela de eixo quadrado. Serve em comporta e em registro.", "Metal", () => Campaign.Day >= 2, Follow, 1.9f);
            Transform kit = Put("Ferramentas", Ground(Steps), 40f).transform;
            Spot(Steps, 1.6f, () => Today && !Dialogue.HasEntry(Tools) ? "Examinar as ferramentas de Ivo" : null, () =>
            {
                Dialogue.Note(Tools, false, "Ferramentas de Ivo", "Escadaria", "A massa secou no balde e a pá ficou suja. Ivo lava a pá todo fim de tarde.");
                MissionBoard.Sound("Metal", .5f);
            }, reaching: true).Thing = () => kit;
            PrepareTalk();
            Lift(0f);
        }

        private void PrepareTalk()
        {
            Func<bool> unsure = () => Today && Dialogue.HasEntry(Dry) && !KnowsEarth;
            void Ask(string resident, string answer) => Talk(resident, "De onde vem este barro claro?", answer, Told, unsure, Follow);
            Ask("Duda Neves", "De baixo da cisterna. Meu avô guarda um pote disso. Sim, um pote de terra. Só aparece onde a água dela passa, turista.");
            Ask("Nina Marçal", "Da cisterna! Quer ver? Mexe na comporta e olha a cor da água que sai primeiro. Vai, mão livre, mexe!");
            Ask("Osvaldo Seixas", "Da cisterna. A calha cospe esse barro antes da água. Se tem barro, ainda tem fio de água embaixo. Shh. … Tem. Eu avisei.");
        }

        private bool KnowsEarth => Dialogue.HasEntry("M04_Terra") || Dialogue.HasEntry(Told) || Dialogue.Has("Terra_Clara");

        private void ExamineClay()
        {
            MissionBoard.Sound("Terra", .6f);
            Dialogue.Note(Dry, false, "Barro claro", "Horta das casas altas", "Os canteiros secaram e o lagarto não está no lugar de ontem. Um barro claro e miúdo sai da boca da calha, com rastro de patas.");
            Dialogue.Tell(KnowsEarth ? "Terra da cisterna. A água ainda passa por baixo daqui." : "Barro claro, úmido. Não é da horta. Alguém daqui deve conhecer.");
            Follow();
        }

        private void Follow()
        {
            if (!Today) return;
            string next = Campaign.CuredToday || Keeper.Held ? null
                : Wet >= 0 ? "O lagarto está no canteiro molhado."
                : searched && !Dialogue.Has(Crank) ? "As comportas pedem uma manivela. Procurar na bancada do Armazém do cais."
                : Dialogue.HasEntry(Dry) && !KnowsEarth && !searched ? "Perguntar de onde vem o barro claro: a Osvaldo, na cisterna, a Nina, na oficina perto da escadaria, ou a Duda."
                : Dialogue.HasEntry(Dry) || searched ? "Na horta das casas altas, juntar a água das comportas em um ramal só. O lagarto procura terra úmida." : null;
            Dialogue.SetLead(Lead, next);
        }

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null
            : searched && !Dialogue.Has(Crank) ? CompanionHints.Make("M07-manivela", CompanionHints.Says("Breno", "A bancada do Armazém do cais deve ter manivela. Tem de tudo lá, menos lanche."))
            // Com outro passo no caderno, Lara lê esse passo em vez de falar das comportas.
            : Wet >= 0 || !searched && !KnowsEarth ? null
            : CompanionHints.Make("M07-comportas", CompanionHints.Says("Lara", "Olha a corrente. Mexeu numa, a vizinha vai junto. Que nem fofoca."),
                CompanionHints.Says("Breno", "É pouca água. Se dividir, não chega em lugar nenhum. Que nem pão, Nilão."),
                CompanionHints.Says("Lara", "De manhã os dois esperam o barco no píer. A horta fica livre.")).Toward(() => leaves[1] != null ? leaves[1].position + Vector3.up * .5f : (Vector3?)null);

        // As comportas

        private void Turn(int crank)
        {
            if (!Dialogue.Has(Crank))
            {
                searched = true;
                MissionBoard.Sound("Metal", .5f);
                Dialogue.Tell("O eixo é quadrado. Sem manivela, não gira.");
                Follow();
                return;
            }
            StartCoroutine(Crankshaft(crank));
        }

        private IEnumerator Crankshaft(int crank)
        {
            turning = true;
            searched = true;
            handles[crank].gameObject.SetActive(true);
            Quaternion rest = handles[crank].rotation;
            var from = (float[])raised.Clone();
            for (int i = 0; i < Gates; i++) if (Moves(crank, i)) open[i] = !open[i];
            MissionBoard.Sound("Manivela");
            for (float t = 0f; t < 1f; t += Time.deltaTime / .9f)
            {
                handles[crank].rotation = Quaternion.AngleAxis(-540f * t, Vector3.right) * rest;
                for (int i = 0; i < Gates; i++) raised[i] = Mathf.Lerp(from[i], open[i] ? 1f : 0f, Mathf.SmoothStep(0f, 1f, t));
                Lift(Mathf.Sin(t * 40f) * .008f);
                yield return null;
            }
            for (int i = 0; i < Gates; i++) raised[i] = open[i] ? 1f : 0f;
            Lift(0f);
            handles[crank].rotation = rest;
            handles[crank].gameObject.SetActive(false);
            turning = false;
            settled = Time.time;
            for (int i = 0; i < Gates; i++)
                if (Moves(crank, i))
                {
                    Vector3 foot = leaves[i].position;
                    foot.y = Ground(new Vector3(Lanes[i], High, GateZ)).y + .2f;
                    if (open[i]) MissionBurst.Splash(foot, 9);
                    else MissionBurst.Dust(foot, 6);
                }
            MissionBoard.Sound(OpenCount > 0 ? "Agua_Correr" : "Pedra_Encaixe", .6f);
            Dialogue.Tell(OpenCount == 0 ? "Tudo fechado. A água para na boca da calha."
                : OpenCount == 1 ? "Toda a água em um ramal. Agora vai."
                : $"A água se divide em {(OpenCount == 2 ? "duas" : "três")} e some na terra antes do canteiro.");
            Follow();
        }

        private void Lift(float shake)
        {
            for (int i = 0; i < Gates; i++)
                leaves[i].position = Ground(new Vector3(Lanes[i], High, GateZ)) + Vector3.up * (.48f * raised[i] + shake);
        }

        // A água

        private static Transform Strip(string name, Material ink)
        {
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(strip.GetComponent<Collider>());
            strip.name = name;
            var paint = strip.GetComponent<Renderer>();
            paint.sharedMaterial = ink;
            paint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            strip.transform.localScale = Vector3.zero;
            return strip.transform;
        }

        // Estica a faixa de água de um ponto a outro, na altura da calha.
        private static void Pour(Transform strip, Vector3 from, Vector3 to, float width)
        {
            Vector3 way = to - from;
            if (way.sqrMagnitude < .0004f || width < .02f)
            {
                strip.localScale = Vector3.zero;
                return;
            }
            strip.SetPositionAndRotation((from + to) * .5f, Quaternion.LookRotation(way));
            strip.localScale = new Vector3(width, .03f, way.magnitude);
        }

        private static Transform[] Course(string name, int pieces) => Array.ConvertAll(new int[pieces], _ => Strip(name, MissionBurst.Wet));

        // O curso inteiro, em pedaços que descem com o chão; só a parte alcançada tem água.
        private static void PourAlong(Transform[] pieces, float x0, float z0, float x1, float z1, float share, float width)
        {
            for (int k = 0; k < pieces.Length; k++)
            {
                float from = (float)k / pieces.Length, to = Mathf.Min(share, (k + 1f) / pieces.Length);
                if (to <= from) pieces[k].localScale = Vector3.zero;
                else Pour(pieces[k], Over(Mathf.Lerp(x0, x1, from), Mathf.Lerp(z0, z1, from)), Over(Mathf.Lerp(x0, x1, to), Mathf.Lerp(z0, z1, to)), width);
            }
        }

        private static Vector3 Over(float x, float z) => Ground(new Vector3(x, High, z)) + Vector3.up * .13f;

        private void Flow()
        {
            int running = OpenCount;
            float last = running == 0 ? .12f : (Lanes[Array.LastIndexOf(open, true)] - Mouth.x) / (Lanes[2] - Mouth.x);
            mainFlow = Mathf.MoveTowards(mainFlow, last, Time.deltaTime * .8f);
            float quiver = 1f + .06f * Mathf.Sin(Time.time * 11f);
            PourAlong(main, Mouth.x, MainZ, Lanes[2], MainZ, mainFlow, Wide * quiver);
            for (int i = 0; i < Gates; i++)
            {
                // Dividida, a água para no meio do caminho.
                float goal = !open[i] ? 0f : running == 1 ? 1f : running == 2 ? .55f : .3f;
                reach[i] = Mathf.MoveTowards(reach[i], goal, Time.deltaTime * (goal > reach[i] ? .55f : .9f));
                flow[i] = Mathf.MoveTowards(flow[i], open[i] ? 1f / running : 0f, Time.deltaTime * 1.2f);
                PourAlong(streams[i], Lanes[i], MainZ - .2f, Lanes[i], EndZ - .25f, reach[i], Wide * Mathf.Lerp(.25f, 1f, flow[i]) * quiver);
                for (int k = 0; k < 3; k++)
                {
                    float t = Mathf.Repeat(Time.time * .7f + k / 3f + i * .17f, 1f);
                    float x = Lanes[i] + .1f * (k - 1), z = Mathf.Lerp(MainZ - .2f, EndZ - .25f, reach[i] * t);
                    Pour(foam[i * 3 + k], Over(x, z - .09f) + Vector3.up * .02f, Over(x, z + .09f) + Vector3.up * .02f, reach[i] > .1f ? .07f * Mathf.Sin(t * Mathf.PI) + .02f : 0f);
                }
                moist[i] = Mathf.MoveTowards(moist[i], Wet == i ? 1f : 0f, Time.deltaTime * .8f);
                tint.SetColor("_Color", Color.Lerp(new Color(.78f, .62f, .36f), Color.white, moist[i]));
                foreach (Renderer part in beds[i]) part.SetPropertyBlock(tint);
            }
        }

        // O lagarto

        private void Update()
        {
            if (Board.Paused || Scenes.IsPlaying || Animal == null) return;
            if (Near(new Vector3(Lanes[1], High, GateZ), 30f)) Flow();
            if (Wanted != active)
            {
                if (active) Leave();
                else Arrive();
            }
            if (!active) return;
            if (!searched && !Dialogue.HasEntry(Dry) && !Dialogue.HasLead(Lead) && Near(Clay, 6f))
                Dialogue.SetLead(Lead, "A horta das casas altas, a leste do salão, secou. Ver de onde vem o barro claro no chão.");
            int wet = Wet;
            if (wet >= 0 && at != wet) Come(wet);
            else if (wet < 0 && at >= 0 && !turning) Hide();
            if (!Animal.Arrived) return;
            if (route.Count > 0)
            {
                Animal.Lead(route.Dequeue(), 3.6f);
                return;
            }
            if (at < 0)
            {
                Show(false);
                return;
            }
            Animal.Gaze(Player.position - Animal.transform.position);
            if (out_) return;
            out_ = true;
            MissionBurst.Splash(Animal.transform.position + Vector3.up * .1f, 10);
            if (!solved) Board.Win("A água chegou", "O lagarto saiu para beber", Animal.transform.position);
            else Dialogue.Tell("O lagarto voltou para a terra molhada.");
            solved = true;
            Follow();
        }

        private void Show(bool visible)
        {
            if (Animal.Model == null) return;
            foreach (Renderer part in Animal.GetComponentsInChildren<Renderer>(true)) part.enabled = visible;
        }

        private Vector3 Seat(int lane) => Ground(new Vector3(Lanes[lane] + .1f, High, EndZ - .2f));

        private void Come(int lane)
        {
            Vector3 start = at < 0 ? Ground(Mouth) : Animal.transform.position;
            route.Clear();
            if (at < 0)
            {
                Animal.LeadFrom(start);
                route.Enqueue(Ground(new Vector3(Lanes[lane], High, MainZ)));
            }
            route.Enqueue(Seat(lane));
            at = lane;
            out_ = false;
            Show(true);
            MissionBoard.Sound("Lagarto_Alerta", .6f);
            prints.gameObject.SetActive(true);
            prints.position = Ground(new Vector3(Lanes[lane] - .75f, High, EndZ + .5f));
        }

        // Secou: volta para a boca da calha, onde ainda corre um fio.
        private void Hide()
        {
            route.Clear();
            route.Enqueue(Ground(new Vector3(Lanes[at], High, MainZ)));
            route.Enqueue(Ground(Mouth));
            Animal.Lead(route.Dequeue(), 4.2f);
            at = -1;
            out_ = false;
            Dialogue.Tell("Secou, e ele voltou para a boca da calha.");
            Follow();
        }

        private void Arrive()
        {
            active = true;
            out_ = false;
            at = -1;
            route.Clear();
            Keeper.Shy = () => !out_;
            Animal.LeadFrom(Ground(Mouth));
            Show(false);
        }

        private void Leave()
        {
            active = false;
            Show(true);
            prints.gameObject.SetActive(false);
            Follow();
            if (Keeper.Held) return;
            Keeper.Shy = null;
            Animal.Release();
        }

        internal override void Capture(SavedPage page)
        {
            for (int i = 0; i < Gates; i++) page.Write("comporta" + i, open[i]);
            page.Write("procurou", searched);
            page.Write("resolveu", solved);
        }

        /// <summary>A água volta a correr, e o lagarto sai quando ela chega.</summary>
        internal override void Restore(SavedPage page)
        {
            for (int i = 0; i < Gates; i++)
            {
                open[i] = page.Is("comporta" + i);
                raised[i] = open[i] ? 1f : 0f;
            }
            searched = page.Is("procurou");
            solved = page.Is("resolveu");
            Lift(0f);
        }

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("M07: manivela na bolsa", () =>
                {
                    if (!Dialogue.Has(Crank)) Dialogue.Give(Crank, "Manivela", "Manivela de eixo quadrado.");
                });
            }
        }
    }
}
