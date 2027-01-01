using Freyja.Audio;
using UnityEngine;

namespace Freyja.Prototype
{
    // Falas, próximos passos e recompensa da missão dos caranguejos (spec 243). As regras ficam em CrabHunt.
    public sealed partial class IslandDialogue
    {
        private const string CrabLead = "caranguejos", MineLead = "mina";
        internal const string MinePlan = "PlantaMina";
        private const string Beach = "Praia";

        private bool readingPlan;
        private Texture2D planDrawing;
        private GUIStyle inventoryExamine;
        private string noticeAfterTalk;

        private CrabHunt Crabs => cinematics != null ? cinematics.Crabs : null;
        internal CrabHunt CrabMission => Crabs;
        private bool CrabsCalled => Crabs != null && Crabs.Called;
        private CrabChallenge.Stage CrabStage => Crabs != null ? Crabs.Stage : CrabChallenge.Stage.Waiting;
        private bool CrabInReach => Crabs != null && Crabs.InReach != null;

        // Com o tempo correndo, passar perto dele não pode abrir uma conversa no lugar de uma captura.
        private bool WaitingForCrabs(Resident resident) => Crabs != null && Crabs.Running && Crabs.IsBoy(resident.Name);

        private Resident CrabBoy(Resident boy)
        {
            var rules = Resources.Load<CrabHuntSettings>("CrabHunt");
            string goal = CrabHunt.Spell(rules != null ? rules.Goal : 5);
            string seconds = CrabHunt.Spell(Mathf.RoundToInt(rules != null ? rules.Seconds : 40f));
            Topic greeting = boy.Topics[0];
            return new Resident(boy.Anchor, boy.Name, boy.Portrait, boy.Greeting,
                new Topic(greeting.Question, greeting.Answer, when: () => !CrabsCalled) { Familiar = true, FollowUp = greeting.FollowUp },
                new Topic("O que você está fazendo?",
                    $"Uma corrida de caranguejo, tio! Preciso de {goal} e tenho zero. Eu conto até {seconds} e eles somem antes, porque eles roubam. " +
                    "Procura aqui na areia seca. Onde tem montinho, tem um esperando pra sair.",
                    EntryId.CrabPlea, when: () => CrabsCalled && CrabStage != CrabChallenge.Stage.Done)
                {
                    Then = () => LeadToCrabs("Pegue " + goal + " caranguejos para Tomás, na praia.")
                },
                new Topic("Eu pego os " + goal + ". Pode contar!", string.Empty,
                    when: () => Knows(EntryId.CrabPlea) && Crabs.CanStart && Crabs.Misses == 0)
                {
                    Do = () => Crabs.Begin()
                },
                new Topic("Quero tentar de novo.", string.Empty, when: () => CrabsCalled && Crabs.CanStart && Crabs.Misses > 0)
                {
                    Do = () => Crabs.Begin()
                },
                new Topic("Dá para começar agora?", "Só na praia e de dia. No escuro eles ganham sempre. Eu sei porque… Eu não sei. Eu tava dormindo.",
                    when: () => CrabsCalled && Knows(EntryId.CrabPlea) && CrabStage == CrabChallenge.Stage.Waiting && !Crabs.CanStart && !Crabs.Watched),
                new Topic("E com os policiais na praia?", "Agora não. Um deles pisou em dois montinhos sem ver. Espera eles subirem.",
                    when: () => CrabsCalled && CrabStage == CrabChallenge.Stage.Waiting && Crabs.Watched),
                new Topic("Aqui estão os " + goal + ".",
                    "Todos! Agora eu dou nome, faço a corrida e solto. Troca é troca, tio: o chapéu é seu. " +
                    "Tem um papel dobrado na fita, mas o desenho não é meu. O meu é melhor.",
                    when: () => CrabStage == CrabChallenge.Stage.Full)
                {
                    Then = () => Crabs.Deliver()
                },
                new Topic("Onde você achou o chapéu?",
                    "Na oficina quebrada, pendurado num prego. Esperei o dono até a hora do lanche. Ele não veio, aí perdeu. É a regra.",
                    EntryId.HatOrigin, when: () => CrabStage == CrabChallenge.Stage.Done))
            {
                Mood = BoyMood
            };
        }

