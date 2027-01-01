using Freyja.Prototype.Missions;
using Freyja.NpcScheduling.Unity;
using UnityEngine;

namespace Freyja.Prototype
{
    // O que Lara e Breno podem ler do caderno para dar uma dica (spec 244). Nada aqui escreve nele.
    public sealed partial class IslandDialogue
    {
        // O segredo de Joaquim é só de Nilo (M08), e o aviso do sino das quatro já aponta o possuído do dia.
        private static readonly string[] unshared = { "C16", "E03" };

        /// <summary>O jogador anda pela ilha ou usa um banco, sem painel nem conversa.</summary>
        internal bool Exploring => CanExplore;

        /// <summary>Lara ou Breno pode responder agora, e o atalho vale ser lembrado.</summary>
        internal bool OffersHints => cinematics != null && cinematics.Voice != null && cinematics.Voice.Available;
        internal bool HintAsked => cinematics != null && cinematics.Voice != null && cinematics.Voice.Asked;

        internal bool HasEntry(string id) => notebook.Exists(entry => entry.Id == id);

        /// <summary>Cresce ou muda sempre que Nilo descobre algo ou chega a um lugar novo.</summary>
        internal Vector3Int Progress => new Vector3Int(notebook.Count, visitedPlaces.Count, leads.Count);

        // Nuno pode deixar o píer antes das nove. O lugar real vem antes do turno na agenda.
        private (string Place, string Task) NunoNow()
        {
            if (nuno == null) return default;
            string place = BuildingReveal.At(nuno.position)?.DisplayName ?? FindNearestLandmark(nuno.position).Name;
            string task = nuno.TryGetComponent(out NpcActivityController routine) ? routine.CurrentIntent?.TargetId : null;
            return (place, task);
        }

        private bool LizardEscaped => leads.Exists(lead => lead.Scene == GardenLead);

        /// <summary>Nilo está com o lagarto ou já o perdeu uma vez. Abre as perguntas sobre ele a quem pulou Dalva.</summary>
        internal bool CaughtLizard => CarryingLizard || LizardEscaped;

        internal CompanionHints.Known Hints(float hour) => new CompanionHints.Known
        {
            Mission = MissionStep,
            Nuno = MissionStep == FirstMission.Step.Nuno ? NunoNow() : default,
            Hour = hour,
            SeekingWedge = SeekingWedge,
            FirstDay = Today(1),
            PageDropped = cinematics != null && cinematics.HasPlayed("M02_FolhaRasgada"),
            PageRead = HasEntry("E11"),
            RosaOnNames = Knows(EntryId.RosaCrossedNames),
            CaioOnNames = Knows(EntryId.CaioSentAway),
            RosaOnGarden = Knows(EntryId.RosaGarden),
            Trail = HasEntry("E15"),
            Garden = Missions?.Get<LureMission>()?.GardenHint,
            CaioOnLizard = Knows(EntryId.CaioLizard),
            CarryingLunch = Lunch != null && Lunch.Carrying,
            Carrying = CarryingLizard,
            Escaped = LizardEscaped,
            Cured = Cured(1),
            ArturBack = Freed("Artur Marçal"),
            RosaAfterCure = Knows(EntryId.RosaAfterCure),
            PatrolNear = cinematics != null && cinematics.PatrolWithin(player.position, 24f),
            Nearby = Missions != null ? Missions.Get<MineMission>()?.MouthHint : null,
            AskJoaquim = Knows(EntryId.VillageBelief) && !Knows(EntryId.LizardCalms),
            LizardUnexplained = CaughtLizard && !Knows(EntryId.LizardCalms),
            Lead = LatestSharedLead.Text,
            Own = Missions != null ? Missions.HintFor(LatestSharedLead.Id) : null
        };

        private (string Id, string Text) LatestSharedLead
        {
            get
            {
                for (int i = leads.Count - 1; i >= 0; i--)
                    if (System.Array.IndexOf(unshared, leads[i].Scene) < 0) return (leads[i].Scene, leads[i].Text);
                return default;
            }
        }
    }
}
