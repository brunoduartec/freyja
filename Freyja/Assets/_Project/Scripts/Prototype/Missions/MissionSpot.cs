using System;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>Lugar onde o botão de agir faz alguma coisa de uma missão (spec 243).</summary>
    internal sealed class MissionSpot
    {
        private readonly Func<Vector3> place;
        private readonly Func<string> label;
        internal readonly Action Act;
        internal readonly float Range;
        /// <summary>Atravessa muros baixos e portas: para objetos presos à parede ou atrás de uma borda.</summary>
        internal bool Reaching;
        /// <summary>Some depois de usado: passa na frente de quem está ao lado, sem prender a conversa.</summary>
        internal bool Once;
        /// <summary>Deixar ou recolher a fruta na horta.</summary>
        internal bool Bait;
        /// <summary>Mexer por mexer: qualquer outra ação passa na frente.</summary>
        internal bool Idle;
        /// <summary>O objeto que o contorno marca (spec 245); nulo, o lugar não tem um.</summary>
        internal Func<Transform> Thing;

        /// <param name="label">O que o botão faz agora; nulo, o lugar não oferece nada.</param>
        internal MissionSpot(Func<Vector3> place, float range, Func<string> label, Action act)
        {
            this.place = place;
            this.label = label;
            Range = range;
            Act = act;
        }

        // Folga para o que fica sobre a mesma peça, como o aviso e o atril.
        private const float SamePiece = .4f;

        /// <summary>A tarefa está tão perto de quem joga quanto a pista: o botão é dela.</summary>
        internal static bool Wins(Vector3 player, Vector3 task, Vector3 clue) => Flat(task - player) <= Flat(clue - player) + SamePiece;

        internal bool WinsAgainst(Vector3 player, Vector3 clue, string unreadClue) =>
            !(Bait && unreadClue == "E15") && Wins(player, Place, clue);

        private static float Flat(Vector3 way) => new Vector2(way.x, way.z).magnitude;

        internal Vector3 Place => place();
        internal string Label => label();
    }

    /// <summary>Assunto que uma missão acrescenta à conversa de um morador.</summary>
    internal sealed class MissionTalk
    {
        internal readonly string Resident, Question, Answer;
        /// <summary>Id do registro no caderno; nulo, a resposta não é anotada.</summary>
        internal string Record;
        internal bool Observation;
        /// <summary>A resposta de quem está possuído, sem o jeito de sempre; nulo, vale a outra.</summary>
        internal string Plain;
        internal Func<bool> When;
        /// <summary>Acontece junto com a resposta.</summary>
        internal Action Then;
        /// <summary>Encerra a conversa e faz isto, em vez de responder.</summary>
        internal Action Do;

        internal MissionTalk(string resident, string question, string answer)
        {
            Resident = resident;
            Question = question;
            Answer = answer;
        }
    }

    /// <summary>O que o alto da tela mostra durante um desafio.</summary>
    internal readonly struct MissionMeter
    {
        internal readonly string Icon, Text;
        /// <summary>Segundos que faltam; negativo, sem cronômetro.</summary>
        internal readonly float Seconds;
        /// <summary>Quanto da barra está cheio; negativo, sem barra.</summary>
        internal readonly float Share;

        internal MissionMeter(string icon, string text, float seconds = -1f, float share = -1f)
        {
            Icon = icon;
            Text = text;
            Seconds = seconds;
            Share = share;
        }
    }
}
