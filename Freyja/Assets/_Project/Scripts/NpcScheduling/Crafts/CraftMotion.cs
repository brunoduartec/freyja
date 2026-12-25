using System;
using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>
    /// O gesto de um ofício (spec 245): por onde passam as mãos, o tronco e as peças, em metros a partir do ponto de
    /// trabalho, e quando sai cada efeito. Feito em Tools/Oficios245 e lido de Resources/Oficios/gestos.json.
    /// </summary>
    [Serializable]
    internal sealed class CraftMotion
    {
        public string id;
        public float seconds;
        [Tooltip("Mantém o clipe da ação (sentar, ajoelhar). Sem isso o corpo parte da pose de espera.")]
        public bool keepsClip;
        [Tooltip("Senta no assento do posto, ou ajoelha com os dois joelhos no chão, sem clipe.")]
        public bool sits, kneels;
        internal const int HandValues = 11;
        // Mãos: x y z da palma, para onde vão os dedos (3), para onde fica o dorso (3), quanto a mão fecha (0 a 1) e
        // quantos graus o cotovelo abre para fora.
        public string[] left, right;
        // Tronco: deslocamento do quadril (3), inclinar, torcer e pender, em graus.
        public string[] body;
        public string[] look;
        // Pé direito, a partir do chão do posto: x y z, ponta para baixo em graus e peso.
        public string[] foot;
        public CraftPiece[] pieces;
        public CraftCue[] cues;
        // Peça levada no caminho quando o turno acaba e o próximo posto é este.
        public string carries, carriesTo;

        /// <summary>Sem mãos no gesto, a ação mantém o objeto dela (a vara de Vítor).</summary>
        internal bool UsesHands => LeftHand != null || RightHand != null;

        internal CraftTrack LeftHand, RightHand, Body, Look, Foot;

        internal void Prepare()
        {
            LeftHand = CraftTrack.Parse(left, HandValues, seconds);
            RightHand = CraftTrack.Parse(right, HandValues, seconds);
            Body = CraftTrack.Parse(body, 6, seconds);
            Look = CraftTrack.Parse(look, 3, seconds);
            Foot = CraftTrack.Parse(foot, 5, seconds);
            foreach (CraftPiece piece in pieces ?? Array.Empty<CraftPiece>())
                piece.Path = CraftTrack.Parse(piece.path, 6, seconds) ?? throw new ArgumentException(id + ": peça sem lugar");
        }
    }

    [Serializable]
    internal sealed class CraftPiece
    {
        public string name;
        // "work", "left" ou "right".
        public string on;
        // x y z e giro em graus. Nas mãos, Z segue os dedos e Y o dorso.
        public string[] path;
        public float scale;
        // Janela em que a peça aparece. Iguais: sempre.
        public float from, to;

        internal CraftTrack Path;

        internal bool IsVisible(float time) => from == to || (from < to ? time >= from && time < to : time >= from || time < to);
    }

    [Serializable]
    internal sealed class CraftCue
    {
        public float at;
        public string effect, on;
        public float x, y, z;
        public int count;
    }

    /// <summary>Qual gesto toca em qual posto, e onde fica a superfície de trabalho a partir da pose.</summary>
    [Serializable]
    internal sealed class CraftPost
    {
        public string post, activity, npc, craft;
        public float x, y, z;
        // Altura do assento e quanto ele fica à frente da pose. Só para gestos sentados.
        public float seat, seatZ;

        internal Vector3 Work => new Vector3(x, y, z);
    }
}
