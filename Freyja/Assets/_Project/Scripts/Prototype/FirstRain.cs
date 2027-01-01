using System.Collections.Generic;
using Freyja.Audio;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using Freyja.SmartObjects;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Pancada curta no começo da M01 (spec 245): já chove quando Nilo ganha o controle. Lara e Breno correm para o Armazém do cais e chamam Nilo. Passa quando
    /// ele conversou com duas pessoas ou depois de um tempo. Criado pelo <see cref="CinematicDirector"/>, vive na cena:
    /// reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FirstRain : MonoBehaviour
    {
        // Ninguém fica preso à chuva, nem quem não entra nem quem não conversa.
        private const float LongestRun = 60f, LongestStay = 75f;
        private const int Talks = 2;
        private const float AfterTalkSeconds = 3f;
        // Mesa de registro de Artur: está no Armazém, onde trabalha quase todo o cais. O aviso fica no galpão do píer, vazio.
        private const string HarbourDesk = "vida_registro";
        private const string Lara = CompanionHints.Lara, Breno = CompanionHints.Breno;

        private static readonly (float At, string Speaker, string Text)[] Calls =
        {
            (.6f, Lara, "Corre, gênio! Pro armazém!"),
            (4f, Breno, "Vem, Nilão! Eu já me molhei hoje!"),
            (14f, Lara, "Aqui dentro! Tá admirando a chuva, gênio?"),
            (32f, Breno, "Nilão! O armazém tá aberto! É a porta grande!")
        };

        private enum Phase { Before, Running, Sheltered, Over }

        private readonly HashSet<Transform> met = new HashSet<Transform>();
        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private BuildingReveal warehouse;
        private Phase phase;
        // Só conta o tempo em que o jogador anda pela ilha.
        private float time, lastTalk;
        private int calls;
        private bool invited, repeated;
        internal bool Ongoing => phase != Phase.Over;
        internal bool Calling => phase == Phase.Running && (calls == 0 || calls == 1 && scenes.Voice.Spoken != null);

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight current)
        {
            scenes = director;
            panels = owner;
            clock = current;
        }

        internal void Capture(SavedPage page) => page.Write("passou", phase == Phase.Over);

        /// <summary>Quem saiu no meio da pancada pega outra ao voltar.</summary>
        internal void Restore(SavedPage page)
        {
            if (page.Is("passou")) phase = Phase.Over;
        }

        /// <summary>Repete a pancada a qualquer momento, para teste no F6.</summary>
        internal void Repeat()
        {
            Finish();
            repeated = true;
            Enter(Phase.Before);
        }

        private void Update()
        {
            if (phase == Phase.Over || panels == null || panels.Dialogue == null || panels.Player == null || clock == null) return;
            IslandDialogue dialogue = panels.Dialogue;
            bool due = repeated || dialogue.FirstMissionStarted && dialogue.MissionStep == FirstMission.Step.Notice;
            if (phase == Phase.Before)
            {
                if (!due)
                {
                    if (dialogue.FirstMissionStarted) phase = Phase.Over;
                    return;
                }
            }
            // Quem lê o aviso segue a missão. Nas cenas e à noite não há pancada, e o F6 também pode desligá-la.
            else if (!due || scenes.Staged || !IslandWeather.Raining)
            {
                Finish();
                return;
            }
            if (dialogue.Partner is { } partner && phase == Phase.Sheltered && !scenes.Party.Has(partner))
            {
                met.Add(partner);
                lastTalk = time;
            }
            if (scenes.Staged || !dialogue.Exploring) return;
            time += Time.deltaTime;
            switch (phase)
            {
                case Phase.Before:
                    Pour();
                    break;
                case Phase.Running:
                    Call();
                    break;
                case Phase.Sheltered:
                    Wait();
                    break;
            }
        }

        private void Pour()
        {
            IReadOnlyList<SmartObject> desks = SmartObjectRegistry.GetRegisteredObjects(objectId: HarbourDesk);
            warehouse = desks.Count > 0 ? scenes.Shelter.Nearest(desks[0].transform.position) : null;
            if (warehouse == null || clock.Hour < CoastalDayNight.DayStart || clock.Hour >= CoastalDayNight.DayEnd - 1f)
            {
                if (warehouse == null) Debug.LogWarning("FirstRain: Armazém do cais não encontrado.", this);
                phase = Phase.Over;
                return;
            }
            var arrival = FindFirstObjectByType<ArrivalRain>();
            HeavyRain.Shared().BeginShower(arrival != null);
            if (arrival != null) arrival.YieldToStorm();
            if (TryGetComponent(out FirstMissionGuide guide)) guide.LeavePier();
            FreyjaAudio.Play("Trovao_Rumor", AudioBus.Ambient, .8f, .08f, 0f, 0f);
            scenes.Party.Rally(warehouse);
            scenes.Shelter.Refuge = warehouse;
            Ask("Abrigue-se da chuva no Armazém do cais.");
            Enter(Phase.Running);
        }

        private void Call()
        {
            if (warehouse.ContainsPoint(panels.Player.position))
            {
                Ask("Espere a chuva passar e converse com quem está no armazém.");
                Enter(Phase.Sheltered);
                return;
            }
            if (calls < Calls.Length && time >= Calls[calls].At)
            {
                scenes.Voice.Say(Calls[calls].Speaker, Calls[calls].Text, calls < 2 ? panels.Dialogue.Spot("armazém", null) : null);
                calls++;
            }
            if (time >= LongestRun) Clear();
        }

        private void Wait()
        {
            if (!invited && time >= 1.5f)
            {
                invited = true;
                scenes.Voice.Say(Lara, "Enquanto não passa, conversa com o pessoal. Pergunta o nome antes da idade.");
            }
            if (met.Count >= Talks && time >= lastTalk + AfterTalkSeconds || time >= LongestStay) Clear();
        }

        private void Clear()
        {
            Finish();
            scenes.Voice.Say(Breno, panels.Dialogue.NoticeRead ? "Passou. Dá pra sair. Minha meia não concorda." : "Passou! E por que o Artur me queria no barco? Eu nem tinha feito nada ainda.");
            panels.RemindObjective();
        }

        private void Ask(string objective)
        {
            panels.Dialogue.Errand = objective;
            panels.RemindObjective();
        }

        private void Enter(Phase next)
        {
            phase = next;
            time = lastTalk = 0f;
            calls = 0;
            invited = false;
            met.Clear();
        }

        private void Finish()
        {
            bool raining = phase == Phase.Running || phase == Phase.Sheltered;
            phase = Phase.Over;
            repeated = false;
            if (!raining) return;
            IslandWeather.Raining = false;
            if (scenes.Party != null) scenes.Party.Rally(null);
            if (scenes.Shelter != null) scenes.Shelter.Refuge = null;
            if (panels != null && panels.Dialogue != null) panels.Dialogue.Errand = null;
        }

        private void OnDisable() => Finish();
    }
}
