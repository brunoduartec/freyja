using Freyja.Environment;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// As regras da ilha no primeiro dia (spec 259). Quem conta é Dalva. Se até as 10h30 Nilo não a ouviu, os amigos
    /// repetem o que escutaram na fonte: ninguém joga sem saber do prazo nem do lagarto.
    /// </summary>
    internal sealed class FirstRules : CampaignMission
    {
        internal const string Record = "Regras";
        internal const float Hour = 10.5f;
        private const float Pause = 1f;

        internal static readonly CompanionHints.Line[] Told =
        {
            CompanionHints.Says(CompanionHints.Breno, "Nilão, ouvi na fonte: são três dias. No terceiro sol a ilha fecha a conta."),
            CompanionHints.Says(CompanionHints.Lara, "E quem acorda trocado só volta com um bicho rosa na mão. Anota isso, gênio."),
            CompanionHints.Says(CompanionHints.Lara, "Ah, o jeito de falar também se anota. Se alguém mudou, é pista.")
        };

        internal const string Text = "Breno e Lara ouviram na fonte: tem dia em que o galo canta e alguém acorda sem ser quem é. Um bicho rosa, " +
            "na mão dessa pessoa, traz ela de volta. São três dias. No terceiro pôr do sol, a ilha fecha a conta.";

        private int next;
        private float quietSince = -1f, nextCheck;

        protected override void Prepare() { }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .25f;
            if (Board.Paused || Campaign.Day != 1) return;
            if (Dialogue.HasEntry("VillageBelief")) Dialogue.CloseLead(Record);
            // Com Dalva ouvida, sobra só o lembrete de Lara sobre o jeito de falar.
            if (next == 0 && Dialogue.HasEntry("VillageBelief")) next = Told.Length - 1;
            if (next >= Told.Length || next == 0 && (Clock.Hour < Hour || Clock.Hour >= CoastalDayNight.DayEnd)) return;
            if (!Scenes.Free || Board.Running || !Scenes.Voice.Rested(0f))
            {
                quietSince = -1f;
                return;
            }
            if (quietSince < 0f) quietSince = Time.unscaledTime;
            if (Time.unscaledTime - quietSince < Pause) return;
            quietSince = -1f;
            CompanionHints.Line line = Told[next++];
            Scenes.Voice.Say(line.Speaker, line.Text);
            if (next != 2) return;
            Dialogue.Note(Record, false, "Conversa na fonte", "Largo", Text);
            Dialogue.SetLead(Record, "Perguntar a Dalva Seixas o que a vila esconde quando o galo canta.");
        }

        internal override void Capture(SavedPage page) => page.Write("dito", next);

        internal override void Restore(SavedPage page) => next = page.Count("dito");
    }
}
