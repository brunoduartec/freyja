using System;
using System.Collections.Generic;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// Três escolhas lembradas (spec 256): a rede de Celina, a etiqueta de Luana e a tira de Ivo. Nenhuma trava nada;
    /// alguém se lembra dela no dia seguinte. Também põe na mesa da festa o que Nilo consertou com os moradores.
    /// </summary>
    internal sealed class VillageChoices : CampaignMission
    {
        internal const string Net = "EscolhaRede", Tag = "EscolhaEtiqueta", Ribbon = "EscolhaTira";
        private const string Rosa = "Rosa Marçal", Luana = "Luana Batista", Sara = "Sara Faria";

        // Zero: não escolheu. Um: terminou, devolveu, queimar. Dois: deixou, guardou, costurar.
        private int net, tag, ribbon;
        private GameObject returned;

        private bool Cured(int day) => Scenes.HasPlayed(Prototype.Campaign.Cure(day));
        private bool NetOpen => Campaign.Day == 1 && net == 0 && Dialogue.HasEntry("Celina");
        private bool TagOpen => Campaign.Day == 2 && tag == 0 && Dialogue.Has(VoiceMission.Label) && Dialogue.HasEntry("M05_Sara");
        private bool RibbonOpen => Campaign.Day == 3 && ribbon == 0 && Cured(3) &&
            (Dialogue.HasEntry("BlueRibbon") || Dialogue.HasEntry("TiraAzul") || Dialogue.HasEntry("M01_Tira"));

        protected override void Prepare()
        {
            Talk(Rosa, "Posso terminar a última carreira da rede da Celina?",
                "Termina. Devagar, que essa malha é dela. Não é assim, é assim. … Pronto. Agora não me olha, criatura.",
                when: () => NetOpen, then: () => SettleNet(1), plain: "Pode terminar. É a última carreira.");
            Talk(Rosa, "Acho que a rede da Celina pode ficar como está.",
                "Então fica. Falta uma carreira e eu sei contar, muito obrigada. Agora larga essa ponta.",
                when: () => NetOpen, then: () => SettleNet(2), plain: "Está bem. Fica como está.");

            Spot(VoiceMission.Desk, 1.9f, () => TagOpen ? "Olhar a mesa de Luana" : null, () => Dialogue.OpenScreen(new TagScreen(this)), reaching: true);

            // Nada sai da manga antes da festa: as falas sobre a tira continuam valendo até lá.
            Talk("Ivo Batista", "Na festa, vamos desamarrar essa tira e queimar?",
                "Queimar? Na frente de todo mundo? … Tá, menino. Na festa você desata, que o nó não fui eu que dei. E eu seguro a manga.",
                when: () => RibbonOpen, then: () => SettleRibbon(1));
            Talk("Ivo Batista", "Na festa, e se a tira for costurada na toalha da mesa?",
                "Na toalha? Onde a vila toda apoia o cotovelo? … Gostei, menino. A Helena vai reclamar do meu ponto. Deixa que ela costura.",
                when: () => RibbonOpen, then: () => SettleRibbon(2));

            Dialogue.AddMood(Rosa, () => Campaign.Day != 2 || net == 0 ? null
                : Prototype.Campaign.Possessed(1) == Rosa && !Cured(1) ? net == 1 ? "A rede está pronta. Não fui eu que terminei." : "A rede continua lá. Falta uma carreira."
                : net == 1 ? "Conferi teu nó com o olho esquerdo fechado, que nem ela. Tá torto, criatura. Não vou desmanchar."
                : "A rede amanheceu igual, faltando uma carreira. Passei a mão nela e não chorei, viu? Comeu, criatura?");
            // Sem a cura, quem repara na mesa é Sara.
            Dialogue.AddMood(Luana, () => Campaign.Day != 3 || tag == 0 || !Cured(2) ? null
                : tag == 1 ? "Foi você que pôs a etiqueta riscada na minha mesa? Tá. Fiz outra, virada pra porta. Essa eu não risco."
                : "Cadê a minha etiqueta? Ficou com você? Tá. Então alguém viu o risco. Não mostra pra minha mãe.");
            Dialogue.AddMood(Sara, () => Campaign.Day != 3 || tag == 0 || Cured(2) ? null
                : tag == 1 ? "Vamos por partes. A etiqueta voltou pra mesa dela. Não tive coragem de jogar fora. Obrigada, turma. … Nilo."
                : "A mesa da Luana está sem nome. Você ficou com a etiqueta, não foi? Então cuida dela até ela perguntar.");
            Dialogue.AddMood("Helena Batista", () => Campaign.Day != Prototype.Campaign.LastDay + 1 || ribbon == 0 ? null
                : ribbon == 1 ? "Queimou! Fedeu a pano velho e o Ivo passou a noite olhando a manga. Eu não reclamei. Anota essa, Nilo!"
                : "Costurei a tira na toalha! Meu ponto, não o dele. Quem quiser ela de volta que leve a mesa junto, Nilo!");
        }

        private void SettleNet(int choice)
        {
            net = choice;
            MissionBoard.Sound("Item_Pano", .6f);
            Dialogue.Note(Net, false, "Rede de Celina", "Vila", choice == 1 ? "Terminei a última carreira da rede que Celina deixou."
                : "Deixei a rede de Celina com a última carreira por fazer.");
        }

        internal void SettleTag(int choice)
        {
            tag = choice;
            MissionBoard.Sound("Item_Pano", .6f);
            if (choice == 1) Dialogue.Take(VoiceMission.Label);
            ShowReturned();
            Dialogue.Note(Tag, false, "Etiqueta de mesa", "Sala de aula", choice == 1 ? "Devolvi a etiqueta riscada à mesa de Luana."
                : "Guardei comigo a etiqueta riscada de Luana.");
        }

        private void SettleRibbon(int choice)
        {
            ribbon = choice;
            Dialogue.Note(Ribbon, false, "Tira de Ivo", "Vila", choice == 1 ? "Combinei com Ivo: na festa, a tira sai da manga e vai para o fogo."
                : "Combinei com Ivo: na festa, a tira sai da manga e vai costurada na toalha da mesa.");
        }

        // De volta à mesa ela é só cenário: não se pega de novo.
        private void ShowReturned()
        {
            if (returned == null && tag == 1) returned = Put(VoiceMission.Label, VoiceMission.Desk, -20f);
            if (returned != null) returned.SetActive(tag == 1);
        }

        /// <summary>Põe sobre a mesa da cena da festa o que ela tem para mostrar; some junto com a cena.</summary>
        internal void Furnish(CinematicTake take)
        {
            var tables = new List<float>();
            var busy = new List<Vector2>();
            foreach (CinematicScript.Prop prop in take.Script.Props)
            {
                if (!string.IsNullOrEmpty(prop.Role) || prop.Prefab == null) continue;
                if (prop.Prefab.name.Contains("mesa")) tables.Add(prop.Position.x);
                else if (prop.Position.y > .2f) busy.Add(new Vector2(prop.Position.x, prop.Position.z));
            }
            // Onde alguém pousa o que trouxe.
            foreach (CinematicScript.Beat beat in take.Script.Beats)
                if (beat.Kind == CinematicScript.Move.Offer) busy.Add(new Vector2(beat.Target.x, beat.Target.z));
            List<string> dishes = FeastTable.Dishes(net == 1, Board.Get<FeastMission>().PathLit, ribbon == 2,
                Dialogue.HasEntry(PumpMission.Canal), Dialogue.HasEntry);
            dishes.AddRange(Board.Get<FeastMission>().Keepsakes);
            foreach ((string model, Vector3 place) in FeastTable.Lay(dishes, tables, busy))
                take.Furnish(Put(model, take.Script.Anchor + place));
        }

        internal override void Capture(SavedPage page)
        {
            page.Write("rede", net);
            page.Write("etiqueta", tag);
            page.Write("tira", ribbon);
        }

        internal override void Restore(SavedPage page)
        {
            net = page.Count("rede");
            tag = page.Count("etiqueta");
            ribbon = page.Count("tira");
            ShowReturned();
        }
    }

    /// <summary>A mesa de Luana: devolver a etiqueta ou ficar com ela. Fechar sem escolher deixa para depois.</summary>
    internal sealed class TagScreen : MissionScreen
    {
        private readonly VillageChoices choices;

        internal TagScreen(VillageChoices choices) => this.choices = choices;

        internal override void Draw(float width, float height)
        {
            var sheet = new Rect(width * .5f - 300f, height * .5f - 170f, 600f, 300f);
            Owner.ScreenSheet(width, height, sheet, "A mesa de Luana");
            float x = sheet.x + 46f;
            Owner.ScreenText(new Rect(x, sheet.y + 94f, sheet.width - 92f, 0f), "Na mesa ficou o lugar vazio da etiqueta. Ela está na bolsa.");
            Owner.ScreenOption(new Rect(x, sheet.y + 170f, sheet.width - 92f, 36f), "Devolver à mesa dela", () => Choose(1));
            Owner.ScreenOption(new Rect(x, sheet.y + 218f, sheet.width - 92f, 36f), "Guardar comigo", () => Choose(2));
            Owner.ScreenBack(width, sheet.yMax + 12f);
        }

        private void Choose(int choice)
        {
            choices.SettleTag(choice);
            Owner.CloseScreen();
        }
    }

    /// <summary>O que vai à mesa da festa e onde, sem cena.</summary>
    internal static class FeastTable
    {
        /// <summary>Altura do tampo, e meio comprimento e meia largura da mesa coletiva.</summary>
        internal const float Top = .47f, HalfTable = .75f, HalfDepth = .46f;
        // Meia medida do que já está na mesa: um lampião ou o que alguém pousa.
        internal const float Busy = .17f;

        private static readonly string[] Maura = { "MauraCaneca:Caneca_Colada", "MauraPote:Pote_Sementes", "MauraManta:Manta_Bordada",
            "MauraTampa:Tampa_Vasilha", "MauraAgulha:Agulha_Osso" };

        // Lugar preferido ao longo da mesa e meia medida de cada modelo.
        private static readonly Dictionary<string, (float X, float HalfX, float HalfZ)> Models = new()
        {
            ["Jarra_Flores"] = (-.85f, .09f, .07f), ["Vela_Mesa"] = (1.25f, .08f, .08f), ["Toalha_Remendada"] = (2.3f, .18f, .13f),
            ["Caneca_Colada"] = (-1.05f, .06f, .05f), ["Pote_Sementes"] = (1.1f, .06f, .06f), ["Manta_Bordada"] = (-2.35f, .18f, .14f),
            ["Tampa_Vasilha"] = (2.05f, .13f, .13f), ["Agulha_Osso"] = (-.65f, .09f, .03f), ["Balde"] = (2.7f, .19f, .18f),
            ["Papel_Dobrado"] = (-1.6f, .08f, .07f), ["Caderno_Aberto"] = (1.65f, .15f, .12f)
        };

        internal static (float X, float Z) Half(string model) => (Models[model].HalfX, Models[model].HalfZ);

        /// <param name="has">O caderno tem este registro.</param>
        internal static List<string> Dishes(bool netDone, bool pathLit, bool ribbonSewn, bool pumped, Func<string, bool> has)
        {
            var dishes = new List<string> { "Jarra_Flores" };
            if (netDone || pathLit) dishes.Add("Vela_Mesa");
            if (ribbonSewn) dishes.Add("Toalha_Remendada");
            foreach (string pair in Maura)
            {
                string[] parts = pair.Split(':');
                if (has(parts[0])) dishes.Add(parts[1]);
            }
            // A água de volta ao canal vai à mesa num balde.
            if (pumped) dishes.Add("Balde");
            return dishes;
        }

        /// <summary>Cada objeto no lugar livre mais perto do preferido, sem passar da borda nem se encavalar.</summary>
        /// <param name="tables">Centro de cada mesa no comprimento.</param>
        /// <param name="busy">O que já ocupa o tampo, em x e z.</param>
        internal static List<(string Model, Vector3 Place)> Lay(IEnumerable<string> models, IReadOnlyList<float> tables, IReadOnlyList<Vector2> busy)
        {
            var laid = new List<(string Model, Vector3 Place)>();
            if (tables.Count == 0) return laid;
            float start = tables[0], end = tables[0];
            foreach (float x in tables)
            {
                start = Mathf.Min(start, x);
                end = Mathf.Max(end, x);
            }
            start -= HalfTable;
            end += HalfTable;
            foreach (string model in models)
            {
                var (wanted, halfX, halfZ) = Models[model];
                bool Free(float x, float z)
                {
                    if (x - halfX < start || x + halfX > end) return false;
                    foreach (Vector2 one in busy)
                        if (Mathf.Abs(one.x - x) < halfX + Busy && Mathf.Abs(one.y - z) < halfZ + Busy) return false;
                    foreach (var (other, place) in laid)
                        if (Mathf.Abs(place.x - x) < halfX + Models[other].HalfX + .02f && Mathf.Abs(place.z - z) < halfZ + Models[other].HalfZ + .02f) return false;
                    return true;
                }
                bool Seat()
                {
                    float edge = HalfDepth - halfZ - .02f;
                    for (int step = 0; step < 120; step++)
                    foreach (float side in new[] { 1f, -1f })
                    foreach (float z in new[] { 0f, edge, -edge })
                    {
                        float x = wanted + side * step * .05f;
                        if (!Free(x, z)) continue;
                        laid.Add((model, new Vector3(x, Top, z)));
                        return true;
                    }
                    return false;
                }
                // Sem lugar, o objeto fica de fora em vez de atravessar outro.
                Seat();
            }
            return laid;
        }
    }
}