        private string BoyMood() => !CrabsCalled ? null : CrabStage switch
        {
            CrabChallenge.Stage.Full => "Um, dois, três, dois… Conta você, tio. Eles ficam trocando de lugar!",
            CrabChallenge.Stage.Done => "Ganhou o menor de todos! Eu tinha apostado no maior, aí eu mudei a aposta. Soltei ele por último, pra ele saber que ganhou.",
            _ => Crabs.Misses > 0 ? "Escaparam? Comigo nunca. Quer dizer, só todas as vezes. Eles se enterram bem na hora, tio." : "Shhh, tio! Pisa devagar. Eles escutam com o pé. E têm um monte de pé."
        };

        private Topic WhereIsTheBoy() => new Topic("Onde está Tomás?",
            "Na praia, de chapéu, atrás de caranguejo. Disse que era lição de casa. Quem passa a lição sou eu. Eu não passei caranguejo.",
            when: () => CrabsCalled && !Knows(EntryId.CrabPlea))
        {
            Then = () =>
            {
                NamePlace(Beach);
                LeadToCrabs("Procure Tomás na praia.");
            }
        };

        private void LeadToCrabs(string text)
        {
            CloseLead(CrabLead);
            if (text != null) AddLead(CrabLead, text);
        }

        /// <summary>A quinta captura entrou a tempo.</summary>
        internal void CrabsGathered()
        {
            LeadToCrabs("Leve os caranguejos a Tomás, na praia.");
            // Este aviso diz mais do que o do caderno.
            pendingNotebookNotice = false;
            Announce("Pegou todos! Volte a Tomás.");
        }

        /// <param name="found">Achado na praia, sem conversa.</param>
        internal void ReceiveHat(bool found = false)
        {
            if (inventory != null) inventory.Give(CrabHunt.HatId, CrabHunt.HatName, ItemOrigin);
            LeadToCrabs("Examine o chapéu de palha no inventário.");
            if (found) Tell("Guardado: " + CrabHunt.HatName + ". Tem um papel dobrado na fita.");
            else noticeAfterTalk = "Recebido: " + CrabHunt.HatName;
        }

        internal void CloseMineLead() => CloseLead(MineLead);

        private void ExamineHat()
        {
            OpenPlan();
            if (!RegisterObservedClue(MinePlan, "Papel na fita do chapéu", FindNearestLandmark(player.position).Name,
                    "“Planta dos Mineiros”: galerias em dois níveis. A entrada fica na encosta. Junto dos vagonetes alguém marcou “alavanca da luz”. Um trecho está sem levantamento.")) return;
            NamePlace(Mine);
            LeadToCrabs(null);
            if (Crabs == null || !Crabs.MineVisited) AddLead(MineLead, "Procure a entrada da mina na encosta.");
        }

        private void OpenPlan()
        {
            readingPlan = true;
            screenFocus.Reset();
            FreyjaAudio.Play("Mapa_Desdobrar", AudioBus.Interface, .7f);
        }

        private void ClosePlan()
        {
            readingPlan = false;
            RestoreInventoryFocus();
        }

        private void DrawExamine(Rect area, bool focused)
        {
            inventoryExamine ??= new GUIStyle(inventoryBack) { fontSize = 17, padding = new RectOffset() };
            GUI.Label(area, "Examinar", inventoryExamine);
            if (focused) IslandUiArt.Frame(area, IslandUiArt.Blue);
        }

        private void DrawPlan(float width, float height)
        {
            InitializeNotebookStyles();
            if (planDrawing == null) planDrawing = IslandUiArt.Image("PlantaDosMineiros");
            Fill(new Rect(0f, 0f, width, height), new Color(.03f, .05f, .065f, .82f));
            const float footer = 46f, margin = 22f;
            var room = new Rect(margin, margin, width - margin * 2f, height - margin * 2f - footer);
            if (planDrawing != null) GUI.DrawTexture(room, planDrawing, ScaleMode.ScaleToFit);
            var back = new Rect(width * .5f - 90f, room.yMax + 10f, 180f, 34f);
            PaperOption(back, "‹  Voltar", false, ClosePlan);
            KeyGlyph.Draw(new Vector2(back.xMax - 10f - KeyGlyph.Width(IslandInput.Button.Back, 22f), back.y + 6f), 22f,
                IslandInput.Button.Back);
        }
    }
}
