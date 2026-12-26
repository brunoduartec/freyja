using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.Environment;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M08 · O avesso do aviso: com o segredo de Joaquim, Nilo devolve o que não é dele, desfaz a confusão da lista e
    /// chama casa por casa, sem dizer para que serve a mesa. Antes de escurecer, acende o caminho do cais ao largo.
    /// </summary>
    internal sealed class FeastMission : CampaignMission
    {
        internal const string Lighter = "Acendedor";
        private const string Lead = "M08", Secret = "M08_Segredo", RoomKey = "Chave_Sala", CisternKey = "Chave_Cisterna", Tape = "Gravador",
            Invitation = "Vai ter mesa no largo hoje. Vocês vêm?";
        private const float FlameSeconds = 24f, GustDrain = .85f, Warning = .9f, Gust = 1.8f;

        /// <summary>Uma casa: quem responde por ela, o que leva e o que ainda a impede.</summary>
        internal sealed class House
        {
            internal string Name, Brings, Answer, Mourning, Refusal;
            internal string[] People;
            internal bool Coming, Asked;
        }

        private readonly House[] houses =
        {
            new House { Name = "Marçal", People = new[] { "Rosa Marçal", "Caio Marçal", "Raul Marçal", "Artur Marçal", "Nina Marçal" }, Brings = "peixe",
                Answer = "Vamos. Tem peixe para todo mundo, e Caio já está contando que foi ele que pescou.",
                Mourning = "Vamos. Levamos peixe e a caneca do Raul. Ela fica no lugar dele.",
                Refusal = "Nesta casa, quem chama para a mesa é Rosa. E ela anda com um assunto entalado desde que Lara gravou aquela conversa." },
            new House { Name = "Pires", People = new[] { "Nuno Pires", "Lídia Pires", "Bia Pires" }, Brings = "o desenho dos lugares",
                Answer = "Vamos. Bia desenha o lugar de cada um. Se faltar cadeira, ela desenha também.",
                Mourning = "Vamos. Bia desenhou os lugares e não apagou o da Lídia." },
            new House { Name = "Batista", People = new[] { "Helena Batista", "Luana Batista", "Ivo Batista" }, Brings = "o caldo",
                Answer = "Vamos. O caldo é de Helena, e sai do fogo direto para a mesa.",
                Refusal = "Nosso nome está riscado na lista do largo. Ninguém leva panela para onde foi riscado." },
            new House { Name = "Faria", People = new[] { "Amélia Faria", "Sara Faria", "Teresa Faria", "Clara Faria", "Tomás Faria" }, Brings = "os bancos da escola",
                Answer = "Vamos, e levamos os bancos da escola. Todos. Hoje ninguém come em pé.",
                Mourning = "Vamos, e levamos os bancos da escola. Um deles vai ficar vazio, e ninguém tira de lá.",
                Refusal = "Com que bancos? Estão na sala dos fundos da escola, trancada desde a última briga. Amélia abre, se alguém levar a chave até ela." },
            new House { Name = "Gomes", People = new[] { "Vítor Gomes", "André Gomes" }, Brings = "a vela, para fazer sombra",
                Answer = "Vamos. A vela do barco faz teto, se o vento deixar. Hoje ele deixa." },
            new House { Name = "Nogueira", People = new[] { "Rita Nogueira", "Bento Nogueira", "Joana Nogueira" }, Brings = "pão e canecas",
                Answer = "Vamos. Pão e vinte e duas canecas. Rita prometeu que desta vez não anota quem deixou a sua cheia.",
                Mourning = "Vamos. O pão é da receita da Joana. Saiu torto, e vai assim mesmo." },
            new House { Name = "Moura", People = new[] { "Cecília Moura" }, Brings = "a toalha",
                Answer = "Organizo reunião há nove anos. É a primeira vez que me convidam para uma mesa. Levo a toalha." },
            new House { Name = "Seixas", People = new[] { "Osvaldo Seixas", "Dalva Seixas" }, Brings = "ovos e água da cisterna",
                Answer = "Vamos. Ovos postos hoje e água da cisterna, sem perguntar de que lado mora quem bebe.",
                Refusal = "Levar o quê? A água está trancada, e a chave ficou na casa de Cecília. Cuidar da cisterna era serviço de Osvaldo." },
            new House { Name = "Neves", People = new[] { "Elisa Neves", "Mauro Neves", "Duda Neves" }, Brings = "figos e um prato a mais",
                Answer = "Vamos. Figo, conserva e um prato a mais. Se Joaquim aparecer, é dele." },
            new House { Name = "Costa", People = new[] { "Marina Costa", "Inês Costa" }, Brings = "bolo de milho",
                Answer = "Vamos. O bolo sai às cinco. Quem chegar cedo raspa a forma.",
                Mourning = "Vamos. Faço o bolo que Marina fazia, e raspo a forma como ela raspava." }
        };

        private static readonly string[] Posts = { "Lampião do percurso 2 (v3 — Galpão do cais)", "Lampião do cais (v3)", "Poste 209 — cais meio", "Poste 209 — cais escada",
            "Lampião (v3 — cais_largo)", "Poste 209 — largo sul", "Poste 209 — largo centro" };
        private static readonly Vector3[] Extra = { new Vector3(392.2f, 5.5f, -22.6f), new Vector3(397.6f, 7f, 2.4f), new Vector3(405.6f, 7f, -8.6f) };
        private static readonly Vector3 Easel = new Vector3(399.4f, 7f, -6.6f);

        private readonly List<Lamp> lamps = new List<Lamp>();
        private VillageNightLights[] lights;
        private CaisPlayerController walker;
        private Transform torch, flame;
        private Light glow;
        private bool room, water, tape, listed, burning, dark;
        private float fuel, wind = 3f, nextCheck;
        private bool blowing, warned;

        private sealed class Lamp
        {
            internal Vector3 Place;
            internal Light Own;
            internal Transform Body;
            internal GameObject Flame;
            internal bool Lit;
        }

        internal IReadOnlyList<House> Houses => houses;
        internal bool Listed => listed;
        internal int Lit => lamps.Count(lamp => lamp.Lit);
        internal float Fuel => fuel;
        internal bool Blowing => blowing;
        internal override bool Running => burning;

        private bool Knows => Campaign.Day >= 2 && Campaign.Day <= Prototype.Campaign.LastDay && Scenes.HasPlayed(Secret);
        private bool Inviting => Knows && Campaign.Day == Prototype.Campaign.LastDay;

        /// <summary>As casas que ainda não responderam, ou nulo com a mesa completa. Quem morreu não conta; Joaquim já sabe e vem.</summary>
        internal string Missing
        {
            get
            {
                List<string> left = houses.Where(house => !house.Coming && house.People.Any(name => !Campaign.IsDead(name))).Select(house => house.Name).ToList();
                return left.Count == 0 ? null : string.Join(", ", left);
            }
        }

        internal override MissionMeter? Meter => !burning ? (MissionMeter?)null
            : new MissionMeter("Item_Acendedor", blowing || warned ? "Vento: parar" : $"Lampiões {Lit}/{lamps.Count}", share: fuel);

        protected override void Prepare()
        {
            walker = Player.GetComponent<CaisPlayerController>();
            PrepareReturns();
            PrepareHouses();
            GameObject list = Put("Quadro", Ground(Easel), 225f);
            list.AddComponent<BoxCollider>();
            Spot(Easel + Vector3.up, 2f, () => Knows ? "Ler a lista da mesa" : null, () => Dialogue.OpenScreen(new TableScreen(this)), reaching: true)
                .Thing = () => list.transform;
            PrepareLamps();
        }

        // Devoluções

        private void PrepareReturns()
        {
            Physics.Raycast(new Vector3(407.4f, 8.35f, -7.1f), Vector3.right, out RaycastHit wall, 4f, ~0, QueryTriggerInteraction.Ignore);
            Vector3 nail = wall.collider != null ? wall.point + Vector3.left * .04f : new Vector3(409.5f, 8.35f, -7.1f);
            GameObject key = Item(RoomKey, "Chave da sala", "Pegar a chave do prego", nail, 0f, "Uma chave com etiqueta: “sala dos fundos”.", "Metal", () => Knows, Follow, 2f, 1.6f);
            key.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.left);

            Talk("Amélia Faria", "Esta chave é da escola.",
                "A sala dos fundos. Fechei no dia em que ninguém quis sentar ao lado de ninguém, e pendurei a chave onde todos vissem. Você é o primeiro que me devolve. Hoje eu abro.", null,
                () => Dialogue.Has(RoomKey), () => Return(RoomKey, ref room, "Sala reaberta", "Amélia tirou os bancos do escuro"));
            Talk("Cecília Moura", "De quem é essa chave na sua mesa?",
                "Da cisterna. Fiquei com ela na última reunião, para duas casas pararem de brigar. Elas pararam de se falar. Leve para Osvaldo. Ele sabe o que fazer com água.", null,
                () => Knows && !water && !Dialogue.Has(CisternKey), () =>
                {
                    Dialogue.Give(CisternKey, "Chave da cisterna", "Pesada, com o ferro gasto na ponta.");
                    Follow();
                });
            Kept(CisternKey, "Chave da cisterna", "Pegar a chave da cisterna", new Vector3(384.08f, 7.24f, -8.02f), 60f, "Pesada, com o ferro gasto na ponta.",
                () => Knows && !water, () => water, Follow);
            Talk("Osvaldo Seixas", "Esta chave é sua.",
                "Achei que iam me devolver quando eu morresse. Pode deixar. Hoje a água corre para os dois lados.", null,
                () => Dialogue.Has(CisternKey), () => Return(CisternKey, ref water, "Água de todos", "Osvaldo voltou a cuidar da cisterna"));
            Talk("Lara", "Você ainda tem a gravação de Rosa?",
                "Tenho. Ela falou de Celina e depois ficou olhando a rede. Eu não mostrei para ninguém. Fica com você: quem decide é ela.", null,
                () => Knows && !tape && !Dialogue.Has(Tape), () =>
                {
                    Dialogue.Give(Tape, "Gravação de Rosa", "Rosa fala de Celina. A decisão é dela.");
                    Follow();
                });
            Talk("Rosa Marçal", "Isto é seu. Eu não mostrei a ninguém.",
                "Pensei que ia querer apagar. Não quero. Também não quero que toque na mesa. Vou guardar. Um dia eu conto com a minha boca.", "M08_Rosa",
                () => Dialogue.Has(Tape), () => Return(Tape, ref tape, "A voz é de Rosa", "Ela guarda a gravação e conta quando quiser"));
        }

        private void Return(string item, ref bool done, string title, string detail)
        {
            Dialogue.Take(item);
            done = true;
            Board.Win(title, detail, Player.position);
            Follow();
        }

        // As casas

        private bool Willing(House house) => house.Name switch
        {
            "Marçal" => tape, "Faria" => room, "Seixas" => water, "Batista" => listed, _ => true
        };

        private void PrepareHouses()
        {
            foreach (House each in houses)
            {
                House house = each;
                foreach (string person in house.People)
                {
                    Talk(person, Invitation, house.Answer, null, () => Asks(house) && Willing(house) && (house.Mourning == null || !Mourns(house)), () => Accept(house));
                    if (house.Mourning != null)
                        Talk(person, Invitation, house.Mourning, null, () => Asks(house) && Willing(house) && Mourns(house), () => Accept(house));
                    if (house.Refusal != null)
                        Talk(person, Invitation, house.Refusal, null, () => Asks(house) && !Willing(house), () =>
                        {
                            house.Asked = true;
                            Follow();
                        });
                }
            }
            Talk("Joaquim Neves", "Você também vem?", "Vou. Faz tanto tempo que não sei em que lado da mesa eu sentava. Guarde o meu lugar e o nosso assunto.", null, () => Inviting);
        }

        private bool Asks(House house) => Inviting && !house.Coming;
        private bool Mourns(House house) => house.People.Any(Campaign.IsDead);

        private void Accept(House house)
        {
            house.Coming = true;
            MissionBoard.Sound("Etapa", .7f);
            int left = houses.Count(other => !other.Coming);
            if (left == 0) Board.Win("Mesa completa", "Cada casa leva o que quis levar", Player.position);
            else Dialogue.Tell(left == 1 ? $"A casa {house.Name} vem. Falta uma casa." : $"A casa {house.Name} vem. Faltam {left} casas.");
            Follow();
        }

        internal void Settle()
        {
            listed = true;
            Dialogue.Note("M08_Lista", false, "Lista da mesa", "Largo", "A lista da mesa foi copiada da folha do embarque. Ivo estava riscado nela, mas nunca assinou o embarque.");
            Board.Win("O nome volta", "Ivo não embarcou. O risco saiu da lista", Easel + Vector3.up);
            Follow();
        }

        // Os lampiões

        private void PrepareLamps()
        {
            lights = FindObjectsByType<VillageNightLights>(FindObjectsSortMode.None);
            foreach (string post in Posts)
            {
                Transform found = Board.Locate(post);
                Light own = found != null ? found.GetComponentInChildren<Light>(true) : null;
                if (own == null)
                {
                    Debug.LogError("Falta o lampião " + post);
                    continue;
                }
                AddLamp(new Lamp { Place = found.position, Own = own, Body = found });
            }
            foreach (Vector3 place in Extra)
            {
                Vector3 foot = Ground(place, 2f);
                GameObject post = Put("Lampiao", foot);
                post.AddComponent<BoxCollider>();
                GameObject fire = Put("Chama", foot + Vector3.up * 1.72f, 0f, null, .8f);
                Glow(fire);
                Light shine = fire.AddComponent<Light>();
                shine.type = LightType.Point;
                shine.color = new Color(1f, .66f, .34f);
                shine.range = 8f;
                shine.intensity = 2f;
                fire.SetActive(false);
                AddLamp(new Lamp { Place = foot, Flame = fire, Body = post.transform });
            }

            GameObject spare = Item(Lighter, "Acendedor", "Pegar o acendedor", new Vector3(375.79f, 2.88f, -41.07f), 0f, "Uma vara com pavio. Dez lampiões, do cais ao largo.", "Bolsa",
                () => Inviting && !Dialogue.Has(Lighter) && Campaign.IsDead("Marina Costa"), Follow);
            // Deitado na beira da bancada, que acompanha a parede.
            spare.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            spare.AddComponent<MissionPresence>().Seen = () => Inviting && Campaign.IsDead("Marina Costa") && !Dialogue.Has(Lighter);
            Talk("Marina Costa", "Posso acender os lampiões hoje?",
                "Do cais ao largo? São dez. Leve o acendedor. Quando o vento assobiar, pare: a chama aguenta parada, correndo não. Se apagar, volte ao último que você acendeu.", null,
                () => Inviting && !Dialogue.Has(Lighter), () =>
                {
                    Dialogue.Give(Lighter, "Acendedor", "Uma vara com pavio. Dez lampiões, do cais ao largo.");
                    Follow();
                });
            Talk("Inês Costa", "Onde Marina guardava o acendedor?",
                "No galpão do cais, na bancada. Quando o vento assobiava, ela parava no meio do caminho e ninguém entendia. Era para a chama não morrer.", null,
                () => Inviting && !Dialogue.Has(Lighter) && Campaign.IsDead("Marina Costa"));

            torch = Put(Lighter, Vector3.zero).transform;
            flame = Put("Chama", Vector3.zero, 0f, torch, 1f).transform;
            flame.localPosition = new Vector3(0f, 1.02f, 0f);
            Glow(flame.gameObject);
            glow = flame.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, .66f, .34f);
            glow.range = 5f;
            torch.gameObject.SetActive(false);
        }

        private void AddLamp(Lamp lamp)
        {
            lamps.Add(lamp);
            Spot(lamp.Place + Vector3.up, 2.2f, () => !Inviting || !Dialogue.Has(Lighter) ? null
                : !lamp.Lit ? burning || Lit == 0 ? "Acender o lampião" : null
                : !burning && Lit < lamps.Count ? "Avivar a chama" : null, () => Touch(lamp), reaching: true).Thing = () => lamp.Body;
        }

        private void Touch(Lamp lamp)
        {
            fuel = 1f;
            if (!burning)
            {
                burning = true;
                blowing = warned = false;
                wind = UnityEngine.Random.Range(3f, 4.5f);
                torch.gameObject.SetActive(true);
            }
            MissionBoard.Sound("Lampiao_Acender");
            if (lamp.Lit) return;
            lamp.Lit = true;
            Show(lamp);
            MissionBurst.Sparks(lamp.Place + Vector3.up * 2f, 10);
            if (Lit < lamps.Count) return;
            burning = false;
            torch.gameObject.SetActive(false);
            Board.Win("Caminho aceso", "Do cais ao largo, ninguém chega no escuro", lamp.Place + Vector3.up * 2f);
            Follow();
        }

        private void Show(Lamp lamp)
        {
            if (lamp.Own != null) Force(lamp, lamp.Lit);
            else lamp.Flame.SetActive(lamp.Lit);
        }

        private void Force(Lamp lamp, bool? lit)
        {
            foreach (VillageNightLights group in lights) group.Force(lamp.Own, lit);
        }

        private void Burn(float dt)
        {
            wind -= dt;
            if (wind <= 0f && !warned && !blowing)
            {
                warned = true;
                wind = Warning;
                MissionBoard.Sound("Vento_Rajada");
            }
            else if (wind <= 0f && warned)
            {
                warned = false;
                blowing = true;
                wind = Gust;
            }
            else if (wind <= 0f)
            {
                blowing = false;
                wind = UnityEngine.Random.Range(3.2f, 5.2f);
            }
            bool walking = walker.GroundSpeed > .4f;
            fuel -= dt * (1f / FlameSeconds + (blowing && walking ? GustDrain : 0f));
            if (blowing && UnityEngine.Random.value < dt * 14f)
                MissionBurst.Dust(Player.position + new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(.2f, 1.6f), UnityEngine.Random.Range(-3f, 3f)), 2);

            // A vara vai na mão direita; a chama deita com o vento.
            torch.SetPositionAndRotation(Player.position + Player.right * .34f + Player.forward * .22f + Vector3.up * .95f, Player.rotation * Quaternion.Euler(14f, 0f, -8f));
            float lean = blowing ? 55f + 10f * Mathf.Sin(Time.time * 30f) : warned ? 25f : 4f * Mathf.Sin(Time.time * 9f);
            flame.rotation = Quaternion.Euler(0f, 45f, 0f) * Quaternion.Euler(lean, 0f, 0f);
            flame.localScale = Vector3.one * Mathf.Lerp(.35f, 1.25f, fuel) * (1f + .08f * Mathf.Sin(Time.time * 17f));
            glow.intensity = 1.6f * fuel;
            if (fuel > 0f) return;
            burning = blowing = warned = false;
            torch.gameObject.SetActive(false);
            MissionBoard.Sound("Negar", .6f);
            MissionBurst.Dust(Player.position + Vector3.up * 1.6f, 6);
            Dialogue.Tell("A chama apagou. Os lampiões acesos continuam: avivar em qualquer um deles.");
        }

        private void Update()
        {
            if (burning && !Board.Paused) Burn(Time.deltaTime);
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + .5f;
            // No terceiro dia, o caminho só acende pela mão de Nilo.
            if (dark != Inviting)
            {
                dark = Inviting;
                foreach (Lamp lamp in lamps)
                    if (dark) Show(lamp);
                    else if (lamp.Own != null) Force(lamp, null);
            }
            Follow();
        }

        // Próximo passo

        private void Follow()
        {
            string next = null;
            if (Campaign.Day >= 2 && Campaign.Day <= Prototype.Campaign.LastDay && !Scenes.HasPlayed(Secret))
                next = Scenes.HasPlayed("M04_Joaquim") ? "Voltar à ilhota. Joaquim sabe por que trinta não fecha a conta." : null;
            else if (Knows)
            {
                House stuck = houses.FirstOrDefault(house => house.Asked && !house.Coming && !Willing(house));
                string[] left = houses.Where(house => !house.Coming).Select(house => house.Name).ToArray();
                next = Dialogue.Has(RoomKey) ? "Devolver a chave da sala a Amélia."
                    : Dialogue.Has(CisternKey) ? "Levar a chave da cisterna a Osvaldo."
                    : Dialogue.Has(Tape) ? "Devolver a gravação a Rosa."
                    : !Inviting ? Everything ? "No terceiro dia, chamar cada casa para a mesa do largo." : "Antes da mesa, devolver o que não é seu: a chave da escola, a da cisterna, a gravação de Rosa. E ler a lista no largo."
                    : stuck != null ? stuck.Name switch
                    {
                        "Marçal" => "Pedir a Lara a gravação de Rosa.", "Faria" => "Procurar a chave da sala, num prego da parede da escola.",
                        "Seixas" => "Buscar a chave da cisterna com Cecília, ou na mesa da casa dela.", _ => "Ler a lista da mesa, no largo, e conferir os nomes riscados."
                    }
                    : left.Length > 0 ? "Chamar as casas para a mesa do largo: " + string.Join(", ", left.Take(3)) + (left.Length > 3 ? $" e mais {left.Length - 3}." : ".")
                    : Lit < lamps.Count ? Dialogue.Has(Lighter) ? "Acender os dez lampiões, do cais ao largo, antes de escurecer."
                        : Campaign.IsDead("Marina Costa") ? "Buscar o acendedor na bancada do galpão do cais." : "Pedir a Marina o acendedor para iluminar o caminho."
                    : "A mesa está posta. Esperar o pôr do sol no largo.";
            }
            Dialogue.SetLead(Lead, next);
        }

        private bool Everything => room && water && tape && listed;

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null
            : !Knows ? CompanionHints.Make("M08-joaquim", CompanionHints.Says("Lara", "O Joaquim não contou tudo. Volta lá sem pressa, ele não gosta de pressa."))
            : houses.All(house => house.Coming) ? CompanionHints.Make("M08-luz", CompanionHints.Says("Breno", "Quando o vento assobiar, para. A chama não gosta de correr."))
            : CompanionHints.Make("M08-casas", CompanionHints.Says("Lara", "Qualquer um da casa responde por ela. Se disser não, pergunta o que está faltando."),
                CompanionHints.Says("Breno", "Não conta para que serve. Só chama para comer. Isso eu sei fazer."));

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("M08: mesa completa", () =>
                {
                    room = water = tape = listed = true;
                    foreach (House house in houses) house.Coming = true;
                    Follow();
                });
                yield return ("M08: acendedor", () => Dialogue.Give(Lighter, "Acendedor", "Dez lampiões, do cais ao largo."));
            }
        }
    }

    /// <summary>Só mostra o objeto enquanto a condição vale.</summary>
    internal sealed class MissionPresence : MonoBehaviour
    {
        internal Func<bool> Seen;
        private Renderer[] parts;

        private void Awake() => parts = GetComponentsInChildren<Renderer>(true);

        private void LateUpdate()
        {
            bool seen = Seen == null || Seen();
            foreach (Renderer part in parts) part.enabled = seen;
        }
    }

    /// <summary>A lista da mesa ao lado da folha do embarque; depois de corrigida, mostra o que cada casa leva.</summary>
    internal sealed class TableScreen : MissionScreen
    {
        private static readonly (string Name, string Reply)[] Struck =
        {
            ("Tripulação do barco", "A tripulação assinou o embarque. Este risco está certo."),
            ("Ivo Batista", null),
            ("Visita de domingo", "A visita assinou e foi embora no domingo. Este risco está certo.")
        };
        private readonly FeastMission mission;
        private string reply = "Os nomes riscados foram copiados da folha do embarque. Qual deles não devia estar riscado?";

        internal TableScreen(FeastMission mission) => this.mission = mission;

        internal override void Draw(float width, float height)
        {
            var sheet = new Rect(width * .5f - 340f, 16f, 680f, height - 92f);
            Owner.ScreenSheet(width, height, sheet, mission.Listed ? "Quem vem para a mesa" : "Lista da mesa e folha do embarque");
            float y = sheet.y + 90f, x = sheet.x + 46f;
            if (mission.Listed)
            {
                foreach (FeastMission.House house in mission.Houses)
                {
                    Owner.ScreenText(new Rect(x, y, 170f, 0f), "Casa " + house.Name, small: true);
                    Owner.ScreenText(new Rect(x + 180f, y, 400f, 0f), house.Coming ? "vem, com " + house.Brings : "ainda não respondeu", small: true);
                    y += 27f;
                }
                Owner.ScreenText(new Rect(x, y, 170f, 0f), "Joaquim", small: true);
                Owner.ScreenText(new Rect(x + 180f, y, 400f, 0f), "vem, com mudas de tempero", small: true);
            }
            else
            {
                Owner.ScreenText(new Rect(x, y, 270f, 0f), "Riscados na lista da mesa", small: true);
                float right = sheet.x + 350f;
                Owner.ScreenText(new Rect(right, y, 280f, 0f), "Assinaturas do embarque", small: true);
                y += 34f;
                for (int i = 0; i < Struck.Length; i++)
                {
                    int index = i;
                    Owner.ScreenOption(new Rect(x, y, 260f, 36f), Struck[i].Name, () => Choose(index));
                    Owner.ScreenText(new Rect(right, y + 7f, 280f, 0f), Struck[i].Name + (Struck[i].Reply == null ? ": ______" : ": assinado"), small: true);
                    y += 48f;
                }
                Owner.ScreenText(new Rect(x, y + 14f, sheet.width - 92f, 0f), reply);
            }
            Owner.ScreenBack(width, sheet.yMax + 12f);
        }

        internal void Choose(int index)
        {
            if (Struck[index].Reply != null)
            {
                reply = Struck[index].Reply;
                MissionBoard.Sound("Negar", .5f);
                return;
            }
            MissionBoard.Sound("Etapa");
            mission.Settle();
            Owner.CloseScreen();
        }
    }
}
