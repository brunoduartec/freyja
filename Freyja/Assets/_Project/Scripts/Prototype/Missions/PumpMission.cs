using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M06 · Um nome na manga: a ordem e o recibo saíram do mesmo maço; no fundo da mina, a bomba empurra a água do
    /// ramal de um trecho para o seguinte até o canal antigo aparecer.
    /// </summary>
    internal sealed class PumpMission : CampaignMission
    {
        internal const string Order = "Ordem", Matched = "M06_Furos", Canal = "M06_Canal", Joaquim = "M06_Joaquim";
        private const string Lead = "M06", Written = "M06_Ordem", SecondMouth = "M06_Boca", Accused = "M06_Acusacao",
            Corrected = "M06_Correcao", Dalva = "M06_Dalva", Offer = "M06_Oferta", Ivo = "M06_Ivo", OfferScene = "M06_DalvaSeOferece";
        private const int Parts = 3;
        private const float Floor = -29.5f, Bed = Floor - .3f, Deep = .27f, Half = 1.35f;

        /// <summary>Quantas medidas cabem em cada trecho e onde a água parava antigamente.</summary>
        internal static readonly int[] Room = { 2, 2, 3 }, Start = { 2, 1, 0 }, OldMarks = { 0, 0, 3 };
        private static readonly string[] Names = { "da entrada", "do meio", "do fundo" };
        private static readonly Vector3[] Route = { On(386f, -3.9f), On(390.3f, 0f), On(396.5f, 2.4f), On(400f, 4.6f) };
        private static readonly Vector3[] Valves = { On(385.4f, 5.3f), On(384.95f, 4.15f), On(384.5f, 3f) };
        private static readonly Vector3 Pump = On(387.5f, 3.5f), Boards = On(385.7f, -4.3f), Outlet = On(395.3f, 1.9f);
        private static Vector3 On(float x, float z) => new Vector3(x, Floor, z);

        private readonly int[] level = (int[])Start.Clone();
        private readonly float[] shown = new float[Parts];
        private readonly Transform[] water = new Transform[Parts], floats = new Transform[Parts], wheels = new Transform[Parts];
        private readonly Collider[] gates = new Collider[Parts];
        private GrutaDaMina mine;
        private Collider cave;
        private CaisPlayerController walker;
        private Transform barrier, handle, sealedMouth;
        private GameObject barrierSolid;
        private int open = -1;
        private bool busy, cleared, passing, solved, told;
        private float nextCheck;

        internal int[] Level => level;
        internal static bool Dry(int[] level) => level[0] == 0 && level[1] == 0;

        /// <summary>A bomba puxa de um trecho e joga no seguinte, até um secar ou o outro encher.</summary>
        internal static int Pour(int[] level, int from)
        {
            int to = (from + 1) % Parts, moved = Mathf.Min(level[from], Room[to] - level[to]);
            level[from] -= moved;
            level[to] += moved;
            return moved;
        }

        internal override MissionMeter? Meter => !Near(Pump, 5.5f) ? (MissionMeter?)null
            : new MissionMeter("Item_Registro_Roda", Dry(level) ? "Ramal seco" : $"Entrada {level[0]}/2 · Meio {level[1]}/2 · Fundo {level[2]}/3", share: level[2] / 3f);

        protected override void Prepare()
        {
            mine = FindFirstObjectByType<GrutaDaMina>();
            barrier = Board.Locate("Barreira_Ramal");
            Transform solid = Board.Locate("Bloqueio Barreira_Ramal");
            barrierSolid = solid != null ? solid.gameObject : null;
            LayBed();
            LayPump();
            Spot(Boards + Vector3.up * .5f, 2f, () => cleared ? null : level[0] > 0 ? "Examinar a barreira" : "Derrubar a barreira", Push, reaching: true).Thing = () => barrier;
            Spot(Outlet + Vector3.up * .3f, 2.2f, () => cleared && Dry(level) && !Dialogue.HasEntry(Canal) ? "Examinar o canal antigo" : null, FindCanal, reaching: true)
                .Thing = () => sealedMouth;
            Dialogue.Examinable(Order, ReadOrder);
            PrepareTalk();
        }

        // O ramal

        private void LayBed()
        {
            Hang(Put("Leito", new Vector3(390.3f, Bed, 0f)));
            Material lake = MissionBurst.Wet;
            if (mine.lago != null && mine.lago.agua != null)
            {
                // A água do lago é pintada antes das pedras; esta fica por cima do leito.
                lake = new Material(mine.lago.agua.sharedMaterial) { hideFlags = HideFlags.DontSave, renderQueue = 2460 };
                lake.SetColor("_Raso", new Color(.12f, .55f, .52f, .66f));
                lake.SetColor("_Meio", new Color(.06f, .40f, .46f, .78f));
            }
            Transform rock = Board.Locate("COL_Gruta_N2");
            cave = rock != null ? rock.GetComponent<Collider>() : null;
            walker = Player.GetComponent<CaisPlayerController>();
            for (int i = 0; i < Parts; i++)
            {
                Vector3 from = Route[i], to = Route[i + 1], way = (to - from).normalized, side = Vector3.Cross(Vector3.up, way);
                float length = (to - from).magnitude;
                Quaternion turn = Quaternion.LookRotation(way);
                Vector3 middle = (from + to) * .5f;
                Box("Fundo", new Vector3(middle.x, Bed - .1f, middle.z), turn, new Vector3(2.9f, .2f, length + .7f));
                foreach (float edge in new[] { -1f, 1f })
                {
                    float shorter = i == 0 ? .35f : 0f;
                    Box("Beira", middle + way * (shorter * .5f) + side * (edge * (Half + .1f)) + Vector3.up, turn, new Vector3(.3f, 2.6f, length - shorter));
                }
                gates[i] = Box("Água funda", from + way * .35f + Vector3.up, turn, new Vector3(3f, 2.6f, .3f));
                var surface = new GameObject("Água do trecho", typeof(MeshFilter), typeof(MeshRenderer));
                surface.GetComponent<MeshFilter>().sharedMesh = Sheet(from, to, side * Half);
                surface.GetComponent<MeshRenderer>().sharedMaterial = lake;
                Hang(surface);
                water[i] = surface.transform;
                shown[i] = Share(i);
            }
            Box("Represa", Route[3] + Vector3.up, Quaternion.LookRotation(Route[3] - Route[2]), new Vector3(3f, 2.6f, .4f));
            // Do piso da galeria ao fundo do ramal, sem degrau.
            Vector3 down = (Route[1] - Route[0]).normalized, top = Route[0] - down * .5f, foot = Route[0] + down * .9f + Vector3.down * .3f;
            Box("Patamar", top - down * .9f + Vector3.down * .1f, Quaternion.LookRotation(down), new Vector3(2.4f, .2f, 1.8f));
            Box("Rampa", (top + foot) * .5f + Vector3.down * .1f, Quaternion.LookRotation(foot - top), new Vector3(2.4f, .2f, (foot - top).magnitude));
            for (int i = 0; i < Route.Length; i++)
            {
                Vector3 way = (Route[Mathf.Min(i + 1, Parts)] - Route[Mathf.Max(i - 1, 0)]).normalized;
                Hang(Put("Soleira", new Vector3(Route[i].x, Bed - .06f, Route[i].z), Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg));
            }
            Vector3 along = (Route[2] - Route[1]).normalized, wall = new Vector3(-along.z, 0f, along.x);
            float face = Mathf.Atan2(-wall.x, -wall.z) * Mathf.Rad2Deg;
            for (int i = 0; i < 2; i++)
            {
                Vector3 mouth = new Vector3(Outlet.x, Bed, Outlet.z) + along * (i * 1.7f - 1.1f) + wall * 1.05f;
                GameObject drain = Put("Bueiro", mouth, face, null, .95f);
                Hang(drain);
                if (i == 1) sealedMouth = drain.transform;
                if (i == 1)
                    for (int k = 0; k < 3; k++)
                        Hang(Put("Pedra_Quadrada", mouth - wall * .42f + along * (.24f * (k % 2 * 2 - 1) * (k < 2 ? 1 : 0)) + Vector3.up * (k < 2 ? .02f : .26f), face + 14f * k));
            }
            Settle();
        }

        private void Hang(GameObject thing) => mine.Acrescentar(thing, true);

        private Collider Box(string name, Vector3 at, Quaternion turn, Vector3 size)
        {
            var solid = new GameObject(name, typeof(BoxCollider));
            solid.transform.SetPositionAndRotation(at, turn);
            solid.GetComponent<BoxCollider>().size = size;
            Hang(solid);
            return solid.GetComponent<Collider>();
        }

        private static Mesh Sheet(Vector3 from, Vector3 to, Vector3 side)
        {
            from.y = to.y = 0f;
            var sheet = new Mesh { name = "Água do trecho", hideFlags = HideFlags.DontSave };
            sheet.vertices = new[] { from - side, from + side, to + side, to - side };
            sheet.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            sheet.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            sheet.RecalculateNormals();
            if (sheet.normals[0].y < 0f) sheet.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            sheet.RecalculateNormals();
            sheet.RecalculateBounds();
            return sheet;
        }

        private float Share(int part) => (float)level[part] / Room[part];

        // Água, boias e passagem conforme as medidas.
        private void Settle()
        {
            for (int i = 0; i < Parts; i++)
            {
                water[i].position = new Vector3(0f, Bed - .05f + (Deep + .05f) * shown[i], 0f);
                water[i].GetComponent<Renderer>().enabled = shown[i] > .02f;
                if (floats[i] != null) floats[i].position = Gauge(i) + Vector3.up * Mark(shown[i]);
                gates[i].enabled = level[i] > 0;
            }
        }

        // A bomba e os registros

        private static Vector3 Gauge(int part) => Valves[part] + new Vector3(-.32f, 0f, .32f);
        private static float Mark(float share) => .16f + .86f * share;

        private void LayPump()
        {
            for (int i = 0; i < Parts; i++)
            {
                int index = i;
                Hang(Put("Registro_Corpo", Valves[i], 90f, null, .95f));
                wheels[i] = Put("Registro_Roda", Valves[i] + new Vector3(.24f, .84f, 0f), 90f).transform;
                Hang(wheels[i].gameObject);
                Hang(Put("Regua", Gauge(i), 135f, null, .72f));
                floats[i] = Put("Boia", Gauge(i), 135f, null, .34f).transform;
                Hang(floats[i].gameObject);
                // O risco dourado é a marca antiga da parede.
                GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(mark.GetComponent<Collider>());
                mark.name = "Marca antiga";
                mark.GetComponent<Renderer>().sharedMaterial = MissionBurst.Bright;
                mark.transform.SetPositionAndRotation(Gauge(i) + Vector3.up * Mark((float)OldMarks[i] / Room[i]), Quaternion.Euler(0f, 135f, 0f));
                mark.transform.localScale = new Vector3(.34f, .035f, .12f);
                Hang(mark);
                Spot(Valves[i] + Vector3.up * .6f, 1.4f, () => busy || open == index ? null : Dialogue.Has(SluiceMission.Crank) ? "Abrir o registro " + Names[index] : "Examinar o registro",
                    () => Open(index), reaching: true).Thing = () => wheels[index];
            }
            GameObject pump = Put("Bomba_Corpo", Pump, 225f);
            Hang(pump);
            handle = Put("Bomba_Haste", Pump + Vector3.up * 1.16f, 225f).transform;
            Hang(handle.gameObject);
            Box("Bomba", Pump + Vector3.up * .5f, Quaternion.Euler(0f, 45f, 0f), new Vector3(.6f, 1f, .5f));
            Spot(Pump + Vector3.up * .7f, 1.7f, () => busy ? null : open < 0 ? "Examinar a bomba" : "Bombear", Work, reaching: true).Thing = () => pump.transform;
        }

        private void Open(int part)
        {
            if (!Dialogue.Has(SluiceMission.Crank))
            {
                MissionBoard.Sound("Metal", .5f);
                Dialogue.Tell("O registro perdeu a chave. Um eixo quadrado, do tamanho de uma manivela.");
                told = true;
                Follow();
                return;
            }
            StartCoroutine(Turn(part));
        }

        private IEnumerator Turn(int part)
        {
            busy = told = true;
            int before = open;
            MissionBoard.Sound("Manivela");
            Quaternion rest = wheels[part].rotation, old = before >= 0 ? wheels[before].rotation : rest;
            for (float t = 0f; t < 1f; t += Time.deltaTime / .7f)
            {
                wheels[part].rotation = Quaternion.AngleAxis(300f * t, Vector3.right) * rest;
                if (before >= 0) wheels[before].rotation = Quaternion.AngleAxis(-300f * t, Vector3.right) * old;
                yield return null;
            }
            open = part;
            busy = false;
            Dialogue.Tell($"Registro {Names[part]} aberto. Os outros fecharam.");
            Follow();
        }

        private void Work()
        {
            if (open < 0)
            {
                Dialogue.Tell("A bomba puxa do trecho com o registro aberto. Todos estão fechados.");
                told = true;
                Follow();
                return;
            }
            StartCoroutine(Stroke());
        }

        private IEnumerator Stroke()
        {
            busy = true;
            int from = open, to = (from + 1) % Parts, moved = Pour(level, from);
            // A passagem fecha antes de a água chegar e só abre depois que ela sai.
            for (int i = 0; i < Parts; i++) gates[i].enabled |= level[i] > 0;
            var before = (float[])shown.Clone();
            Quaternion rest = handle.rotation;
            int strokes = moved > 0 ? 3 : 1;
            for (int k = 0; k < strokes; k++)
            {
                MissionBoard.Sound("Alavanca", .6f);
                if (moved > 0) MissionBoard.Sound("Agua_Correr", .45f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / .5f)
                {
                    handle.rotation = Quaternion.AngleAxis(26f * Mathf.Sin(t * Mathf.PI), rest * Vector3.right) * rest;
                    float share = (k + t) / strokes;
                    for (int i = 0; i < Parts; i++) shown[i] = Mathf.Lerp(before[i], Share(i), Mathf.SmoothStep(0f, 1f, share));
                    for (int i = 0; i < Parts; i++)
                    {
                        water[i].position = new Vector3(0f, Bed - .05f + (Deep + .05f) * shown[i], 0f);
                        water[i].GetComponent<Renderer>().enabled = shown[i] > .02f;
                        floats[i].position = Gauge(i) + Vector3.up * (Mark(shown[i]) + .01f * Mathf.Sin(Time.time * 22f));
                    }
                    yield return null;
                }
                if (moved > 0) MissionBurst.Splash((Route[to] + Route[to + 1]) * .5f + Vector3.down * .1f, 8);
            }
            handle.rotation = rest;
            for (int i = 0; i < Parts; i++) shown[i] = Share(i);
            Settle();
            mine.RefazerContorno();
            busy = false;
            if (Dry(level))
            {
                MissionBoard.Sound("Etapa");
                Dialogue.Tell("A entrada e o meio secaram. Tem pedra trabalhada no fundo.");
                if (!solved) Board.Win("Ramal seco", "A água parou nas marcas antigas", Pump);
                solved = true;
            }
            else
                Dialogue.Tell(moved == 0 ? level[from] == 0 ? $"Só ar. O trecho {Names[from]} já está seco." : $"O trecho {Names[to]} está cheio. Não cabe mais."
                    : to == 0 ? "A água voltou para o trecho da entrada." : $"A água passou para o trecho {Names[to]}.");
            Follow();
        }

        // A barreira e o canal

        private void Push()
        {
            if (level[0] > 0)
            {
                Dialogue.Tell("Do outro lado é só água. Antes era um caminho.");
                told = true;
                Follow();
                return;
            }
            MissionBoard.Sound("Tabua_Estalo");
            MissionBurst.Dust(Boards + Vector3.up * .4f, 16);
            Clear();
            Follow();
        }

        private void Clear()
        {
            cleared = true;
            if (barrier != null) barrier.gameObject.SetActive(false);
            if (barrierSolid != null) barrierSolid.SetActive(false);
            for (int i = 0; i < 2; i++)
                Hang(Put("Tabua", new Vector3(386.7f + .5f * i, Bed + .02f, -3.9f + .9f * i), 35f + 60f * i));
            mine.RefazerContorno();
        }

        internal override void Capture(SavedPage page)
        {
            for (int i = 0; i < Parts; i++) page.Write("nivel" + i, level[i]);
            page.Write("registro", open);
            page.Write("livre", cleared);
            page.Write("resolveu", solved);
            page.Write("viu", told);
        }

        internal override void Restore(SavedPage page)
        {
            for (int i = 0; i < Parts; i++)
            {
                level[i] = Mathf.Clamp(page.Count("nivel" + i, Start[i]), 0, Room[i]);
                shown[i] = Share(i);
            }
            open = page.Count("registro", -1);
            // Gravada no meio da última bombeada, a água já está nas marcas.
            solved = page.Is("resolveu") || Dry(level);
            told = page.Is("viu");
            Settle();
            if (page.Is("livre")) Clear();
            else mine.RefazerContorno();
        }

        private void FindCanal()
        {
            MissionBoard.Sound("Pedra_Encaixe", .5f);
            Dialogue.Note(Canal, false, "Canal antigo", "Ramal da mina",
                "Sob a água havia um canal com duas bocas iguais: uma para as casas altas, outra para as baixas. A de baixo foi tapada com pedra, por fora.");
            Dialogue.Wonder("Quem mandou fechar a água das casas baixas?");
            Board.Win("O canal antigo", "A água já chegou às casas baixas", Outlet + Vector3.up * .3f);
            Follow();
        }

        // Papéis e conversas

        private void ReadOrder()
        {
            if (Dialogue.Has(PhotoMission.Receipt)) Dialogue.OpenScreen(new HolesScreen(Match));
            else Dialogue.OpenScreen(new PaperScreen("Ordem", "Dois furos na margem. Ninguém assina.",
                "Recolher a vasilha da casa da água.", "Fechar a levada de baixo até segunda ordem.", "Não avisar a moradora.", "~Maura"));
        }

        private void Match()
        {
            if (!Dialogue.Note(Matched, false, "Ordem e recibo", "Na minha bolsa", "Os dois furos da ordem e do recibo coincidem. As folhas saíram do mesmo maço. A ordem não tem assinatura; o recibo tem.")) return;
            Board.Win("Mesmo maço", "Quem assinou não foi quem mandou", Player.position);
            Follow();
        }

        private void PrepareTalk()
        {
            Func<bool> later = () => Campaign.Day >= 2;
            Talk("Rosa Marçal", "Caio deixou algum papel com você?",
                "Deixou. Achou no forro do galpão, pensando que era outra lista de nomes. É uma ordem velha, sem assinatura. Leva, criatura, antes que o Artur pergunte. E não põe em cima do peixe.", null,
                () => later() && !Dialogue.Has(Order), () =>
                {
                    Dialogue.Give(Order, "Ordem sem assinatura", "Uma ordem velha, com dois furos na margem.");
                    Read();
                });
            Kept(Order, "Ordem sem assinatura", "Pegar o papel no cesto", new Vector3(378.3f, 1.92f, -37.7f), 25f, "Uma ordem velha, com dois furos na margem.",
                later, () => false, Read);

            noteOrder = Read;

            void Read()
            {
                Dialogue.Note(Written, false, "Ordem sem assinatura", "Casa de Rosa", "A ordem manda recolher a vasilha da casa da água e fechar a levada de baixo. O nome de Maura está riscado. Ninguém assina.");
                Follow();
            }

            Talk("Osvaldo Seixas", "A água sempre passou por esta calha?",
                "Shh. … Essa é a nova. A antiga eu ouço, correndo por baixo do chão. Tem uma segunda boca no ramal da bomba, no fundo da mina. Eu falo isso há anos. Riem.",
                SecondMouth, () => later() && !Dialogue.HasEntry(SecondMouth), Follow);
            Talk("Nina Marçal", "Existe outra saída para a água?",
                "A segunda boca! O Osvaldo jura que existe, no ramal da bomba, lá no fundo da mina. Tá alagado. Os registros pedem manivela, e tem uma na bancada do Armazém do cais. Vai lá e me conta tudo. Tudo!",
                SecondMouth, () => later() && !Dialogue.HasEntry(SecondMouth), Follow);
            Talk("Joaquim Neves", "Quem sabia onde Maura guardava os papéis?",
                "Hein? Não ouvi. … Ouvi, sim. Eu. Mostrei ao meu pai onde ela deixava a lista da água. Achei que ajudava. No dia seguinte a casa dela tava vazia. Já plantei muita coisa pra não pensar nisso. Você é o primeiro a quem eu conto.",
                Joaquim, () => Dialogue.HasEntry(Canal) || Dialogue.HasEntry(Matched), Follow);
            Talk("Rita Nogueira", "Foi um Seixas que recolheu a vasilha da água.",
                "Um Seixas? Anotado! Espera aqui. Vou só atravessar o largo um instante.", Accused,
                () => Dialogue.HasEntry(PhotoMission.Holes) && !Dialogue.HasEntry(Canal), Follow);
            Talk("Rita Nogueira", "Eu acusei os Seixas cedo demais.",
                "Eu também, e bem alto. Pra desdizer, eu ia falar baixinho. Não vale, né? Vai ser no largo, no mesmo volume. Eu vou com você. Metade do erro andou nas minhas pernas.", Corrected,
                () => Dialogue.HasEntry(Accused) && Dialogue.HasEntry(Canal), Follow);
            const string receipt = "O nome da sua família está num recibo.";
            Talk("Dalva Seixas", receipt,
                "Já sei. Três pessoas não compraram ovo hoje. Eu espalho as coisas, meu anjo, eu sei como é que anda. Meu pai assinou o que mandaram fazer. Quem mandou não assinou.", Dalva,
                () => Dialogue.HasEntry(PhotoMission.Holes) && Blamed && !Campaign.Police.Present && !Dialogue.HasEntry(Dalva), Follow);
            Talk("Dalva Seixas", receipt,
                "Já sei. Três pessoas não compraram ovo hoje. Os policiais compraram meia dúzia, meu anjo, e perguntaram que família era essa do recibo. Meu pai assinou o que mandaram fazer. Quem mandou não assinou.", Dalva,
                () => Dialogue.HasEntry(PhotoMission.Holes) && Blamed && Campaign.Police.Present && !Dialogue.HasEntry(Dalva), Follow);
            // Outra testemunha do mesmo papel, para quem não alcança Dalva.
            Talk("Osvaldo Seixas", receipt,
                "É a letra do meu pai. Ele assinou o que mandaram fazer. Quem mandou não assinou. Depois disso ele nunca mais limpou a levada de baixo.", Dalva,
                () => Dialogue.HasEntry(PhotoMission.Holes) && !Dialogue.HasEntry(Dalva), Follow);
            Talk("Dalva Seixas", receipt,
                "Você veio perguntar pra mim primeiro? Pra mim? Ninguém faz isso, meu anjo, nem eu. Meu pai assinou o que mandaram fazer. Quem mandou não assinou.", Dalva,
                () => Dialogue.HasEntry(PhotoMission.Holes) && !Blamed && !Dialogue.HasEntry(Dalva), Follow);
            Talk("Dalva Seixas", "Você iria no lugar de Ivo?",
                "Ia. O bebê vai nascer uma vez só. O Ivo perde isso pra sempre. Eu perco o quê? Fofoca eu arrumo em qualquer lugar. Meu irmão vai chiar, eu sei. Eu mesma falo com ele.", Offer,
                () => later() && !Scenes.HasPlayed(OfferScene) && (Campaign.Day > 2 || Clock.Hour >= 12f), Follow);
            Talk("Ivo Batista", "Você quer pedir para ficar?",
                "Olha ali, uma pedra… Não. Quero. Toda vez que eu ia dizer, alguém já tava falando da passagem, e aí eu fazia uma piada. Se tiver um jeito de eu ficar sem tirar o lugar de ninguém, eu peço.", Ivo,
                () => later() && !Dialogue.HasEntry("M07_Adiado") && !(Campaign.Day == 3 && !Campaign.CuredToday) && (Scenes.HasPlayed(OfferScene) || Dialogue.HasEntry(Offer) || Dialogue.HasEntry(Canal)), Follow);
        }

        private Action noteOrder;

        /// <summary>À noite a casa não abre: o papel sai por baixo da porta (spec 258).</summary>
        internal bool SlipOrder()
        {
            if (Dialogue.Has(Order) || Dialogue.HasEntry(Matched)) return false;
            Dialogue.Give(Order, "Ordem sem assinatura", "Um papel sai por baixo da porta. Uma ordem velha, com dois furos na margem.");
            noteOrder();
            return true;
        }

        private bool Blamed => Dialogue.HasEntry(Accused) && !Dialogue.HasEntry(Corrected);
        private bool MineOpen => Board.Get<MineMission>().MineOpen;

        // A malha da gruta fecha a boca do ramal. Na passagem aberta, só valem o piso e as beiras daqui.
        private void Pass()
        {
            if (cave == null || !cleared && !passing) return;
            Vector3 way = (Route[1] - Route[0]).normalized, from = Player.position - Route[0];
            float along = from.x * way.x + from.z * way.z, across = Mathf.Abs(from.x * way.z - from.z * way.x);
            bool inside = cleared && Mathf.Abs(Player.position.y - Floor) < 1f && along > -1.7f && along < 2f && across < 1.15f;
            if (inside || passing) Physics.IgnoreCollision(walker.Body, cave, inside);
            passing = inside;
        }

        private void Update()
        {
            Pass();
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + .5f;
            Follow();
        }

        private void Follow()
        {
            if (Campaign.Day < 2) return;
            bool order = Dialogue.Has(Order), receipt = Dialogue.Has(PhotoMission.Receipt);
            string next = Dialogue.HasEntry(Canal) ? !Dialogue.HasEntry(Joaquim) ? "Contar a Joaquim, na ilhota, do canal antigo."
                    : Blamed ? "No largo, corrigir com Rita o que foi dito dos Seixas."
                    : receipt && !Dialogue.HasEntry(Dalva) ? "Falar do recibo com Osvaldo, na cisterna, ou com Dalva."
                    : !Dialogue.HasEntry(Ivo) && Campaign.Day == 2 ? "Perguntar a Ivo se ele quer pedir para ficar. Ele trabalha na escadaria até as 17h." : null
                : order && receipt && !Dialogue.HasEntry(Matched) ? "Na bolsa, pôr o recibo sobre a ordem."
                : Dialogue.HasEntry(SecondMouth) || told ? cleared && Dry(level) ? "Seguir o ramal seco até o canal antigo."
                    : Dry(level) ? "Derrubar a barreira e entrar no ramal seco."
                    : !MineOpen ? "A segunda boca fica no fundo da mina. Soltar as tábuas da entrada com uma alavanca."
                    : !Board.Get<MineMission>().Lit ? "O fundo da mina está às escuras. Primeiro, achar onde se acende a luz."
                    : !Dialogue.Has(SluiceMission.Crank) ? "Os registros da bomba pedem manivela. Procurar na bancada do Armazém do cais."
                    : "No fundo da mina, levar a água da entrada até o fundo do ramal, com os registros e a bomba."
                : order ? "Perguntar a Osvaldo, na cisterna, ou a Nina, na oficina perto da escadaria, por onde a água passava antes."
                : receipt ? "Rosa guarda no cesto da corda, em casa, um papel que Caio achou." : null;
            Dialogue.SetLead(Lead, next);
        }

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null
            : Dialogue.HasEntry(Canal) ? Dialogue.HasEntry(Joaquim) ? null
                : CompanionHints.Make("M06-canal", CompanionHints.Says("Lara", "O Joaquim conheceu a Maura. Conta você, Nilo. E sem gracinha."))
            : Dialogue.Has(Order) && Dialogue.Has(PhotoMission.Receipt) && !Dialogue.HasEntry(Matched)
                ? CompanionHints.Make("M06-papel", CompanionHints.Says("Lara", "Dois furos, papel de maço. Bota um em cima do outro. Se bater, era o mesmo."))
            : (Dialogue.HasEntry(SecondMouth) || told) && !Dry(level) && Dialogue.Has(SluiceMission.Crank) && MineOpen && Board.Get<MineMission>().Lit ? CompanionHints.Make("M06-bomba", CompanionHints.Says("Breno", "A bomba tira de um trecho e joga no seguinte. Começa pela entrada. Eu torço no seco."),
                CompanionHints.Says("Lara", "Tá vendo o risco dourado na régua? É ali que a água tem que parar. Ali, gênio.")).Toward(Pump + Vector3.up * .7f)
            // Nos outros passos, Lara lê o do caderno, que já diz o que falta e onde.
            : null;

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("M06: ramal seco", () =>
                {
                    Array.Copy(OldMarks, level, Parts);
                    for (int i = 0; i < Parts; i++) shown[i] = Share(i);
                    Settle();
                    solved = true;
                });
            }
        }
    }

    /// <summary>Pôr o recibo sobre a ordem até os furos coincidirem: virar a folha e subir ou descer.</summary>
    internal sealed class HolesScreen : MissionScreen
    {
        private readonly Action matched;
        private bool turned = true, done;
        private int row = 1, column = 1;

        internal HolesScreen(Action matched) => this.matched = matched;
        internal bool Fits => !turned && row == 0 && column == 0;

        internal override void Draw(float width, float height)
        {
            var sheet = new Rect(width * .5f - 330f, 16f, 660f, height - 128f);
            Owner.ScreenSheet(width, height, sheet, "Dois papéis, quatro furos");
            var order = new Rect(sheet.x + 60f, sheet.y + 96f, 300f, sheet.height - 176f);
            IslandUiArt.Page(order, false);
            float y = order.y + 52f;
            foreach (string line in new[] { "Recolher a vasilha da casa da água.", "Fechar a levada de baixo até segunda ordem.", "Não avisar a moradora." })
                y += Owner.ScreenText(new Rect(order.x + 22f, y, order.width - 44f, 0f), line, small: true) + 8f;
            Punch(order.x + 120f, order.y + 26f, false);
            Punch(order.x + 180f, order.y + 26f, false);

            var receipt = new Rect(order.x + 60f * column + (Fits ? 0f : 26f), order.y + 40f * row, order.width, order.height * .72f);
            Color ink = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Fits ? .55f : .82f);
            IslandUiArt.Page(receipt, false);
            GUI.color = ink;
            float edge = turned ? receipt.yMax - 26f : receipt.y + 26f;
            if (!Fits) Owner.ScreenText(new Rect(receipt.x + 22f, turned ? receipt.y + 30f : receipt.y + 60f, receipt.width - 44f, 0f), turned ? "(verso do recibo)" : "Recolhida a vasilha da casa da água. Recebeu e assina: Seixas.", small: true);
            Punch(receipt.x + 120f, edge, Fits);
            Punch(receipt.x + 180f, edge, Fits);

            float x = sheet.xMax - 208f, top = order.y;
            foreach ((string label, Action act) in new (string, Action)[] { ("Virar a folha", () => turned = !turned), ("Subir", () => row = Mathf.Max(0, row - 1)),
                         ("Descer", () => row = Mathf.Min(2, row + 1)), ("Para a esquerda", () => column = Mathf.Max(-1, column - 1)), ("Para a direita", () => column = Mathf.Min(1, column + 1)) })
            {
                Action move = act;
                Owner.ScreenOption(new Rect(x, top, 164f, 34f), label, () => Move(move));
                top += 42f;
            }
            Owner.ScreenText(new Rect(sheet.x + 60f, sheet.yMax - 64f, sheet.width - 120f, 0f), done ? "Os furos coincidem. As folhas saíram do mesmo maço."
                : turned ? "O recibo está do avesso." : "Quase. Os furos ainda não se encontram.", small: true);
            Owner.ScreenBack(width, sheet.yMax + 18f);
        }

        internal void Move(Action act)
        {
            if (done) return;
            act();
            MissionBoard.Sound("Pagina_Folha", .5f);
            if (!Fits) return;
            done = true;
            MissionBoard.Sound("Etapa");
            Closed = matched;
        }

        /// <summary>Resolve o encaixe pelos mesmos passos do jogador.</summary>
        internal void Solve()
        {
            Move(() => turned = false);
            Move(() => row = 0);
            Move(() => column = 0);
        }

        private static void Punch(float x, float y, bool lit)
        {
            Color old = GUI.color;
            GUI.color = lit ? new Color(1f, .8f, .36f) : new Color(.16f, .12f, .12f);
            GUI.DrawTexture(new Rect(x - 7f, y - 7f, 14f, 14f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, GUI.color, 0f, 7f);
            GUI.color = old;
        }
    }
}
