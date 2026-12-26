using System.Collections.Generic;
using Freyja.Audio;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using Freyja.SmartObjects;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Pancada curta no começo da M01 (spec 245): Lara e Breno correm para o Armazém do cais e chamam Nilo. Passa quando
    /// ele conversou com duas pessoas ou depois de um tempo. Criado pelo <see cref="CinematicDirector"/>, vive na cena:
    /// reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FirstRain : MonoBehaviour
    {
        private const float QuietSeconds = 1.5f, WarningSeconds = 2.6f;
        // Ninguém fica preso à chuva, nem quem não entra nem quem não conversa.
        private const float LongestRun = 60f, LongestStay = 75f;
        private const int Talks = 2;
        private const float AfterTalkSeconds = 3f;
        // Mesa de registro de Artur: está no Armazém, onde trabalha quase todo o cais. O aviso fica no galpão do píer, vazio.
        private const string HarbourDesk = "vida_registro";
        private const string Lara = CompanionHints.Lara, Breno = CompanionHints.Breno;

        private static readonly (float At, string Speaker, string Text)[] Calls =
        {
            (0f, Lara, "Corre, Nilo! Pro armazém!"),
            (4f, Breno, "Vem com a gente!"),
            (14f, Lara, "Nilo, aqui dentro! Você vai se encharcar!"),
            (32f, Breno, "Nilo! O armazém está aberto!")
        };

        private enum Phase { Before, Warning, Running, Sheltered, Over }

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

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight current)
        {
            scenes = director;
            panels = owner;
            clock = current;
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
            else if (!due || scenes.Staged || phase >= Phase.Running && !IslandWeather.Raining)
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
                    if (time >= QuietSeconds) Warn();
                    break;
                case Phase.Warning:
                    if (time >= WarningSeconds) Pour();
                    break;
                case Phase.Running:
                    Call();
                    break;
                case Phase.Sheltered:
                    Wait();
                    break;
            }
        }

        private void Warn()
        {
            IReadOnlyList<SmartObject> desks = SmartObjectRegistry.GetRegisteredObjects(objectId: HarbourDesk);
            warehouse = desks.Count > 0 ? scenes.Shelter.Nearest(desks[0].transform.position) : null;
            if (warehouse == null || clock.Hour < CoastalDayNight.DayStart || clock.Hour >= CoastalDayNight.DayEnd - 1f)
            {
                if (warehouse == null) Debug.LogWarning("FirstRain: Armazém do cais não encontrado.", this);
                phase = Phase.Over;
                return;
            }
            FreyjaAudio.Play("Trovao_Rumor", AudioBus.Ambient, .8f, .08f, 0f, 0f);
            scenes.Voice.Say(Breno, "Ih, olha o céu. Lá vem água.");
            Enter(Phase.Warning);
        }

        private void Pour()
        {
            HeavyRain.Shared().Raining = true;
            scenes.Party.Rally(warehouse);
            scenes.Shelter.Refuge = warehouse;
            Ask("Corra para o Armazém do cais.");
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
                scenes.Voice.Say(Calls[calls].Speaker, Calls[calls].Text);
                calls++;
            }
            if (time >= LongestRun) Clear();
        }

        private void Wait()
        {
            if (!invited && time >= 1.5f)
            {
                invited = true;
                scenes.Voice.Say(Lara, "Enquanto não passa, conversa com o pessoal.");
            }
            if (met.Count >= Talks && time >= lastTalk + AfterTalkSeconds || time >= LongestStay) Clear();
        }

        private void Clear()
        {
            Finish();
            scenes.Voice.Say(Breno, panels.Dialogue.NoticeRead ? "Passou. Dá para sair." : "Passou! Agora o aviso, lá no galpão do cais.");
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
