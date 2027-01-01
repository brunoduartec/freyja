using Freyja.Prototype.Missions;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue
    {
        private enum NotebookView { Questions, Facts, Testimony, Hypotheses, Faces, Map }

        private const float NotebookOpeningSeconds = 0.45f;
        private double notebookOpenedAt;
        private float NotebookOpening => Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - notebookOpenedAt)
            / NotebookOpeningSeconds);

        private sealed class NotebookEntry
        {
            public readonly string Id, Title, Source, Location, Content, Time;
            /// <summary>Linha de baixo na lista: pessoa, lugar e dia. A hora fica na página do registro.</summary>
            public readonly string Summary;
            public readonly string Metadata, Origin;
            public readonly EntryKind Kind;

            public NotebookEntry(string id, EntryKind kind, string source, string location, string content, string time)
            {
                Id = id;
                Title = NotebookTitles.Of(id, source);
                Kind = kind;
                Source = source;
                Location = location;
                Content = content;
                Time = time;
                bool spoken = kind == EntryKind.Depoimento;
                Summary = (spoken ? source + " · " : "") + location + " · " + time.Split(" · ")[0];
                Metadata = location + " · " + time;
                Origin = spoken ? "Depoimento de " + source : Title == source ? "Fato observado" : "Fato observado · " + source;
            }
        }

        private readonly List<NotebookEntry> notebook = new();
        private static readonly string[] ViewLabels = { "Perguntas", "Fatos", "Depoimentos", "Hipóteses", "Rostos", "Mapa" };
        private static readonly Color PaperLight = new Color32(246, 232, 201, 255);
        private static readonly Color PaperInk = new Color32(39, 48, 52, 255);
        private static readonly Color BlueInk = new Color32(43, 76, 93, 255);

        private CoastalDayNight clock;
        private NpcWorldRuntimeDriver calendar;
        private NotebookView notebookView;
        private NotebookEntry selectedEntry, pinnedEntry;
        private bool choosingEvidence;
        private const string HypothesisField = "hipótese";
        private static readonly Color FocusWash = new Color32(190, 204, 206, 255);
        private static readonly Color PaperFill = new Color32(224, 208, 175, 255);
        private static readonly Color RuledInk = new Color32(62, 108, 142, 70);
        private string hypothesis = string.Empty;
        // O que as missões deixam no ar. A resposta é de quem joga.
        private readonly List<string> wondered = new();
        private bool typing;
        private int typingSince;
        private GUIStyle hypothesisField;
        private Vector2 notebookScroll, detailScroll, evidenceScroll;
        private GUIStyle paperTitle, paperBody, paperHeading, paperSmall, paperButton, paperSelected, paperTab, paperTabSelected;
        private readonly Rect[] tabs = new Rect[ViewLabels.Length];
        private float caretHeight;
        private bool caretPlaced;

        public bool RegisterObservedClue(string id, string source, string location, string content) =>
            RegisterEntry(id, EntryKind.Observação, source, location, content);

        internal void RegisterRescue()
        {
            RegisterObservedClue(nameof(EntryId.RescueCount), "Desembarque de Breno", "Cais",
                "Com Breno no barco, Artur disse “trinta e dois”. Tentou barrá-lo. Quando o pé de Breno tocou a madeira, disse “trinta e três”.");
            if (RegisterEntry(nameof(EntryId.SunsetWarning), EntryKind.Depoimento, "Artur Marçal", "Cais",
                "Então hoje, quando o sol baixar, alguém aqui vai morrer."))
                MeetPerson("Artur Marçal", "Cais", "Cais");
        }

        /// <summary>O que os três viram do barco antes de o galo cantar (spec 255). Fica no caderno mesmo com a abertura pulada.</summary>
        internal void RegisterArrivalDeath() => RegisterObservedClue("MorteNaChegada", "Do convés, antes de clarear", "Cais",
            "Ainda no barco, ouvimos um grito. Sob o lampião, um homem recuou. Um vulto o alcançou e o homem caiu. O vulto virou para o mar. Quando olhei de novo, já tinha sumido.");

        private string NotebookTime
        {
            get
            {
                int day = calendar != null ? calendar.CurrentGameTime?.AbsoluteDay ?? 1 : 1;
                int minute = clock != null ? Mathf.FloorToInt(clock.Hour * 60f) : -1;
                return minute >= 0 ? $"Dia {day} · {minute / 60:00}:{minute % 60:00}" : $"Dia {day}";
            }
        }

        private bool RegisterEntry(string id, EntryKind kind, string source, string location, string content)
        {
            if (string.IsNullOrWhiteSpace(id) || notebook.Exists(entry => entry.Id == id))
                return false;

            notebook.Add(new NotebookEntry(id, kind, source, location, content, NotebookTime));
            if (id == "E01") NoticeRead = true;
            pendingNotebookNotice = true;
            return true;
        }

        // Próximos passos deixados por cinematics puladas (spec 230) ou por pistas lidas (231), pelo id da origem.
        private readonly List<(string Scene, string Text)> leads = new();

        internal void AddLead(string scene, string text)
        {
            if (string.IsNullOrWhiteSpace(text) || leads.Exists(lead => lead.Scene == scene)) return;
            leads.Add((scene, text));
            NameCited(text);
            pendingNotebookNotice = true;
        }

        /// <summary>Lê um papel do mundo: registra o fato e troca o próximo passo da cena pelo da pista.</summary>
        internal void RegisterReading(ReadableClue clue)
        {
            if (!string.IsNullOrEmpty(clue.Scene)) CloseLead(clue.Scene);
            if (clue.Scene == LunchErrand.Scene) CloseLead("TiraAzul");
            bool answered = clue.Id == "E15" && (Knows(EntryId.CaioLizard) || Knows(EntryId.LizardInHand));
            if (RegisterObservedClue(clue.Id, clue.Source, clue.Location, clue.Fact) && !answered) AddLead(clue.Id, clue.Lead);
        }

        private const string LizardLead = "lagarto", GardenLead = "lagarto-horta";

        /// <summary>O lagarto subiu na mão de Nilo (spec 236).</summary>
        /// <param name="withCaio">Caio estava ao lado e falou.</param>
        internal void RegisterLizard(bool withCaio)
        {
            CloseLead("E15");
            CloseLead(GardenLead);
            RegisterEntry(EntryId.LizardInHand.ToString(), EntryKind.Observação, "Lagarto rosa", "Horta",
                "O lagarto rosa subiu na minha mão.");
            if (withCaio)
            {
                RegisterEntry(EntryId.CaioNotMine.ToString(), EntryKind.Depoimento, "Caio Marçal", "Horta",
                    "Ele não é meu. Dizem que ele só sossega na mão certa.");
                MeetPerson("Caio Marçal", "Horta", "Horta");
            }
            AddLead(LizardLead, "Descubra quem precisa do lagarto.");
        }

        private const string CampaignLead = "campanha";

        internal void OpenCampaignLead(string text)
        {
            CloseCampaignLeads();
            if (text != null) AddLead(CampaignLead, text);
        }

        /// <summary>O possuído do dia foi curado: a busca acabou.</summary>
        internal void CloseCampaignLeads()
        {
            foreach (string lead in new[] { CampaignLead, LizardLead, GardenLead, "E15" }) CloseLead(lead);
        }

        /// <summary>A vila se sentou à mesa: o pedido de Joaquim (C16) foi cumprido.</summary>
        internal void CloseFeastLead() => CloseLead("C16");

        /// <summary>Peças do caderno que o jogador pode apontar ao entregar o lagarto.</summary>
        internal IReadOnlyList<string> NotebookPieces() => notebook.ConvertAll(entry => entry.Source + ": " + entry.Content);

        /// <summary>As mesmas peças, com a origem separada do texto, para julgar a entrega.</summary>
        internal IReadOnlyList<(string Source, string Id)> NotebookPieceSources() =>
            notebook.ConvertAll(entry => (entry.Source, entry.Id));

        /// <summary>Como a entrega terminou: prova, palpite ou erro (spec 245).</summary>
        internal void RegisterDelivery(int day, string resident, bool cured, bool sustained)
        {
            if (!cured) accusations.Fall(day, resident);
            RegisterEntry(
            "entrega_" + day + "_" + resident, EntryKind.Observação, resident, "Vila",
            cured ? (sustained ? "O lagarto sossegou na mão de " + resident + ". As peças que apontei sustentavam a escolha."
                    : "O lagarto sossegou na mão de " + resident + ". Acertei, mas foi palpite: as peças não bastavam.")
                : "O lagarto fugiu da mão de " + resident + ". Perdi mais de uma hora procurando de novo.");
        }

        internal void RegisterDeath(string victim, int day) => RegisterEntry("morte_" + day, EntryKind.Observação, victim,
            "Vila", victim + " morreu ao pôr do sol.");

        /// <summary>O que uma cena deixa escrito, vista ou pulada (spec 237).</summary>
        internal void RegisterScene(Cinematics.CinematicScript.Record note)
        {
            RegisterEntry(note.Id, note.Testimony ? EntryKind.Depoimento : EntryKind.Observação, note.Source, note.Location, note.Text);
            if (note.Testimony && FindResident(note.Source) != null) MeetPerson(note.Source, note.Location, note.Location);
            if (note.Id != "TiraAzul" || !(Knows(EntryId.IvoDeparture) || HasEntry("M01_Tira") || HasEntry("E01b")))
                AddLead(note.Id, note.Lead);
        }

        /// <summary>Onde o lagarto amanhece a partir do segundo dia, como em <see cref="CampaignDirector"/>.</summary>
        internal static string LizardHaunt(int day) => day == 2 ? "perto da cisterna" : "a horta das casas altas, a leste do salão";

        /// <param name="elsewhere">Depois do primeiro dia ele não volta à horta de Mauro.</param>
        internal void LoseLizard(bool elsewhere = false)
        {
            CloseLead(LizardLead);
            string refuge = elsewhere ? LizardHaunt(StoryDay) : null;
            AddLead(GardenLead, elsewhere ? $"O lagarto fugiu para {refuge}. Busque-o durante o dia."
                : "O lagarto voltou à horta de Mauro. Busque-o durante o dia.");
            // Este aviso diz mais do que o do caderno.
            pendingNotebookNotice = false;
            Announce(elsewhere ? $"O lagarto fugiu para {refuge}." : "O lagarto fugiu de volta à horta.");
        }

        internal void CloseLead(string scene) => leads.RemoveAll(lead => lead.Scene == scene);

        private void OpenEvidencePicker()
        {
            choosingEvidence = true;
            evidenceScroll = Vector2.zero;
            screenFocus.Reset();
        }

        private void CloseEvidencePicker()
        {
            choosingEvidence = false;
            IslandInput.IgnoreHeldDirection();
        }

        internal const string NoticeReaction = "Fala baixo, seu Nilo. Esse visto é meu. Eu marquei quando entreguei o aviso ao Ivo. Tecnicamente, ele não assinou nada.";
        internal const string LuanaReaction = "Quem disse que ele assinou? Eu conheço a letra do meu pai. Aquele visto é do Nuno.";
        internal bool KnowsNoticeAuthor => HasEntry("E05") || HasEntry("VistoLuana");

        private string ReactionTo(NotebookEntry entry, out string record)
        {
            record = null;
            if (speaker.Name == "Nuno Pires" && entry.Id == "E01")
            {
                record = "E05";
                return NoticeReaction;
            }
            if (speaker.Name == "Luana Batista" && entry.Id is "E01" or "E05")
            {
                record = "VistoLuana";
                return LuanaReaction;
            }
            if (Subdued(speaker.Name) && StoryDay == 1 && Strange(speaker.Name, entry.Id) is { } strange) return strange;
            if (speaker.Name == "Artur Marçal" && Campaign.Possessed(1) != speaker.Name) return ArturHimself(entry.Id, StoryDay > Campaign.LastDay);
            if (speaker.Name == "Artur Marçal") return ArturOn(entry.Id, Today(1) && !Cured(1), StoryDay > Campaign.LastDay);
            return (speaker.Name, entry.Id) switch
            {
                ("Nuno Pires", "E29") => "Eu vi o Ivo receber o papel. Escrevi “recebeu”. “Aceitou” eu não ouvi, e não tem coluna pra isso.",
                ("Nuno Pires", "BoatDelay") => "Ela me pediu um dia. Fiquei a noite procurando no livro uma regra que deixasse. Tem regra até pra galinha a bordo, seu Nilo. Pra isso, não.",
                ("Luana Batista", "IvoLunch") => "Três degraus? Quem disse? Ele? Pra mim ele só admitiu um!",
                ("Helena Batista", "BlueRibbon" or "TiraAzul") => "Cada ponto daquela camisa fui eu que dei, Nilo! Menos a tira. A tira eu não costurei. E ninguém teve coragem de me pedir.",
                ("Ivo Batista", "BoatDelay") => "Ela pediu isso por mim? Pro Nuno? Olha ali, uma pedra… Não. Não tem pedra nenhuma. Eu não sabia.",
                ("Rosa Marçal", "E11") => "A letra é do Artur. Até aí, criatura, normal, ele escreve até em papel de peixe. O que eu não engulo é esse risco no nome do nosso filho.",
                ("Caio Marçal", "RosaGarden") => "A mãe sabe onde eu vou? Achei que era segredo, cara. … Eu ia pra lá com meu pai.",
                ("Caio Marçal", "E11") => "Olha como ele apertou o lápis no meu nome, cara. Marcou até do outro lado. Nos outros nem apertou tanto.",
                ("Rosa Marçal", "CaioTired") => "Cansado. Ele disse cansado? Esse menino mente igual ao pai: olhando pro nó. Vai lá e pergunta de novo, criatura.",
                ("Rosa Marçal", "DalvaOnRosa") when Campaign.Possessed(1) != "Artur Marçal" => "Eu não dei bom-dia pra Dalva? Então hoje a ilha inteira já sabe. Eu tava escondendo a mão, criatura. Cortei no escuro. Não conta. Segura essa ponta.",
                ("Rosa Marçal", "DalvaOnRosa") => "Eu não dei bom-dia pra Dalva? Então hoje a ilha inteira já sabe. Tô com a cabeça no Artur, criatura. Segura essa ponta.",
                ("Nuno Pires", "NunoNumbers") => "Eu chamei a Rita de L1? Alto? Tecnicamente, é o que tá na etiqueta da entrega. … Vou pedir desculpa. Por escrito, seu Nilo.",
                ("Lídia Pires", "NunoNumbers") when Campaign.Possessed(1) == "Nuno Pires" => "Primeiro, isso é antigo. Segundo, o resto não é. Me pergunta do resto. Baixo, que a Bia escuta.",
                ("Rita Nogueira", "LuanaOnRita") => "Ela viu? Então anota aí que eu sento onde eu quiser. É uma lista. Se for pra alguém ler, eu aviso antes.",
                ("Nuno Pires", "BiaOnNuno") => "Ela desenhou o sapato? … Tecnicamente, seu Nilo, aquilo é um rascunho.",
                ("Lídia Pires", "NunoNumbers") => "Primeiro, ele faz isso desde que pegou as listas. Segundo, estranho seria ele acertar o nome da Rita.",
                ("Dalva Seixas", "CaioOnRosa") when Campaign.Possessed(1) == "Rosa Marçal" => "Moço? O próprio filho? Ai, meu anjo. Essa eu não conto pra ninguém. … Pra quase ninguém.",
                ("Dalva Seixas", "CaioOnRosa") => "Então não era comigo? Ai, meu anjo. Eu já contei em três portas que ela tava de mal. Vou ter que passar em todas de novo.",
                ("Ivo Batista", "C11") => "Com a minha voz? E era boa, pelo menos? … Eu não brinco com isso, menino. Quem tava lá dentro?",
                ("Osvaldo Seixas", "C11" or "M05_Voz") => "Shh. Voz engana. Martelo, não. O martelo dele tava na escada.",
                ("Sara Faria", "DudaOnSara") => "A Duda reparou? Muito bem, Duda. Eu… mandei a turma sair porque não queria que eles ouvissem a Luana.",
                ("Helena Batista", "M05_Etiqueta") => "Ela riscou o próprio nome? Fui eu que escolhi esse nome! Briguei nove meses por ele!",
                ("Elisa Neves", "DudaOnMauro") => "Nem com a abobrinha? Então a bronca pegou. Leva esse pão pra ele, meu filho. E esse. Quem come não emburra.",
                ("Mauro Neves", "ElisaOnMauro") => "Ela contou? Tudo bem. Imagina. Eu só tô mastigando, chefe. Desde cedo.",
                ("Luana Batista", "OsvaldoOnIvo") => "Uma batida? Quem contou? O Osvaldo? Esse homem ouve goteira que não existe. … Uma só? Tem certeza?",
                ("Helena Batista", "C13") => "Que mala? Quem fez mala? Eu não fiz! As camisas dele ainda tão aqui, Nilo, esperando botão!",
                ("Lara", "RescueCount") => "Trinta e dois. Foi o que eu ouvi antes de o Breno pisar na madeira. Eu tenho ouvido, gênio. Você tem lápis.",
                ("Breno", "RescueCount") => "Olha a hora em que ele mudou a conta! Eu ainda tava com um pé na água. Meio Breno já contou como um inteiro.",
                ("Rita Nogueira", "M03_Luana") => "Eu tava servindo o café. Todo mundo ainda tava na sala? Tem certeza? Quer que eu anote que você tem certeza?",
                ("Cecília Moura", "M03_Luana") => "Perguntei à sala inteira quem era contra. Fica registrado. Ao Ivo, olhando para ele, eu não perguntei. Isso também fica registrado.",
                ("Cecília Moura", "M03_Rita") => "As duas xícaras ficaram cheias? E eu dei a reunião por encerrada. Dentro do horário, inclusive.",
                ("Sara Faria", "M05_Etiqueta") => "Vamos por partes. Olha as outras letras. E ela sempre deixou o próprio nome virado pra porta. Sempre, turma. … Nilo.",
                ("Nina Marçal", "M06_Boca") => "Eu quero ver essa saída! Agora. Um cano desse tamanho deixa marca, tem que deixar. Você mediu? Não mediu.",
                ("Tomás Faria", "HatOrigin") => "Eu esperei mesmo, tio. Até a barriga fazer barulho. Aí esperei mais dez, pra ser justo.",
                _ => null
            };
        }

        /// <summary>O possuído do primeiro dia diante do que dizem dele (spec 252). Concorda com tudo e não se ofende.</summary>
        internal static string Strange(string name, string id) => (name, id) switch
        {
            ("Rosa Marçal", "DalvaOnRosa") => "Não dei? Bom dia, então. Diga a ela que pode vir quando quiser.",
            ("Rosa Marçal", "CaioOnRosa" or "CaioTired") => "É um bom moço. De quem ele é filho?",
            ("Rosa Marçal", "ArturOnRosa") => "A agulha? Podem levar. Podem levar tudo.",
            ("Rosa Marçal", "E11") => "Que letra bonita. São amigos seus?",
            ("Nuno Pires", "NunoNumbers") => "L1! B2! C4! Casa é casa!",
            ("Nuno Pires", "LidiaOnNuno") => "A senhora do B2? Dormiu bem, ela. Eu vi. Eu vi a noite toda!",
            ("Nuno Pires", "BiaOnNuno") => "Que menina?",
            ("Rita Nogueira", "LuanaOnRita") => "Pode ler. Trinta, trinta, trinta. É tudo assim até o fim.",
            ("Rita Nogueira", "JoanaOnRita") => "A senhora queria o pão? Eu não sabia que ela queria.",
            ("Rita Nogueira", "MarinaOnRita") => "Tinha fila. Você não viu a fila?",
            _ => null
        };

        /// <summary>Artur quando outra pessoa é a possuída do primeiro dia: a conta é medo, e ele lembra de tudo.</summary>
        internal static string ArturHimself(string id, bool forgot) => forgot ? null : id switch
        {
            nameof(EntryId.SunsetWarning) => "Falei e falo de novo. O galo cantou errado e eu já enterrei gente demais. Que horas são?",
            nameof(EntryId.RescueCount) => "Seu amigo na água e eu contando. Eu sei. Se eu paro de contar, eu começo a pensar naquele homem.",
            "MorteNaChegada" or nameof(EntryId.SailorDeath) => "Eu assinei a hora em que ele desceu. A hora em que ele caiu, ninguém sabe me dizer.",
            nameof(EntryId.ArturOnRosa) => "Eu falei isso da Rosa, sim. Não conta pra ela que eu olho o relógio.",
            "E01" => "Um embarca, ficam trinta e dois. Ainda não dá. Faz a conta você. Faz!",
            "E11" => "Me devolve isso. Risquei quem eu queria longe daqui antes do sol baixar. O meu filho. O meu irmão. Eles não vão, claro. Ninguém nessa ilha me obedece quando importa.",
            "M04_Registro" => "Riscaram a entrega da Celina e fecharam a conta. Abri esse livro todo dia. Nunca parei nessa linha. Tava ocupado contando.",
            _ => null
        };

        /// <summary>Artur diante do que ele mesmo contou. No primeiro dia ele se agarra à conta; livre dela, vê as pessoas.</summary>
        internal static string ArturOn(string id, bool counting, bool forgot) => forgot ? null : (id, counting) switch
        {
            (nameof(EntryId.SunsetWarning), true) => "Eu já falei a hora. Quando o sol baixar. Que horas são agora? Responde, visitante.",
            (nameof(EntryId.RescueCount), true) => "Trinta e dois. Aí ele pisou. Trinta e três. Quer que eu conte de novo? Eu conto de novo.",
            ("E01", true) => "Um embarca, ficam trinta e dois. Ainda não dá. Faz a conta você. Faz!",
            ("E11", true) => "Isso é do meu caderno! Onde tava? A que horas você pegou?",
            ("MorteNaChegada", true) => "Ele não tava na conta. Não põe ele na conta!",
            ("MorteNaChegada", false) => "Eu assinei pra ele descer. Disso eu lembro. … Queria não lembrar.",
            ("M04_Registro", true) => "Trinta e um de manhã, trinta de tarde. Tá certo. Tá tudo certo. Eu não tô gritando!",
            (nameof(EntryId.SunsetWarning), false) => "Eu disse isso pra vocês? A Rosa me contou. Eu só lembro da chuva. … Não foi… Não devia. É isso.",
            (nameof(EntryId.RescueCount), false) => "Seu amigo dentro da água, e eu de lápis na mão. De lápis, visitante.",
            ("E01", false) => "O Nuno me disse que o Ivo não tinha assinado. Mandei pregar assim mesmo. Devo ter gritado. Gritei.",
            ("E11", false) => "A letra é minha. Risquei o meu filho. Risquei o meu irmão. … Não me pergunta a que horas.",
            ("M04_Registro", false) => "Riscaram a entrega da Celina e fecharam a conta. Abri esse livro todo dia. Nunca parei nessa linha. Tava ocupado contando.",
            _ => null
        };

        private void ShowEvidence(NotebookEntry entry)
        {
            choosingEvidence = false;
            // O bilhete no caderno vale o mesmo que a garrafa na mão.
            if (entry.Id == FishingMission.Bottle)
            {
                Reply("Pista mostrada · " + entry.Title, entry.Id);
                return;
            }
            string reaction = ReactionTo(entry, out string record);
            bool registered = record != null && RegisterEntry(record, EntryKind.Depoimento, speaker.Name, TalkPlace, reaction);
            BeginExchange();
            AddLine(LineKind.Question, "Pista mostrada · " + entry.Title);
            RespondToEvidence(reaction, registered, ResidentGestures.Reading[speaker.Name]);
            if (registered) FocusNextTopic();
        }

        private void DrawEvidencePicker(float width, float height)
        {
            InitializeNotebookStyles();
            var bounds = new Rect((width - 620f) / 2f, (height - 416f) / 2f, 620f, 416f);
            IslandUiArt.Page(bounds, false);
            GUILayout.BeginArea(new Rect(bounds.x + 38f, bounds.y + 18f, bounds.width - 72f, bounds.height - 44f));
            GUILayout.Label("Mostrar", paperTitle);
            Rect line = GUILayoutUtility.GetRect(10f, 8f, GUILayout.ExpandWidth(true));
            NotebookArt.Thread(line.x, line.y, 230f);
            GUILayout.Label("A " + speaker.Name, paperMeta);
            GUILayout.Space(6f);
            evidenceScroll = GUILayout.BeginScrollView(evidenceScroll);
            DrawItemChoices(bounds.width - 86f);
            if (notebook.Count == 0)
                GUILayout.Label("Nenhum fato ou depoimento registrado.", paperBody);
            foreach (NotebookEntry entry in notebook)
                if (entry.Id != "C16") // Joaquim confiou a condição da festa apenas a Nilo.
                    DrawRecord(entry, () => ShowEvidence(entry), framed: true, open: true, width: bounds.width - 86f);
            GUILayout.EndScrollView();
            GUILayout.Space(8);
            Rect back = GUILayoutUtility.GetRect(10f, 34f, GUILayout.ExpandWidth(true));
            PaperOption(back, "‹  Voltar à conversa", false, CloseEvidencePicker);
            KeyGlyph.Draw(new Vector2(back.xMax - 10f - KeyGlyph.Width(IslandInput.Button.Back, 22f), back.y + 6f), 22f, IslandInput.Button.Back);
            GUILayout.EndArea();
        }

        private void SelectNotebookView(NotebookView view)
        {
            notebookView = view;
            CancelAccusation();
            notebookScroll = detailScroll = Vector2.zero;
            selectedEntry = null;
            typing = false;
            if (view == NotebookView.Questions) RefreshNurseVisit();
            if (view == NotebookView.Map) SelectDestination();
            // Depois de “Fechar” vêm as abas e, na página de rostos, os rostos; no mapa, os lugares com nome.
            screenFocus.Focus(view switch
            {
                NotebookView.Map => 1 + NamedPlacesBefore(selectedLandmark),
                NotebookView.Faces when selectedFace != null => 1 + ViewLabels.Length + faces.IndexOf(selectedFace),
                _ => 1 + (int)view
            });
            // Com um registro fixado, a lista fica à vista para escolher o outro.
            if (pinnedEntry != null) return;
            if (view == NotebookView.Questions && (PierObjective != null || leads.Count > 0)) return;
            for (int i = notebook.Count - 1; i >= 0; i--)
            {
                if (!IsEntryVisible(notebook[i])) continue;
                selectedEntry = notebook[i];
                break;
            }
        }

        private bool IsEntryVisible(NotebookEntry entry) => notebookView switch
        {
            NotebookView.Questions => true,
            NotebookView.Facts => entry.Kind == EntryKind.Observação,
            NotebookView.Testimony => entry.Kind == EntryKind.Depoimento,
            _ => false
        };

        internal bool NoticeRead { get; private set; }
        internal bool FirstMissionStarted { get; set; }
        internal bool CanShowObjective => CanExplore && PierObjective != null && (Crabs == null || !Crabs.Running);
        internal FirstMission.Step MissionStep => StoryDay > 1 ? FirstMission.Step.Done : FirstMission.Current(NoticeRead, Knows(EntryId.NextBoat),
            Knows(EntryId.Helena), Knows(EntryId.IvoDeparture), Knows(EntryId.MauroMessage),
            cinematics != null && cinematics.HasPlayed("M02_FolhaRasgada"), Knows(EntryId.Aboard),
            Knows(EntryId.Celina) && (Knows(EntryId.CaioTired) || Knows(EntryId.CaioSentAway)));
        /// <summary>Objetivo passageiro, à frente do da etapa (chuva do começo, spec 245).</summary>
        internal string Errand { get; set; }
        internal string PierObjective => Errand ?? (FirstMissionStarted ? FirstMission.Objective(MissionStep,
            MissionHour, cinematics != null && cinematics.HasPlayed("M02_FolhaRasgada")) : null);

        private float MissionHour => clock != null ? clock.Hour : CoastalDayNight.DayStart;

        internal const string CelinaQuestion = "O que mudou na conta no dia em que Celina se foi?";

        /// <summary>A pergunta do momento e os registros que a levantaram.</summary>
        private (string Text, string[] RaisedBy) LeadingQuestion
        {
            get
            {
                if (Today(2) && !Cured(2) && HasEntry("M05_Voz"))
                    return ("De quem era a voz que veio da escola?", new[] { "M05_Voz", "M05_Etiqueta" });
                if (StoryDay > 1 && StoryDay <= Campaign.LastDay && LostYesterday != null)
                    return Today(2) ? ("Como Artur sabia que alguém ia morrer?", new[] { nameof(EntryId.SunsetWarning), "morte_1" })
                        : ("Por que as mortes vêm quando o sol baixa?", new[] { "morte_1", "morte_2" });
                if (Today(1) && !Cured(1) && HasEntry("E11"))
                    return ("Por que Artur riscou gente que continua na ilha?",
                        new[] { "E11", nameof(EntryId.CaioSentAway), nameof(EntryId.RosaCrossedNames) });
                if (Today(1) && !Cured(1) && Knows(EntryId.VillageBelief))
                    return ("Quem não está em si hoje?", new[] { nameof(EntryId.VillageBelief), nameof(EntryId.FourOutside), nameof(EntryId.LizardCalms) });
                if (HasEntry("M04_Registro"))
                    return (CelinaQuestion, new[] { "Celina", "M04_Registro" });
                if (Knows(EntryId.IvoDeparture))
                    return ("Por que a vila decidiu que Ivo deveria partir?", new[] { nameof(EntryId.IvoDeparture), nameof(EntryId.NextBoat) });
                if (Knows(EntryId.NextBoat) && Knows(EntryId.Helena))
                    return ("Por que Ivo precisa partir antes do nascimento?", new[] { nameof(EntryId.NextBoat), nameof(EntryId.Helena) });
                if (Knows(EntryId.IvoListed) && !Knows(EntryId.BoatDelay))
                    return ("O que Luana pediu a Nuno?", new[] { "E01", nameof(EntryId.IvoListed) });
                if (NoticeRead || Knows(EntryId.NextBoat))
                    return ("Por que Ivo vai embora no próximo barco?", new[] { "E01", nameof(EntryId.NextBoat) });
                return ("O que mudou quando Breno pisou no cais?",
                    new[] { nameof(EntryId.RescueCount), nameof(EntryId.SunsetWarning), nameof(EntryId.Aboard) });
            }
        }

        private void DrawNotebookPanel(float width, float height)
        {
            var bounds = new Rect((width - 770f) / 2f, (height - 476f) / 2f, 770f, 476f);
            float opening = NotebookOpening;
            if (opening < 1f)
            {
                if (Event.current.type == EventType.Repaint)
                    IslandUiArt.OpeningBook(bounds, height, opening);
                return;
            }

            InitializeNotebookStyles();
            IslandUiArt.Page(bounds, true);
            var title = new Rect(bounds.x + 30f, bounds.y + 12f, 600f, 50f);
            string name = notebookView == NotebookView.Map ? "Mapa da ilha" : "Caderno";
            GUI.Label(title, name, paperTitle);
            NotebookArt.Thread(title.x, title.y + 45f, paperTitle.CalcSize(new GUIContent(name)).x + 24f);
            PaperOption(new Rect(bounds.xMax - 121f, bounds.y + 22f, 89f, 30f), "Fechar", false, ClosePanel, header: true);

            if (notebookView == NotebookView.Map)
            {
                DrawMap(bounds);
                return;
            }

            for (int i = 0; i < ViewLabels.Length; i++)
            {
                var tab = (NotebookView)i;
                bool open = tab == notebookView;
                PaperOption(new Rect(bounds.x + tabs[i].x, bounds.y + 67f, tabs[i].width, 28f), ViewLabels[i], open,
                    () => SelectNotebookView(tab), true, true);
            }

            var ruleInk = new Color32(43, 76, 93, 95);
            Fill(new Rect(bounds.x + 30f, bounds.y + 100f, 330f, 1f), ruleInk);
            Fill(new Rect(bounds.center.x + 25f, bounds.y + 100f, 330f, 1f), ruleInk);
            var left = new Rect(bounds.x + 30f, bounds.y + 118f, 331f, 320f);
            var right = new Rect(bounds.center.x + 25f, bounds.y + 118f, 331f, 320f);
            if (notebookView == NotebookView.Faces)
            {
                DrawFaceList(left);
                DrawFaceDetail(right);
                return;
            }
            if (notebookView == NotebookView.Hypotheses)
            {
                if (accusationStep != AccusationStep.None)
                {
                    DrawAccusation(left, right);
                    return;
                }
                DrawRecordsToConsult(left);
                DrawHypothesis(right);
                return;
            }
            if (Confronting)
            {
                DrawConfrontation(left, right);
                return;
            }
            DrawNotebookList(left);
            DrawNotebookDetail(right);
        }

        private void DrawNotebookList(Rect bounds)
        {
            GUILayout.BeginArea(bounds);
            notebookScroll = GUILayout.BeginScrollView(notebookScroll);
            if (notebookView == NotebookView.Questions)
            {
                DrawHeading("Pergunta em aberto");
                DrawQuestionRow();
                GUILayout.Space(12f);
            }
            DrawHeading(notebookView == NotebookView.Questions ? "Registros recentes" : ViewLabels[(int)notebookView]);
            bool any = false;
            for (int i = notebook.Count - 1; i >= 0; i--)
            {
                NotebookEntry entry = notebook[i];
                if (!IsEntryVisible(entry)) continue;
                any = true;
                DrawRecord(entry, () => SelectRecord(entry), entry == ShownEntry);
            }
            if (!any) GUILayout.Label("Nenhum registro nesta página.", paperBody);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawQuestionRow()
        {
            var question = new GUIContent(LeadingQuestion.Text);
            const float inner = RecordWidth - RecordText - 10f;
            Rect row = GUILayoutUtility.GetRect(RecordWidth, recordTitle.CalcHeight(question, inner) + 14f, GUILayout.ExpandWidth(false));
            bool focused = screenFocus.Add(row, () => SelectEntry(null));
            if (ShownEntry == null) NotebookArt.Card(row, FocusWash);
            if (focused) NotebookArt.Card(row, BlueInk, 2f);
            NotebookArt.Arrow(row.x + 13f, row.center.y - 8f, 16f);
            GUI.Label(new Rect(row.x + RecordText, row.y + 7f, inner, row.height - 14f), question, recordTitle);
        }

        private void DrawNotebookDetail(Rect bounds)
        {
            GUILayout.BeginArea(bounds);
            detailScroll = GUILayout.BeginScrollView(detailScroll);
            NotebookEntry entry = ShownEntry;
            if (entry != null) DrawRecordPage(entry);
            else if (notebookView == NotebookView.Questions) DrawOpenQuestion();
            GUILayout.EndScrollView();
            if (pinnedEntry != null)
            {
                GUILayout.Space(6f);
                GUILayout.Label(entry != null ? "Escolha na lista outro registro para comparar." :
                    $"Escolha na lista um registro para comparar com “{pinnedEntry.Title}”.", paperMeta);
                PaperAction("Encerrar confronto", EndConfrontation);
            }
            else if (entry != null)
            {
                if (entry.Id == MinePlan) PaperAction("Ver a planta", OpenPlan);
                PaperAction("Confrontar", BeginConfrontation);
            }
            GUILayout.EndArea();
        }

        /// <summary>
        /// O registro da página direita. Em Perguntas, sem escolha, a pergunta e o objetivo ficam à vista
        /// mesmo com um registro fixado.
        /// </summary>
        private NotebookEntry ShownEntry => selectedEntry ?? (notebookView == NotebookView.Questions ? null : pinnedEntry);

        private void SelectRecord(NotebookEntry entry)
        {
            SelectEntry(entry);
            // A lista sai da frente: o foco passa à primeira ação do confronto.
            if (!Confronting) return;
            notebookScroll = Vector2.zero;
            screenFocus.Focus(1 + ViewLabels.Length);
        }

        private void SelectEntry(NotebookEntry entry)
        {
            selectedEntry = entry;
            detailScroll = Vector2.zero;
        }

        private void UpdateNotebook(bool back)
        {
            if (NotebookOpening < 1f)
            {
                if (back) ClosePanel();
                return;
            }
            if (typing)
            {
                // Quem escreve usa as setas e o Enter no texto; Esc ou um clique fora devolve o foco à página.
                typing = !back && !screenFocus.HasClick;
                if (typing || back) return;
            }

            bool map = notebookView == NotebookView.Map;
            int page = IslandInput.Page;
            if (page != 0)
                SelectNotebookView((NotebookView)(((int)notebookView + page + ViewLabels.Length) % ViewLabels.Length));
            else if (back && accusationStep != AccusationStep.None) StepBackFromAccusation();
            else if (back && map) SelectNotebookView(NotebookView.Questions);
            else if (back || IslandInput.Notebook) ClosePanel();
            else if (IslandInput.Cats) ToggleCatsOnMap();
            else if (IslandInput.Map) SelectNotebookView(map ? NotebookView.Questions : NotebookView.Map);
            else if (!screenFocus.Tick()) detailScroll.y += IslandInput.Scroll * 320f * Time.unscaledDeltaTime;
        }

        private void DrawHypothesis(Rect bounds)
        {
            GUILayout.BeginArea(bounds);
            DrawHeading("Hipóteses");
            GUILayout.Label("Anote uma leitura das pistas.", paperMeta);
            GUILayout.Space(8f);
            detailScroll = GUILayout.BeginScrollView(detailScroll);
            DrawAccusations();
            if (Knows(EntryId.RescueCount)) GUILayout.Label("O que mudou na conta quando Breno pisou no cais?", paperMeta);
            foreach (string question in wondered) GUILayout.Label(question, paperMeta);
            GUILayout.Space(6f);
            DrawHypothesisField();
            GUILayout.EndScrollView();
            GUILayout.Space(6f);
            GUILayout.Label(typing ? "Esc termina de escrever." : IslandInput.GamepadActive
                ? "Escrever pede um teclado." : "Enter para escrever.", paperMeta);
            if (CanAccuse) PaperAction(accusations.Current(StoryDay) != null ? "Mudar a acusação" : "Desconfiar de alguém", BeginAccusation);
            GUILayout.EndArea();
        }

        /// <summary>Os registros ao lado da hipótese, para reler enquanto se escreve. Escolher um abre e fecha o texto.</summary>
        private void DrawRecordsToConsult(Rect bounds)
        {
            GUILayout.BeginArea(bounds);
            DrawHeading("Registros");
            GUILayout.Label("Escolha um para reler.", paperMeta);
            GUILayout.Space(8f);
            notebookScroll = GUILayout.BeginScrollView(notebookScroll);
            for (int i = notebook.Count - 1; i >= 0; i--)
            {
                NotebookEntry entry = notebook[i];
                bool open = entry == selectedEntry;
                DrawRecord(entry, () => selectedEntry = open ? null : entry, open, open: open);
            }
            if (notebook.Count == 0) GUILayout.Label("Nenhum fato ou depoimento registrado.", paperBody);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawHypothesisField()
        {
            // Papel pautado que cresce com o texto; o ponto conta a linha nova que ainda está vazia.
            RectOffset margin = hypothesisField.padding;
            float line = hypothesisField.lineHeight;
            float tall = Mathf.Max(8f * line + margin.vertical, hypothesisField.CalcHeight(new GUIContent(hypothesis + "."), RecordWidth));
            Rect area = GUILayoutUtility.GetRect(RecordWidth, tall, GUILayout.ExpandWidth(false));
            bool focused = screenFocus.Add(area, StartTyping, clickable: false);
            for (float y = area.y + margin.top + line; y < area.yMax - 2f; y += line)
                Fill(new Rect(area.x + margin.left, y - 2f, area.width - margin.horizontal, 1f), RuledInk);
            NotebookArt.Card(area, focused || typing ? BlueInk : CardInk, focused || typing ? 2f : 1f);

            // Um quadro depois, para o Enter que abriu o campo não virar linha nova.
            if (typing && Time.frameCount > typingSince && GUI.GetNameOfFocusedControl() != HypothesisField)
                GUI.FocusControl(HypothesisField);
            else if (!typing && Event.current.type == EventType.Layout && GUI.GetNameOfFocusedControl() == HypothesisField)
                GUI.FocusControl(null);
            bool clicked = Event.current.type == EventType.MouseDown && area.Contains(Event.current.mousePosition);
            GUI.SetNextControlName(HypothesisField);
            hypothesis = GUI.TextArea(area, hypothesis, 800, hypothesisField);
            if (clicked)
            {
                StartTyping();
                caretPlaced = true;
            }
            if (typing && Event.current.type == EventType.Repaint) FollowCaret(area, line);
        }

        // A página acompanha a linha em que se escreve.
        private void FollowCaret(Rect area, float line)
        {
            if (GUI.GetNameOfFocusedControl() != HypothesisField ||
                GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) is not TextEditor editor) return;
            // Pelo teclado, a Unity entra com o texto todo selecionado, e a primeira letra apagaria a hipótese.
            if (!caretPlaced)
            {
                caretPlaced = true;
                editor.MoveTextEnd();
            }
            float caret = editor.graphicalCursorPos.y;
            if (Mathf.Approximately(caret, caretHeight)) return;
            caretHeight = caret;
            GUI.ScrollTo(new Rect(area.x, area.y + caret - 4f, 1f, line + 12f));
        }

        private void StartTyping()
        {
            typing = true;
            typingSince = Time.frameCount;
            caretHeight = -1f;
            caretPlaced = false;
        }

        // Aberta, a opção fica em azul cheio; com o foco, ganha contorno de tinta.
        private void PaperOption(string label, bool chosen, System.Action choose) =>
            PaperOption(GUILayoutUtility.GetRect(new GUIContent(label), paperButton, GUILayout.ExpandWidth(true)), label, chosen, choose);

        private void PaperOption(Rect row, string label, bool chosen, System.Action choose, bool tab = false,
            bool header = false)
        {
            bool focused = screenFocus.Add(row, choose, header: header);
            if (chosen || focused || !tab) Fill(row, chosen ? BlueInk : focused ? FocusWash : PaperFill);
            GUI.Label(row, label, tab || header ? chosen ? paperTabSelected : paperTab : chosen ? paperSelected : paperButton);
            if (focused) IslandUiArt.Frame(row, chosen ? IslandUiArt.Blue : BlueInk);
        }

        private void InitializeNotebookStyles()
        {
            if (paperTitle != null) return;
            paperTitle = PaperLabel(35, FontStyle.Bold);
            paperHeading = PaperLabel(23, FontStyle.Bold);
            paperHeading.margin.top = 0;
            paperBody = PaperLabel(19, FontStyle.Normal);
            paperSmall = PaperLabel(16, FontStyle.Normal);
            paperButton = new GUIStyle(PaperLabel(19, FontStyle.Normal))
            {
                alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 10, 5, 5), margin = new RectOffset(0, 0, 2, 2)
            };
            paperSelected = new GUIStyle(paperButton);
            IslandUiArt.SetInk(paperSelected, PaperLight);
            paperTab = new GUIStyle(paperButton)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 18, wordWrap = false, padding = new RectOffset(2, 2, 2, 2)
            };
            paperTabSelected = new GUIStyle(paperTab) { fontStyle = FontStyle.Bold };
            IslandUiArt.SetInk(paperTabSelected, PaperLight);
            hypothesisField = new GUIStyle(paperBody) { padding = new RectOffset(12, 12, 8, 8), margin = new RectOffset() };
            hypothesisField.normal.background = hypothesisField.focused.background = hypothesisField.hover.background = null;
            InitializeRecordStyles();
            PlaceTabs();
        }

        // Três abas em cada página, com a largura do próprio nome e o mesmo respiro entre elas.
        private void PlaceTabs()
        {
            const int perPage = 3;
            const float page = 330f;
            for (int first = 0; first < tabs.Length; first += perPage)
            {
                float free = page;
                for (int i = first; i < first + perPage; i++)
                {
                    tabs[i].width = Mathf.Ceil(paperTabSelected.CalcSize(new GUIContent(ViewLabels[i])).x) + 18f;
                    free -= tabs[i].width;
                }
                float x = first == 0 ? 30f : 410f;
                for (int i = first; i < first + perPage; i++)
                {
                    tabs[i].x = x;
                    x += tabs[i].width + free / (perPage - 1);
                }
            }
        }

        private static GUIStyle PaperLabel(int size, FontStyle weight)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, wordWrap = true };
            style.margin = new RectOffset(0, 0, style.margin.top, style.margin.bottom);
            IslandUiArt.SetInk(style, PaperInk);
            return style;
        }

        private static void Fill(Rect bounds, Color color) => IslandUiArt.Fill(bounds, color);
    }
}
