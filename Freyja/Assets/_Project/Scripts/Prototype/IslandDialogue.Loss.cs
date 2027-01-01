using System.Linq;

namespace Freyja.Prototype
{
    // A manhã depois de uma morte: quem a vila cita, quem Nilo pode visitar e o que diz quem não é da família.
    public sealed partial class IslandDialogue
    {
        internal const string LossLead = "luto";

        /// <summary>Nilo já conversou com esta pessoa.</summary>
        internal bool HasMet(string name) => faces.All.Any(face => face.Name == name);

        /// <summary>Quem perdeu a vítima, com artigo, e o próximo passo do caderno; nulo, ninguém.</summary>
        internal static (string Mourner, string Lead)? VisitAfter(string victim) => victim switch
        {
            "Raul Marçal" => ("a Nina", "Nina perdeu o pai. Ver como ela está, perto da escadaria do largo."),
            "Lídia Pires" => ("a Bia", "Bia perdeu a mãe. Ver como ela está, no salão comunitário."),
            "Marina Costa" => ("a Inês", "Inês perdeu Marina. Ver como ela está. Ela faz visitas a domicílio."),
            "Teresa Faria" => ("a Clara", "Clara perdeu a mãe. Ver como ela está. Depois das 11h, ela fica no largo."),
            "Clara Faria" => ("a Teresa", "Teresa perdeu a filha. Ver como ela está, no salão comunitário."),
            "Joana Nogueira" => ("o Bento", "Bento perdeu Joana. Ver como ele está, na venda."),
            _ => null
        };

        /// <summary>Quem morreu ontem, ou nulo.</summary>
        private string LostYesterday => notebook.Find(entry => entry.Id == "morte_" + (StoryDay - 1))?.Source;

        private Resident NurseOnVisit => HasLead(LossLead) && LostYesterday == "Marina Costa"
            ? FindResident("Inês Costa") : null;

        // A enfermeira muda de casa durante o dia. Conferir ao abrir o caderno e ao bater, sem mudar a ordem dos passos.
        private static string NurseLocation(Resident nurse)
        {
            if (nurse.Anchor == null || !nurse.Anchor.gameObject.activeInHierarchy) return null;
            var position = nurse.Anchor.position;
            return BuildingReveal.At(position)?.DisplayName ?? FindNearestLandmark(position).Name;
        }

        private void RefreshNurseVisit()
        {
            if (NurseOnVisit is not { } nurse) return;
            string where = NurseLocation(nurse);
            if (where == null) return;
            string next = where == "Casa dos Costa" ? "Passar em casa, acima da casa dos Batista."
                : HouseAccess.IsPrivate(where) ? "Bater à porta da " + where + "."
                : "Procurá-la por aqui · " + where;
            leads[leads.FindIndex(lead => lead.Scene == LossLead)] = (LossLead, "Inês perdeu Marina. Ver como ela está. " + next);
        }

        /// <summary>Quem não é da família também sente a falta, uma vez, na manhã seguinte.</summary>
        internal static string Remembrance(string name, string victim) => (name, victim) switch
        {
            ("Vítor Gomes", "Marina Costa") => "Ontem a luz do cais acendeu atrasada. A Marina não atrasava.",
            ("Vítor Gomes", "Raul Marçal") => "Meu remo ficou na oficina. O Raul ia entregar hoje. … Deixa lá.",
            ("Vítor Gomes", "Lídia Pires") => "A Lídia me fez amarrar a última caixa duas vezes. Xinguei. Ela tinha razão.",
            ("Bento Nogueira", "Marina Costa") => "A encomenda da Marina chegou. Eu ia avisar hoje cedo. E ia cobrar o frete. … Não vou cobrar o frete.",
            ("Bento Nogueira", "Raul Marçal") => "Tenho um troco do Raul guardado. É da Nina agora. Já fui até a porta dela duas vezes. Voltei com o troco.",
            ("Bento Nogueira", "Lídia Pires") => "A lista de hoje veio sem a letra da Lídia. Li duas vezes, procurando a bronca.",
            ("Cecília Moura", "Marina Costa") => "Bati cedo na casa da Inês. Levei umas palavras por escrito. Ela agradeceu e voltou a separar os remédios. Não cheguei a ler.",
            ("Cecília Moura", "Raul Marçal") => "Passei pela Nina hoje cedo. Ela não parou o conserto. Fiquei ao lado. Não havia pauta.",
            ("Cecília Moura", "Lídia Pires") => "Acompanhei a Bia até o salão. Ela perguntou quem vai conferir os pedidos agora. Respondi que ia pôr na pauta. Ela tem onze anos.",
            _ => null
        };
    }
}
