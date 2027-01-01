using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// Vara e garrafa (spec 245, etapa 4): Vítor ou André empresta a vara, e na ponta do píer Nilo tira do mar uma
    /// garrafa com um bilhete. A boia treme antes de afundar: quem puxa cedo só recolhe a linha. Opcional, em qualquer dia.
    /// </summary>
    internal sealed class FishingMission : CampaignMission
    {
        internal const string Rod = "Vara_De_Pesca", Bottle = "Garrafa";
        private const string Lead = "Pesca", Father = "Vítor Gomes", Son = "André Gomes";
        private const float ThrowSeconds = 1.25f, Release = .55f, SinkSeconds = 1.5f, PullSeconds = .9f, RodLength = 1.68f, FloatScale = 2.2f;

        private static readonly Vector3 Place = new Vector3(363.02f, 1.52f, -60.45f), Water = new Vector3(364.4f, .03f, -63.9f);
        /// <summary>O suporte de varas, no térreo da casa dos Gomes.</summary>
        private static readonly Vector3 Rack = new Vector3(390.0f, 3.06f, -41.6f);

        internal enum Phase { Idle, Throwing, Waiting, Nibbling, Sinking, Pulling }

        private readonly List<Renderer> hidden = new List<Renderer>();
        private CaisPlayerController walker;
        private CinematicActor angler;
        private Animator body;
        private GameObject bucket, floating, bottle, spare;
        private Transform rod, hand;
        private LineRenderer line;
        private bool asked, missing, caught, hooked;
        private float since, next;
        private int nibbles;

        internal Phase Now { get; private set; }
        internal override bool Running => Now != Phase.Idle;

        internal override MissionMeter? Meter => Now switch
        {
            Phase.Idle => null,
            Phase.Sinking => new MissionMeter("Item_" + Rod, "Puxe!", share: 1f - since / SinkSeconds),
            Phase.Pulling => new MissionMeter("Item_" + Rod, hooked ? "Pesado demais para um peixe" : "Só água"),
            _ => new MissionMeter("Item_" + Rod, "Espere a boia sumir")
        };

        // No epílogo o píer é da travessia.
        private bool Open => Dialogue.OnlyLead == null;
        private bool Lending => Open && !caught && !Dialogue.Has(Rod);

        protected override void Prepare()
        {
            walker = Player.GetComponent<CaisPlayerController>();
            bucket = Put("Balde", Ground(Place), 20f, null, .8f);
            MissionSpot cast = Spot(() => bucket.transform.position, 2.4f, () => !Open || caught || Running ? null
                : Dialogue.Has(Rod) ? "Lançar a linha" : "Examinar o balde de pesca", Approach, reaching: true);
            cast.Thing = () => bucket.transform;
            // Vale desde o lançamento, para o botão não abrir conversa com quem está ao lado.
            Spot(() => Player.position, 1f, () => Running ? "Puxar a linha" : null, Pull, reaching: true).Once = true;
            MissionSpot found = Spot(() => bottle != null ? bottle.transform.position : Vector3.down * 900f, 2.4f, () => bottle != null ? "Pegar a garrafa" : null, PickUp, reaching: true);
            found.Once = true;
            found.Thing = () => bottle != null ? bottle.transform : null;
            Dialogue.Examinable(Bottle, () => Dialogue.OpenScreen(Letter()));

            Talk(Father, "O que dá para pescar do píer?",
                "Da ponta, de tudo. Isca ajuda. Calar a boca ajuda mais.", when: () => Lending, then: () => asked = true);
            Talk(Son, "Dá para pescar sem barco?",
                "Da ponta do píer, dá. Meu pai prefere assim, que não precisa conversar. Eu prefiro o peixe já limpo, amigo.", when: () => Lending, then: () => asked = true);
            Talk(Father, "Me empresta a vara?",
                "Leva a minha. Espera a boia afundar de vez. Quem puxa no primeiro toque puxa água. Você tem cara de primeiro toque, marinheiro.", when: () => Lending && asked, then: Borrow);
            Talk(Son, "Você tem uma vara sobrando?",
                "Pega a minha. Quando a boia treme, é peixe pensando. Quando some, puxa. Meu pai diria isso em uma palavra.", when: () => Lending && asked, then: Borrow);
            spare = Kept(Rod, "Vara de pesca", "Pegar a vara emprestada", Rack, 0f, "Vara emprestada. A ponta do píer é o lugar.", () => Lending && (asked || missing), () => false, Follow);
            spare.transform.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            Talk(Father, "Trouxe a vara de volta.", "Seca e inteira. Hm.", when: () => caught && Dialogue.Has(Rod), then: GiveBack);
            Talk(Son, "Trouxe a vara de volta.", "Obrigado, amigo. Vou enrolar a linha agora, antes que meu pai venha refazer os nós e dizer que não refez.", when: () => caught && Dialogue.Has(Rod), then: GiveBack);
        }

        private void Borrow()
        {
            if (Dialogue.Has(Rod)) return;
            Dialogue.Give(Rod, "Vara de pesca", "Vara emprestada. A ponta do píer é o lugar.");
            MissionBoard.Sound("Bolsa");
            Follow();
        }

        private void GiveBack()
        {
            Dialogue.Take(Rod);
            spare.SetActive(true);
            MissionBoard.Sound("Bolsa");
        }

        private void Follow() => Dialogue.SetLead(Lead, caught
            ? Dialogue.Has(Bottle) && !Shown ? "Mostrar o bilhete da garrafa a quem vive do mar." : null
            : Dialogue.Has(Rod) ? "Pescar na ponta do píer com a vara emprestada."
            : missing ? "Pedir uma vara a Vítor ou André, no cais, ou buscar na casa dos Gomes." : null);

        /// <summary>O bilhete da garrafa já chegou a quem pesca.</summary>
        internal bool Told => Shown;

        private bool Shown => Dialogue.HasEntry(ItemReactions.RecordOf(Bottle, Father)) || Dialogue.HasEntry(ItemReactions.RecordOf(Bottle, Son));

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null
            : caught ? CompanionHints.Make("245-bilhete", CompanionHints.Says("Lara", "O Vítor e o André vivem do mar. Mostra o bilhete e repara na cara deles."),
                CompanionHints.Says("Lara", "Quem escreveu não pediu socorro. Só avisou. Isso é pior."),
                CompanionHints.Says("Breno", "Remar a manhã toda e não sair do lugar. Tô com dó do braço de um desconhecido."))
            : Dialogue.Has(Rod) ? CompanionHints.Make("245-pesca", CompanionHints.Says("Breno", "Na ponta do píer, Nilão. E só puxa quando a boia sumir. Pensa no jantar."),
                CompanionHints.Says("Breno", "Boia tremendo ainda não é nada. Segura. Segura! Eu que não aguento."),
                CompanionHints.Says("Lara", "Vara emprestada a gente devolve. Limpa, de preferência."))
            : CompanionHints.Make("245-vara", CompanionHints.Says("Breno", "O Vítor e o André pescam. Um deles tem vara. E peixe. Pergunta do peixe."),
                CompanionHints.Says("Lara", "Balde e isca na ponta do píer. Alguém pesca ali. Pelo cheiro, todo dia."));

        // A linha na água

        private void Approach()
        {
            if (!Dialogue.Has(Rod))
            {
                missing = true;
                Follow();
                Dialogue.Tell("Balde, isca e linha molhada. Falta uma vara.");
                return;
            }
            Cast();
        }

        private void Cast()
        {
            var kit = Resources.Load<FishingKit>("Missions/Pesca");
            Animator model = Dialogue.ResidentModel("Nilo") ?? Player.GetComponentInChildren<Animator>();
            Vector3 way = Vector3.ProjectOnPlane(Water - Player.position, Vector3.up);
            angler = CinematicTake.Clone(model, Player.position, Quaternion.LookRotation(way).eulerAngles.y, "Nilo", true);
            body = angler.GetComponentInChildren<Animator>();
            hand = body.GetBoneTransform(HumanBodyBones.RightHand);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                if (part.forceRenderingOff) continue;
                part.forceRenderingOff = true;
                hidden.Add(part);
            }
            if (kit != null) angler.Gesture(kit.Throw, false, 0f);

            rod = new GameObject("Vara na mão").transform;
            Put(Rod, Vector3.zero, 0f, rod);
            floating = Put("Boia_De_Linha", Player.position, 0f, null, FloatScale);
            line = new GameObject("Linha").AddComponent<LineRenderer>();
            line.sharedMaterial = MissionBurst.Foam;
            line.widthMultiplier = .014f;
            line.positionCount = 9;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hooked = false;
            nibbles = UnityEngine.Random.Range(1, 4);
            walker.ControlEnabled = false;
            Enter(Phase.Throwing);
            MissionBoard.Sound("Remada", .35f);
        }

        private void Enter(Phase phase)
        {
            Now = phase;
            since = 0f;
            if (phase == Phase.Waiting) next = UnityEngine.Random.Range(1.3f, 2.8f);
        }

        private void Pull()
        {
            if (Now is not (Phase.Waiting or Phase.Nibbling or Phase.Sinking)) return;
            hooked = Now == Phase.Sinking;
            Enter(Phase.Pulling);
            MissionBurst.Splash(Water, hooked ? 22 : 8);
            MissionBoard.Sound(hooked ? "Remada" : "Negar", .6f);
        }

        private void Update()
        {
            if (Dialogue.HasLead(Lead) && caught && Shown) Follow();
            if (Now == Phase.Idle || Board.Paused) return;
            // Voltar de um menu devolve o controle a Nilo.
            walker.ControlEnabled = false;
            since += Time.deltaTime;
            switch (Now)
            {
                case Phase.Throwing when since >= ThrowSeconds:
                    MissionBurst.Splash(Water, 8);
                    MissionBoard.Sound("Remada", .3f);
                    var kit = Resources.Load<FishingKit>("Missions/Pesca");
                    if (kit != null) angler.Gesture(kit.Hold, true, 100000f);
                    Enter(Phase.Waiting);
                    break;
                case Phase.Waiting when since >= next:
                    if (nibbles-- > 0)
                    {
                        Enter(Phase.Nibbling);
                        MissionBurst.Splash(Water, 3);
                    }
                    else
                    {
                        Enter(Phase.Sinking);
                        MissionBurst.Splash(Water, 14);
                        MissionBoard.Sound("Remada", .8f);
                    }
                    break;
                case Phase.Nibbling when since >= .55f:
                    Enter(Phase.Waiting);
                    break;
                case Phase.Sinking when since >= SinkSeconds:
                    // Passou da hora: a boia volta e morde de novo.
                    nibbles = UnityEngine.Random.Range(1, 3);
                    Enter(Phase.Waiting);
                    break;
                case Phase.Pulling when since >= PullSeconds:
                    Land();
                    break;
            }
        }

        private void Land()
        {
            bool found = hooked;
            Stop();
            if (!found)
            {
                Dialogue.Tell("Cedo demais. A linha voltou vazia.");
                return;
            }
            caught = true;
            DropBottle();
            MissionBoard.Sound("Barco_Bater", .35f);
            MissionBurst.Splash(bottle.transform.position, 8);
            Board.Win("Não era peixe", "Uma garrafa fechada, com papel dentro", bottle.transform.position);
            Follow();
        }

        // A garrafa cai no meio das tábuas, ao lado de Nilo.
        private Vector3 Deck => Ground(new Vector3(363.6f, Player.position.y, Mathf.Clamp(Player.position.z + .8f, -61f, -58.5f)));

        private void DropBottle()
        {
            bottle = Put(Bottle, Deck + Vector3.up * .07f, 0f);
            bottle.transform.rotation = Quaternion.Euler(0f, 65f, 0f) * Quaternion.Euler(90f, 0f, 0f) * bottle.transform.rotation;
        }

        internal override void Capture(SavedPage page)
        {
            page.Write("perguntou", asked);
            page.Write("falta", missing);
            page.Write("pescou", caught);
        }

        /// <summary>A garrafa que ficou nas tábuas continua lá.</summary>
        internal override void Restore(SavedPage page)
        {
            asked = page.Is("perguntou");
            missing = page.Is("falta");
            caught = page.Is("pescou");
            if (caught && !Dialogue.HasEntry(Bottle)) DropBottle();
        }

        private void PickUp()
        {
            Destroy(bottle);
            bottle = null;
            MissionBoard.Sound("Bolsa");
            Dialogue.Give(Bottle, "Garrafa com bilhete");
            Dialogue.Note(Bottle, false, "Bilhete da garrafa", "Ponta do píer", "“" + First + " " + Second + "” Sem assinatura.");
            Follow();
            Dialogue.OpenScreen(Letter());
        }

        private const string First = "Remei a manhã inteira e cheguei ao píer de onde saí.",
            Second = "Se isto chegar a alguém, o mar só não deixa passar gente.";

        private static PaperScreen Letter() => new PaperScreen("Bilhete da garrafa", "Sem assinatura.", First, Second);

        // Vara, boia e linha seguem a mão depois da animação.
        private void LateUpdate()
        {
            if (Now == Phase.Idle || hand == null) return;
            float pitch = Now switch
            {
                Phase.Throwing => since < Release ? Mathf.Lerp(20f, -48f, Smooth(since / (Release * .7f)))
                    : Mathf.Lerp(-48f, 52f, Smooth((since - Release) / .22f)),
                Phase.Nibbling => 52f + 5f * Mathf.Abs(Mathf.Sin(since * 17f)),
                Phase.Sinking => 63f + 2f * Mathf.Sin(since * 40f),
                Phase.Pulling => Mathf.Lerp(63f, -12f, Smooth(since / (PullSeconds * .6f))),
                _ => 52f
            };
            rod.SetPositionAndRotation(hand.position, Quaternion.Euler(pitch, angler.transform.eulerAngles.y, 0f));
            Vector3 tip = rod.position + rod.up * RodLength, at = Water + Vector3.up * (.025f * Mathf.Sin(Time.time * 2.1f));
            float slack = .35f;
            switch (Now)
            {
                case Phase.Throwing:
                    float flight = Mathf.Clamp01((since - Release) / (ThrowSeconds - Release));
                    at = Vector3.Lerp(tip + Vector3.down * .4f, Water, flight) + Vector3.up * (1.3f * Mathf.Sin(flight * Mathf.PI));
                    slack = .1f;
                    break;
                case Phase.Nibbling:
                    at += Vector3.down * (.1f * Mathf.Abs(Mathf.Sin(since * 17f)));
                    break;
                case Phase.Sinking:
                    at += Vector3.down * Mathf.Min(.45f, since * 3f);
                    slack = 0f;
                    break;
                case Phase.Pulling:
                    float back = Smooth(since / PullSeconds);
                    at = Vector3.Lerp(Water, hooked ? Deck : tip + Vector3.down * .5f, back) + Vector3.up * ((hooked ? 2f : .8f) * Mathf.Sin(back * Mathf.PI));
                    slack = .05f;
                    break;
            }
            floating.transform.position = at;
            if (hooked && bottle == null)
            {
                bottle = Put(Bottle, at, 0f);
                bottle.name = "Garrafa na linha";
            }
            if (hooked) bottle.transform.SetPositionAndRotation(at + Vector3.down * .42f, Quaternion.Euler(0f, since * 300f, 0f) * Quaternion.Euler(20f, 0f, 0f));
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = i / (line.positionCount - 1f);
                line.SetPosition(i, Vector3.Lerp(tip, at + Vector3.up * (.16f * FloatScale), t) + Vector3.down * (slack * 4f * t * (1f - t)));
            }
        }

        private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, t);

        private void Stop()
        {
            if (Now == Phase.Idle) return;
            if (hooked && bottle != null)
            {
                Destroy(bottle);
                bottle = null;
            }
            Now = Phase.Idle;
            hooked = false;
            foreach (GameObject thing in new[] { angler.gameObject, rod.gameObject, floating, line.gameObject }) Destroy(thing);
            foreach (Renderer part in hidden.Where(part => part != null)) part.forceRenderingOff = false;
            hidden.Clear();
            walker.ControlEnabled = true;
        }

        private void OnDisable() => Stop();

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("245: vara na mão, na ponta do píer", () =>
                {
                    Borrow();
                    Board.Session.Relocate(new Vector3(363.6f, 1.52f, -60.4f), Quaternion.Euler(0f, 200f, 0f), new Bounds(Place, Vector3.one * 2000f));
                });
            }
        }
    }
}
