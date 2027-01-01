#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using Freyja.Prototype.Missions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.Prototype
{
    /// <summary>
    /// Joga os três dias e a travessia sem ninguém ao teclado e escreve onde travou. Conversa, acusa, entrega e espera o pôr
    /// do sol pelos mesmos caminhos de quem joga. Anda por saltos e usa atalhos nos desafios de habilidade; cada atalho sai
    /// no relatório. A abertura não faz parte: a partida começa com os três já no cais.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CampaignRehearsal : MonoBehaviour
    {
        private const string Deliver = "Entregar o lagarto", FromPier = "Vai você. Eu vejo do cais.";
        private const float SilenceSeconds = 90f;
        private static readonly Vector3 Pier = new Vector3(365f, 1.6f, -49f), Islet = new Vector3(405.8f, 3.3f, 92.5f), Plaza = new Vector3(402f, 7f, -3f);

        private readonly List<string> steps = new List<string>(), problems = new List<string>();
        private readonly Dictionary<string, int> console = new Dictionary<string, int>();
        private string suspect;
        private bool cure, reload, met;
        private float startedAt, beat;
        private IslandInterfacePanels panels;
        private CinematicDirector scenes;
        private CoastalDayNight clock;
        private CaisSessionController session;

        public bool Done { get; private set; }
        /// <summary>Onde travou ou saiu diferente do esperado; vazio, a partida chegou ao fim.</summary>
        public string[] Problems => problems.ToArray();
        public string ReportPath { get; private set; }

        private IslandDialogue Dialogue => panels.Dialogue;
        private CampaignDirector Director => scenes.Campaign;

        /// <param name="who">Possuído do Dia 1, ou nulo para o que a partida sortear.</param>
        /// <param name="cures">Falso deixa os três dias passarem sem cura.</param>
        /// <param name="fresh">Recarrega a ilha antes. Falso, ela acabou de abrir.</param>
        public static CampaignRehearsal Begin(string who, bool cures, bool fresh)
        {
            var host = new GameObject("Roteiro automático");
            DontDestroyOnLoad(host);
            var made = host.AddComponent<CampaignRehearsal>();
            made.suspect = who;
            made.cure = cures;
            made.reload = fresh;
            return made;
        }

        private void OnEnable() => Application.logMessageReceived += Hear;

        private void OnDisable()
        {
            Application.logMessageReceived -= Hear;
            CaisSessionController.Unattended = false;
        }

        // Uma exceção no meio de um passo para a corrotina em silêncio: sem isto, ninguém escreveria o relatório.
        private void Update()
        {
            if (Done || Time.realtimeSinceStartup - beat < SilenceSeconds) return;
            StopAllCoroutines();
            Problem($"O roteiro parou no meio de um passo. {State()}");
            Finish();
        }

        private IEnumerator Start()
        {
            startedAt = beat = Time.realtimeSinceStartup;
            CaisSessionController.Unattended = true;
            Application.runInBackground = true;
            if (reload)
            {
                AsyncOperation loading = SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                while (loading != null && !loading.isDone)
                {
                    beat = Time.realtimeSinceStartup;
                    yield return null;
                }
            }
            yield return null;
            panels = FindFirstObjectByType<IslandInterfacePanels>();
            scenes = FindFirstObjectByType<CinematicDirector>();
            clock = FindFirstObjectByType<CoastalDayNight>();
            session = FindFirstObjectByType<CaisSessionController>();
            if (panels == null || scenes == null || clock == null || session == null)
            {
                Problem("A ilha abriu sem painéis, cenas, relógio ou sessão.");
                Finish();
                yield break;
            }
            yield return PlayAll();
            Finish();
        }

        private IEnumerator PlayAll()
        {
            yield return Arrive();
            if (!met) yield break;
            for (int day = 1; day <= Campaign.LastDay; day++)
            {
                if (cure)
                {
                    if (day == 1) yield return FirstDay();
                    else if (day == 2) yield return SecondDay();
                    else yield return ThirdDay();
                }
                yield return Sunset(day);
                if (!met) yield break;
            }
            if (cure) yield return Cross();
            yield return Until(() => panels.CurrentPanel == IslandInterfacePanels.Panel.DayEnd, 180f, "a última página");
            if (!met) yield break;
            string page = panels.DayResult;
            Step("Última página: " + page.Replace("\n", " "));
            for (int day = 1; day <= Campaign.LastDay; day++)
            {
                string line = cure ? $"Dia {day}: {First(Campaign.Possessed(day))} voltou a si." : $"Dia {day}: não descobri a tempo";
                Check(page.Contains(line), "a última página conta o Dia " + day);
            }
            if (cure) Check(page.Contains("Ninguém morreu."), "ninguém morre com três curas");
        }

        // Do título ao cais, no estado em que o resgate de Breno deixa a partida.
        private IEnumerator Arrive()
        {
            yield return Until(() => panels.OnTitle, 60f, "o título");
            if (!met) yield break;
            panels.LeaveTitle();
            clock.AdvancesAutomatically = false;
            clock.SetHour(8.2f);
            if (suspect != null) Campaign.Cast(suspect);
            Step("Possuído do Dia 1: " + Campaign.Possessed(1));
            scenes.MarkPlayed("M01_TrintaETres");
            Dialogue.RegisterArrivalDeath();
            Dialogue.RegisterRescue();
            panels.ShowPierObjective();
            yield return Settle("o controle no cais");
            if (!met) yield break;

            StandBy(panels.Player, panels.NoticeAnchor.position, () => panels.InspectionAction != null);
            yield return null;
            if (Check(panels.TryInspect(), "ler o aviso de embarque"))
            {
                yield return new WaitForSecondsRealtime(1f);
                panels.StopReading();
            }
            yield return Settle("a discussão do aviso");
        }

        private IEnumerator FirstDay()
        {
            clock.SetHour(11.1f);
            Stand(Pier);
            yield return Until(() => scenes.HasPlayed("M02_FolhaRasgada"), 40f, "a folha rasgada no cais (M02_FolhaRasgada)");
            yield return Settle("o fim da folha rasgada");
            if (!met) yield break;
            yield return ReadClue("E11", "a folha rasgada de Artur");
            // Caio anda até a horta. A cada segundo passam seis minutos, até ele chegar ou a história seguir sem ele.
            for (float hour = 11.2f; hour < 14f && scenes.Events.LizardGarden == null; hour += .1f)
            {
                clock.SetHour(hour);
                yield return new WaitForSecondsRealtime(1f);
            }
            Check(scenes.Events.LizardGarden != null, "o lagarto aparece na horta no Dia 1");
            yield return Visit(Islet, "M04_Joaquim");
            yield return Interviews();

            string wrong = Array.Find(Campaign.Suspects, name => name != Campaign.Possessed(1) && Dialogue.HasMet(name));
            var pieces = Dialogue.NotebookPieceSources();
            if (Check(wrong != null && pieces.Count >= 2, "ter um inocente e duas peças para errar"))
            {
                yield return Accuse(wrong, pieces[0].Id, pieces[1].Id);
                yield return TakeLizard();
                float before = clock.Hour;
                yield return Give(wrong);
                Check(!scenes.Lizard.Held && !Director.CuredToday, "o lagarto foge do inocente");
                Check(Mathf.Abs(clock.Hour - Campaign.AfterWrongDelivery(before, CoastalDayNight.DayEnd)) < .1f, "o erro custa 1h15");
                Check(Dialogue.Struck(wrong), "a acusação errada fica riscada");
            }
            yield return Heal();
        }

        private IEnumerator SecondDay()
        {
            clock.SetHour(9f);
            Unwatch();
            Shortcut("M05: voz localizada");
            Stand(Plaza);
            yield return Until(() => scenes.HasPlayed("M05_VozDeIvo"), 40f, "a voz de Ivo no largo (M05_VozDeIvo)");
            yield return Settle("o fim da cena da voz");
            yield return Collect("Pegar a etiqueta");
            yield return Interviews();
            yield return Heal();
        }

        private IEnumerator ThirdDay()
        {
            clock.SetHour(9f);
            Unwatch();
            yield return Interviews();
            yield return Heal();
            yield return Visit(Islet, "M04_Joaquim");
            yield return Visit(Islet, "M08_Segredo");
            yield return Collect("Pegar a chave do prego");
            yield return Ask("Lara", "Lara, você ainda tem a gravação da Rosa?");
            if (Check(Dialogue.Has("Gravador"), "Lara entrega a gravação de Rosa"))
            {
                yield return Ask("Rosa Marçal", "Trouxe a gravação. Quer ficar com ela?");
                Check(Dialogue.HasEntry("M08_Rosa"), "devolver a gravação à Rosa");
            }
            // Primeiro as devoluções, depois os convites.
            yield return Interviews();
            var feast = scenes.Missions.Get<FeastMission>();
            if (!feast.Listed)
            {
                feast.Settle();
                Step("Atalho: lista da mesa corrigida sem abrir a tela.");
            }
            yield return Interviews();
            Check(feast.Missing == null, "todas as casas aceitam a mesa" + (string.IsNullOrEmpty(feast.Missing) ? "" : "; falta " + feast.Missing));
        }

        private IEnumerator Heal()
        {
            int day = Director.Day;
            string who = Campaign.Possessed(day);
            yield return Search(who);
            (string First, string Second)? proof = Proof(who);
            if (Check(proof.HasValue, $"juntar uma coisa e uma fala que provem {First(who)} no Dia {day}"))
                yield return Accuse(who, proof.Value.First, proof.Value.Second);
            yield return TakeLizard();
            yield return Give(who);
            yield return Until(() => Director.CuredToday, 60f, "a cura de " + First(who));
            if (proof.HasValue) Check(Director.ProvedToday, $"a cura do Dia {day} vale como prova");
        }

        // Uma coisa contra a pessoa, achada pelo mesmo gesto de quem joga; a tela se resolve sozinha.
        private IEnumerator Search(string who)
        {
            var search = scenes.Missions.Get<HouseSearch>();
            string label = search.Against(who);
            if (!Check(label != null, "haver o que achar contra " + First(who))) yield break;
            yield return Settle("“" + label + "”");
            search.Examine(who, place => StandBy(panels.Player, place, () => (place - panels.Player.position).sqrMagnitude <= 4.4f));
            yield return new WaitForSecondsRealtime(.6f);
            search.Finish();
            yield return Settle("depois de “" + label + "”");
        }

        private (string, string)? Proof(string who)
        {
            var pieces = Dialogue.NotebookPieceSources();
            for (int i = 0; i < pieces.Count; i++)
                for (int j = i + 1; j < pieces.Count; j++)
                    if (Campaign.Sustained(who, new[] { pieces[i], pieces[j] })) return (pieces[i].Id, pieces[j].Id);
            return null;
        }

        private IEnumerator Accuse(string who, string first, string second)
        {
            yield return Settle("o caderno livre");
            yield return Dialogue.WriteAccusation(who, first, second);
            Check(Dialogue.Accuses(who), $"acusar {First(who)} no caderno com {first} e {second}");
            yield return Settle("fechar o caderno");
        }

        private IEnumerator TakeLizard()
        {
            yield return Settle("a mão livre para o lagarto");
            LizardKeeper lizard = scenes.Lizard;
            // A missão do dia assume o animal antes de o atalho dispensar a isca, a calha ou a água.
            yield return new WaitForSecondsRealtime(1f);
            for (int tries = 0; tries < 20 && !lizard.Held; tries++)
            {
                lizard.Shy = () => false;
                if (StandBy(panels.Player, lizard.Position, () => lizard.InReach(panels.Player.position)) && lizard.Take())
                    yield return Settle("a cena do lagarto na mão");
                else yield return new WaitForSecondsRealtime(.5f);
            }
            if (Check(lizard.Held, "pegar o lagarto no Dia " + Director.Day)) Step("Atalho: o lagarto veio sem o desafio do dia.");
        }

        private IEnumerator Give(string who)
        {
            if (!scenes.Lizard.Held) yield break;
            yield return Settle("a entrega a " + First(who));
            bool accused = Dialogue.Accuses(who), asked = false;
            for (int tries = 0; tries < 10 && !asked; tries++)
            {
                if (Dialogue.Approach(who)) asked = Dialogue.Choose(who, Deliver);
                if (!asked) yield return new WaitForSecondsRealtime(.5f);
            }
            if (!Check(asked, $"oferecer o lagarto a {First(who)} na conversa")) Director.Offer(who);
            yield return Until(() => panels.CurrentPanel == IslandInterfacePanels.Panel.Delivery, 5f, "a tela de entrega");
            if (!met) yield break;
            if (accused) Check(panels.DeliveryDecided, "a entrega traz as peças da acusação");
            yield return new WaitForSecondsRealtime(.6f);
            panels.ConfirmDelivery();
            yield return Settle("o fim da entrega a " + First(who));
        }

        /// <summary>Fala com todo mundo até ninguém ter assunto novo: uma resposta abre a pergunta de outro.</summary>
        private IEnumerator Ask(string name, string question)
        {
            yield return Settle("conversar com " + name);
            if (!met) yield break;
            for (int attempt = 0; attempt < 4; ++attempt)
            {
                if (Dialogue.Approach(name) && Dialogue.Choose(name, question))
                {
                    Step("Ok: " + name + " respondeu a “" + question + "”");
                    yield break;
                }
                yield return new WaitForSecondsRealtime(.25f);
            }
            Problem(name + " não respondeu a “" + question + "”. " + State());
        }

        private IEnumerator Interviews()
        {
            var unreachable = new List<string>();
            int total = 0;
            for (int round = 0; round < 5; round++)
            {
                unreachable.Clear();
                int asked = 0;
                foreach (string name in Dialogue.Villagers())
                {
                    yield return Settle("conversar com " + name);
                    if (!met) yield break;
                    int count = -1;
                    for (int tries = 0; tries < 4 && count < 0; tries++)
                    {
                        if (Dialogue.Approach(name)) count = Dialogue.Interview(name);
                        if (count < 0) yield return new WaitForSecondsRealtime(.25f);
                    }
                    if (count < 0) unreachable.Add(name);
                    else asked += count;
                    yield return null;
                }
                total += asked;
                if (asked == 0) break;
            }
            Step($"Dia {Director.Day}: {total} respostas, {Dialogue.NotebookPieceSources().Count} registros no caderno.");
            Check(unreachable.Count == 0, "alcançar todos os moradores" + (unreachable.Count == 0 ? "" : "; faltou " + string.Join(", ", unreachable)));
        }

        private IEnumerator Visit(Vector3 place, string scene)
        {
            if (scenes.HasPlayed(scene)) yield break;
            yield return Settle("ir até " + scene);
            Stand(place);
            yield return Until(() => scenes.HasPlayed(scene), 40f, "a cena " + scene);
            yield return Settle("o fim de " + scene);
        }

        private IEnumerator ReadClue(string id, string label)
        {
            if (Dialogue.HasEntry(id)) yield break;
            var clue = ReadableClue.Active.FirstOrDefault(item => item.Id == id);
            if (!Check(clue != null, "encontrar " + label)) yield break;
            Vector3 place = clue.transform.position;
            if (!Check(StandBy(panels.Player, place, () =>
                panels.InspectionTarget == clue.transform && panels.InspectionAction != null),
                "chegar perto de " + label)) yield break;
            yield return null;
            if (!Check(panels.TryInspect(), "examinar " + label)) yield break;
            yield return new WaitForSecondsRealtime(1f);
            panels.StopReading();
            Check(Dialogue.HasEntry(id), "registrar " + label + " no caderno");
            yield return Settle("fechar a leitura");
        }

        private IEnumerator Collect(string label)
        {
            yield return Settle("“" + label + "”");
            MissionSpot spot = scenes.Missions.Offering(label);
            if (!Check(spot != null, "o mundo oferece “" + label + "”")) yield break;
            Vector3 place = spot.Place;
            if (!Check(StandBy(panels.Player, place, () => (spot.Place - panels.Player.position).sqrMagnitude <= spot.Range * spot.Range),
                "chegar perto de “" + label + "”")) Step("Atalho: “" + label + "” de longe.");
            spot.Act();
            yield return Settle("depois de “" + label + "”");
        }

        private IEnumerator Sunset(int day)
        {
            yield return Settle("o fim do Dia " + day);
            if (!met) yield break;
            // O diretor só anoitece para quem jogou de dia.
            yield return new WaitForSecondsRealtime(.6f);
            clock.SetHour(18.05f);
            if (!cure && day == Campaign.LastDay)
            {
                yield return Until(() => scenes.HasPlayed("morte_" + day), 120f, "a morte do Dia " + day);
                yield break;
            }
            yield return Until(() => Director.Day == day + 1, 240f, $"o Dia {day + 1} depois do pôr do sol");
            if (!met) yield break;
            if (NightPlan.Follows(day)) Check(scenes.HasPlayed("noite_" + day) && !scenes.AtNight, $"a noite do Dia {day} começa e acaba quando Nilo se deita");
            Check(scenes.HasPlayed("morte_" + day) != cure, cure ? $"ninguém morre no Dia {day}" : $"alguém morre no Dia {day}");
            if (day < Campaign.LastDay) yield return Settle($"o controle na manhã do Dia {day + 1}", 240f);
        }

        private IEnumerator Cross()
        {
            var crossing = scenes.Missions.Get<CrossingMission>();
            yield return Until(() => crossing.Waiting, 240f, "a travessia de Vítor no quarto amanhecer");
            if (!met) yield break;
            bool chosen = false;
            for (float limit = Time.unscaledTime + 60f; Time.unscaledTime < limit && !chosen;)
            {
                yield return new WaitForSecondsRealtime(.5f);
                Hold();
                if (scenes.Free && Dialogue.Approach("Vítor Gomes")) chosen = Dialogue.Choose("Vítor Gomes", FromPier);
            }
            if (Check(chosen, "pedir a Vítor para ver a travessia do cais")) Step("Atalho: a travessia foi vista do cais, sem remar.");
        }

        // Peças de apoio

        /// <summary>Espera o jogo devolver o controle, sem cena, tela nem passo da campanha pela metade.</summary>
        private IEnumerator Settle(string what, float seconds = 150f)
        {
            int calm = 0;
            float talking = 0f;
            yield return Until(() =>
            {
                Hold();
                // A discussão do cais termina numa conversa com Nuno.
                talking = Dialogue.Partner != null && !scenes.IsPlaying ? talking + Time.unscaledDeltaTime : 0f;
                if (talking > 1.5f) Dialogue.LeaveTalk();
                calm = scenes.Free && !scenes.Pursued && (Director.Settled || Director.Day > Campaign.LastDay) ? calm + 1 : 0;
                return calm >= 5;
            }, seconds, what);
        }

        // Sem ninguém para clicar, a sessão retoma o controle sozinha.
        private void Hold()
        {
            beat = Time.realtimeSinceStartup;
            if (session != null && !session.IsCaptured && !session.IsModalOpen) session.CaptureControl();
        }

        private IEnumerator Until(Func<bool> ready, float seconds, string what)
        {
            float limit = Time.unscaledTime + seconds;
            met = false;
            while (!(met = ready()))
            {
                if (Time.unscaledTime > limit)
                {
                    Problem($"Esperei {seconds:0} s por: {what}. {State()}");
                    yield break;
                }
                beat = Time.realtimeSinceStartup;
                yield return null;
            }
        }

        private void Unwatch()
        {
            scenes.StopPatrol();
            Step("Atalho: a dupla de policiais saiu da ilha para não interromper.");
        }

        private void Shortcut(string name)
        {
            foreach (CampaignMission mission in scenes.Missions.Missions)
                foreach ((string title, Action go) in mission.Rehearsals)
                    if (title == name)
                    {
                        go();
                        Step("Atalho: " + name);
                        return;
                    }
            Problem("O atalho do F3 sumiu: " + name);
        }

        private void Stand(Vector3 place)
        {
            if (panels.Player.TryGetComponent(out CaisPlayerController walker))
                walker.ResetTo(CampaignMission.Ground(place) + Vector3.up * .04f, panels.Player.rotation);
        }

        /// <summary>Procura em volta um lugar em que Nilo caiba em pé e a condição valha. Sem achar, ele volta aonde estava.</summary>
        internal static bool StandBy(Transform player, Vector3 target, Func<bool> good)
        {
            if (!player.TryGetComponent(out CaisPlayerController walker)) return false;
            Vector3 before = player.position;
            Quaternion facing = player.rotation;
            foreach (float reach in new[] { 1.1f, 1.4f, .8f, 1.8f, 2.2f })
                for (int side = 0; side < 12; side++)
                {
                    Vector3 way = Quaternion.Euler(0f, side * 30f, 0f) * Vector3.forward;
                    Vector3 feet = CampaignMission.Ground(target + way * reach);
                    if (Mathf.Abs(feet.y - target.y) > 1.3f || Physics.CheckCapsule(feet + Vector3.up * .5f, feet + Vector3.up * 1.4f, .26f, ~0, QueryTriggerInteraction.Ignore))
                        continue;
                    walker.ResetTo(feet + Vector3.up * .04f, Quaternion.LookRotation(-way));
                    if (good()) return true;
                }
            walker.ResetTo(before, facing);
            return false;
        }

        private static string First(string name) => name.Split(' ')[0];

        // Relatório

        private string Stamp => $"[{Time.realtimeSinceStartup - startedAt,5:0} s · Dia {(scenes != null && Director != null ? Director.Day : 0)} · " +
            $"{(clock != null ? clock.Hour : 0f):0.0} h] ";

        private void Step(string text)
        {
            beat = Time.realtimeSinceStartup;
            steps.Add(Stamp + text);
            Debug.Log("[Roteiro] " + text);
        }

        private bool Check(bool good, string what)
        {
            if (good) Step("Ok: " + what);
            else Problem("Não deu: " + what + ". " + State());
            return good;
        }

        private void Problem(string text)
        {
            beat = Time.realtimeSinceStartup;
            problems.Add(Stamp + text);
            steps.Add(Stamp + "PROBLEMA: " + text);
            Debug.LogWarning("[Roteiro] PROBLEMA: " + text);
            if (!Application.isBatchMode) ScreenCapture.CaptureScreenshot(Path.Combine(Folder, $"{FileName}-{problems.Count}.png"));
        }

        private string State()
        {
            if (panels == null || scenes == null || session == null) return string.Empty;
            Vector3 at = panels.Player.position;
            return $"(controle {session.IsCaptured}, tela {session.IsModalOpen} {panels.CurrentPanel}, cena {scenes.IsPlaying}, ocupado {scenes.Staged}, " +
                $"livre {scenes.Free}, desafio {(scenes.Missions != null && scenes.Missions.Running) || (scenes.Crabs != null && scenes.Crabs.Running)}, " +
                $"campanha em dia {Director == null || Director.Settled}, Nilo em {at.x:0.0}; {at.y:0.0}; {at.z:0.0}, quedas {session.RecoveryCount})";
        }

        private void Hear(string message, string stack, LogType type)
        {
            if (type is LogType.Log or LogType.Warning || Done) return;
            string line = type + ": " + message.Split('\n')[0];
            console.TryGetValue(line, out int before);
            console[line] = before + 1;
            if (before > 0 || type != LogType.Exception || !stack.Contains("Freyja.Prototype")) return;
            string[] rows = stack.Split('\n');
            problems.Add(Stamp + "Exceção no jogo: " + message + " · " + rows[0]);
        }

        private string FileName => "roteiro-" + (suspect != null ? First(suspect) : "sorteio") + (cure ? "" : "-sem-cura");
        private static string Folder => Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Roteiro"))).FullName;

        private void Finish()
        {
            if (Done) return;
            Done = true;
            CaisSessionController.Unattended = false;
            var text = new StringBuilder();
            text.AppendLine("# Roteiro automático · " + (suspect ?? "possuído sorteado") + (cure ? "" : " · sem nenhuma cura")).AppendLine();
            text.AppendLine(problems.Count == 0 ? "Chegou ao fim sem problemas." : $"{problems.Count} problema(s):").AppendLine();
            foreach (string problem in problems) text.AppendLine("- " + problem);
            text.AppendLine().AppendLine("## Passos").AppendLine();
            foreach (string step in steps) text.AppendLine("- " + step);
            if (console.Count > 0) text.AppendLine().AppendLine("## Erros no Console").AppendLine();
            foreach (var (line, times) in console) text.AppendLine($"- {times}× {line}");
            ReportPath = Path.Combine(Folder, FileName + ".md");
            File.WriteAllText(ReportPath, text.ToString());
            Debug.Log("[Roteiro] Relatório em " + ReportPath);
        }
    }
}
#endif
