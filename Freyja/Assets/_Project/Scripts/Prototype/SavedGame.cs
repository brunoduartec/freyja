using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// A partida como vai para o disco (spec 245). Só dados: cada sistema lê e escreve a sua parte. Campo novo é aceito
    /// sem mudar <see cref="SaveFile.Version"/>; mudança de sentido, não.
    /// </summary>
    [Serializable]
    internal sealed class SavedGame
    {
        [Serializable]
        internal struct Entry
        {
            public string Id, Source, Location, Content, Time;
            public bool Testimony;
        }

        [Serializable]
        internal struct Lead
        {
            public string Scene, Text;
        }

        [Serializable]
        internal struct Face
        {
            public string Name, Place, Landmark, Time;
        }

        [Serializable]
        internal struct Accusation
        {
            public int Day;
            public string Resident, First, Second;
            public bool Fallen;
        }

        [Serializable]
        internal struct Item
        {
            public string Id, Name, Origin;
            public int Quantity;
        }

        [Serializable]
        internal struct Happening
        {
            public string Name;
            public bool Running, Traced;
            public float StartedAt;
        }

        [Serializable]
        internal struct Said
        {
            public string Who, Text;
        }

        [Serializable]
        internal struct Number
        {
            public string Name;
            public float Value;
        }

        public int Version;

        // Tempo. O dia do calendário move as rotinas; o da campanha, a história.
        public float Hour;
        public int CalendarDay = 1, Day = 1;
        public List<string> DayFlags = new();

        public Vector3 Position;
        public float Yaw;
        public List<Vector3> Trail = new();

        // Cenas: tocadas, fora da espera, com a janela de horário já aberta e as que deixaram pista no mundo.
        public List<string> Played = new(), Spent = new(), Opened = new(), Left = new();
        public List<Happening> Events = new();

        public List<string> Dead = new();
        public string Victim = string.Empty;
        public bool SunSeen;
        // Quem amanheceu estranho no primeiro dia, quem morreu na véspera e o que Lara ainda vai dizer disso.
        public string Suspect = string.Empty, Lost = string.Empty, Remark = string.Empty;

        public bool LizardHeld, LizardSpent, LizardMoved;
        public Vector3 LizardHome;

        public List<Entry> Notebook = new();
        public List<Lead> Leads = new();
        public List<Face> Faces = new();
        public List<string> Asked = new(), NamedPlaces = new(), VisitedPlaces = new();
        public string Hypothesis = string.Empty, Pinned = string.Empty;
        public List<Accusation> Accusations = new();
        // Lacunas da aba Ilha: Who é a frase, Text as palavras.
        public List<Said> Answers = new();
        public int DrawingDay = -1;
        public bool MissionStarted;

        // Quem já se apresentou, o que cada um já disse e a resposta que ficou no meio hoje.
        public List<string> Known = new(), Wondered = new();
        public List<Said> Heard = new(), Unfinished = new();
        // O que cada um disse hoje, para anotar o jeito: “!” na frente, a fala saiu mudada.
        public List<Said> Manners = new();
        // O que sustentou a cura provada de cada dia; Who é o dia.
        public List<Said> Reasons = new();

        public List<Item> Items = new();
        public List<string> Collected = new();

        public bool LaraGuided, HintAsked;
        // Compared: pares do caderno que o jogador já pôs lado a lado.
        public List<string> Commented = new(), Compared = new();

        /// <summary>Missões, polícia e outros estados pequenos, pelo <see cref="SavedPage"/>.</summary>
        public List<string> Facts = new();
        public List<Number> Numbers = new();

        /// <summary>“Dia 2 · 14:20”.</summary>
        internal string Label
        {
            get
            {
                int minute = Mathf.FloorToInt(Hour * 60f);
                return $"Dia {Day} · {minute / 60:00}:{minute % 60:00}";
            }
        }
    }
}
