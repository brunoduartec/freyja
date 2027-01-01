using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M07 · Embarque adiado: no cais, Nilo escolhe no caderno as duas peças que convencem Nuno e Artur. A cena
    /// "Lado a lado" espera essa escolha.
    /// </summary>
    internal sealed class PierMission : CampaignMission
    {
        private const string Lead = "M07_Cais", Scene = "M07_LadoALado", Deal = "M07_Adiado", Register = "M04_Registro", Boat = "M07_Barco";
        private static readonly Vector3 Stand = new Vector3(366f, 1.52f, -49.6f);
        private bool settled;

        /// <summary>Ivo está curado e falta convencer o cais.</summary>
        internal bool Arguing => Campaign.Day == 3 && Campaign.CuredToday && !settled;
        internal override bool Holds(string scene) => scene == Scene && !settled;

        // O cais fica livre para a discussão: a dupla sobe a encosta.
        internal override QuietZone? Quiet => Arguing ? new QuietZone(Stand, 12f, true) : (QuietZone?)null;

        /// <summary>O que Nilo pode pôr no atril e a resposta de quem ouve.</summary>
        private static readonly (string Record, string Name, string Reply)[] Papers =
        {
            ("Aviso", "O aviso do atril, com o visto", null),
            (Register, "O registro da manhã de Celina", null),
            ("M02_Registro", "O registro do primeiro dia", "Nuno: “Essa página diz quem estava em terra naquele dia. O que fazer quando sobra gente… não tem coluna, seu Nilo.”"),
            ("C13", "A mala que Ivo não lembra de ter feito", "Artur: “A mala eu também vi. Você viu o Ivo arrumando? A que horas? Então.”"),
            ("C14", "O casaco do bebê", "Artur: “Acha que eu não quero que ele veja o filho nesse casaco? Agora me diz como é que eu fecho a conta!”"),
            ("TiraAzul", "Ivo na escadaria", "Bento: “A obra se resolve, freguês, tudo tem preço. Quem fica em terra é outra conversa.”"),
            ("M05_Etiqueta", "A etiqueta riscada de Luana", "Nuno: “Tecnicamente, isso é da escola. Aqui a conta é outra.”"),
            ("BlueRibbon", "A tira azul na manga de Ivo", "Nuno: “A tira mostra quem a vila escolheu. Eu preciso saber quem entra na conta. São duas vias diferentes.”")
        };

        protected override void Prepare()
        {
            Spot(Stand, 3f, () => Arguing ? "Defender que Ivo fique" : null, Argue, reaching: true);
            Func<bool> offered = () => Campaign.Day == 3 && !Campaign.CuredToday && Campaign.Police.Present && !Campaign.Police.Called;
            const string away = "Dá pra tirar os dois da vila por um tempo?";
            Talk("Nuno Pires", away,
                "Mentir eu não minto. O barco de mantimentos volta hoje, e a tripulação viu o barco de vocês. Eu conto isso a eles. Vão querer esperar na ponta do píer.",
                Boat, offered, Campaign.Police.Call);
            Talk("Lídia Pires", away,
                "Os pedidos chegam no barco de hoje, e foi a tripulação dele que viu o barco. Digo que alguém tem de conferir a carga. Eles não saem do píer enquanto eu não riscar a última linha.",
                Boat, offered, Campaign.Police.Call);
        }

        private void Update()
        {
            // Com Ivo curado, a espera pelo barco acabou.
            if (Campaign.Police.Called && Campaign.CuredToday) Campaign.Police.Dismiss();
            if (Arguing && !Dialogue.HasLead(Lead))
                Dialogue.SetLead(Lead, "No cais, convencer Nuno e Artur a adiar o embarque de Ivo. Levar duas peças do caderno.");
            else if (!Arguing && Dialogue.HasLead(Lead)) Dialogue.SetLead(Lead, null);
        }

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null : Dialogue.HasEntry(Register)
            ? CompanionHints.Make("M07-cais", CompanionHints.Says("Lara", "O aviso expulsa. O registro diz que quem dorme a bordo não conta. Junta os dois.")).Toward(Stand + Vector3.up)
            : CompanionHints.Make("M07-livro", CompanionHints.Says("Breno", "O livro do Armazém tem as manhãs antigas. Acha uma que passou de trinta. Com café."));

        private void Argue()
        {
            var papers = new List<(string, string, string)>();
            foreach (var paper in Papers) if (paper.Record == "Aviso" || Dialogue.HasEntry(paper.Record)) papers.Add(paper);
            Dialogue.OpenScreen(new PiecesScreen(papers, Dialogue.HasEntry(Register) ? null
                : "Nuno: “E o que o registro diz disso? O livro está no Armazém, seu Nilo. Eu não falei pra abrir. Falei onde fica.”", Agree));
        }

        private void Agree()
        {
            settled = true;
            Dialogue.SetLead(Lead, null);
            MissionBoard.Sound("Etapa");
            Dialogue.Note(Deal, false, "Aviso e registro", "Cais", "O aviso mandava embora quem passasse de trinta em terra. O registro mostra que quem ficou a bordo não contou. Nós três dormimos no barco, os dois policiais na lancha. O embarque de Ivo foi adiado.");
            Board.Win("Embarque adiado", "Os visitantes e a dupla passam a noite a bordo", Stand);
        }

        internal override void Capture(SavedPage page) => page.Write("adiado", settled);
        internal override void Restore(SavedPage page) => settled = page.Is("adiado");

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get { yield return ("M07: embarque adiado", () => { if (!settled) Agree(); }); }
        }
    }

    /// <summary>Escolher no caderno duas peças que, juntas, sustentam um pedido.</summary>
    internal sealed class PiecesScreen : MissionScreen
    {
        private readonly List<(string Record, string Name, string Reply)> papers;
        private readonly List<int> chosen = new List<int>();
        private readonly Action agreed;
        private string reply;

        internal PiecesScreen(List<(string, string, string)> papers, string first, Action agreed)
        {
            this.papers = papers;
            this.agreed = agreed;
            reply = first ?? "Artur: “O aviso é claro. Quer que ele fique? Me mostra por quê. Anda.”";
        }

        internal override void Draw(float width, float height)
        {
            var sheet = new Rect(width * .5f - 300f, 20f, 600f, height - 96f);
            Owner.ScreenSheet(width, height, sheet, "Duas peças, lado a lado");
            float y = sheet.y + 88f;
            for (int i = 0; i < papers.Count; i++)
            {
                int index = i;
                Owner.ScreenOption(new Rect(sheet.x + 44f, y, sheet.width - 88f, 32f), papers[i].Name, () => Choose(index), chosen.Contains(i));
                y += 37f;
            }
            Owner.ScreenText(new Rect(sheet.x + 44f, y + 10f, sheet.width - 88f, 0f), reply);
            Owner.ScreenBack(width, sheet.yMax + 14f);
        }

        internal void Choose(int index)
        {
            if (!chosen.Remove(index)) chosen.Add(index);
            MissionBoard.Sound("Pagina_Folha", .5f);
            if (chosen.Count < 2) return;
            int wrong = chosen.Find(piece => papers[piece].Reply != null);
            bool right = chosen.TrueForAll(piece => papers[piece].Reply == null);
            if (right)
            {
                Closed = agreed;
                Owner.CloseScreen();
                return;
            }
            reply = papers[wrong].Reply;
            // A peça que serve fica no atril; a outra volta para o caderno.
            chosen.RemoveAll(piece => papers[piece].Reply != null);
            MissionBoard.Sound("Negar", .5f);
        }
    }
}
