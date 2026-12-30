#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // O que o roteiro automático usa das conversas e do caderno, pelos mesmos passos de quem joga.
    public sealed partial class IslandDialogue
    {
        /// <summary>Moradores vivos, fora os dois amigos.</summary>
        internal List<string> Villagers()
        {
            var names = new List<string>();
            foreach (Resident resident in residents)
                if (Accusations.CanBeAccused(resident.Name) && resident.Anchor != null && !IsDeadResident(resident.Name))
                    names.Add(resident.Name);
            return names;
        }

        /// <summary>Põe Nilo ao alcance da pessoa, no mesmo cômodo e sem parede no meio.</summary>
        internal bool Approach(string name)
        {
            Resident resident = FindResident(name);
            return resident?.Anchor != null && CampaignRehearsal.StandBy(player, resident.Anchor.position, () => InReach(resident) && !Flees(resident));
        }

        /// <summary>Faz todas as perguntas que a pessoa aceita agora. Negativo: a conversa não abriu.</summary>
        internal int Interview(string name)
        {
            Resident resident = FindResident(name);
            if (resident == null || !CanExplore || !InReach(resident) || Flees(resident)) return -1;
            OpenConversation(resident);
            int asked = 0;
            for (; asked < 60 && speaker != null; asked++)
            {
                Topic next = System.Array.Find(speaker.Topics, topic => topic.Do == null && !askedTopics.Contains(topic) && IsAvailable(topic));
                if (next == null) break;
                SelectTopic(next);
            }
            LeaveTalk();
            return asked;
        }

        /// <summary>Escolhe um assunto pela pergunta, também os que encerram a conversa.</summary>
        internal bool Choose(string name, string question)
        {
            Resident resident = FindResident(name);
            if (resident == null || !CanExplore || !InReach(resident)) return false;
            OpenConversation(resident);
            Topic topic = System.Array.Find(speaker.Topics, one => one.Question == question && !askedTopics.Contains(one) && IsAvailable(one));
            if (topic != null) SelectTopic(topic);
            // O que encerra a conversa já a fechou e pode ter aberto outra tela.
            LeaveTalk();
            return topic != null;
        }

        internal void LeaveTalk()
        {
            if (HasLocalModal) ClosePanel();
        }

        /// <summary>Abre o caderno, escolhe o rosto e as duas peças e escreve a acusação, com a página desenhada a cada passo.</summary>
        internal IEnumerator WriteAccusation(string name, string first, string second)
        {
            if (!OpenNotebook()) yield break;
            yield return new WaitForSecondsRealtime(NotebookOpeningSeconds + .2f);
            SelectNotebookView(NotebookView.Hypotheses);
            yield return null;
            if (CanAccuse && AccusableFaces().Exists(face => face.Name == name) && FindEntry(first) != null && FindEntry(second) != null)
            {
                BeginAccusation();
                yield return null;
                ChooseAccused(name);
                accusationPieces.Clear();
                yield return null;
                ChooseAccusationPiece(FindEntry(first));
                ChooseAccusationPiece(FindEntry(second));
                yield return null;
                FinishAccusation();
                yield return null;
            }
            LeaveTalk();
        }

        internal bool Accuses(string name) => AccusationAgainst(name) != null;

        /// <summary>A última acusação contra a pessoa está riscada no caderno.</summary>
        internal bool Struck(string name)
        {
            for (int i = accusations.All.Count - 1; i >= 0; i--)
                if (accusations.All[i].Resident == name) return accusations.All[i].Fallen;
            return false;
        }
    }
}
#endif
