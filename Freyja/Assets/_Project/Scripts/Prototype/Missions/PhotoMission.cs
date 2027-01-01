using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M03 · A conta de Rita: três fotografias da obra da cisterna. Cada uma tem um lugar na ilha; ali, a imagem antiga
    /// se encaixa na paisagem. A da borda leva à pedra clara e ao papel de dois furos.
    /// </summary>
    internal sealed class PhotoMission : CampaignMission
    {
        internal const string Photos = "Foto", Receipt = "Papel_Dobrado", Holes = "M03_Papel";
        private const string Lead = "M03", Seen = "M03_Visto", Count = "M03_Rita", Hall = "M03_Luana", Back = "M03_Verso";
        internal const string Passage = "M03_Passagem";
        /// <summary>Metade da altura de mundo que a foto mostra.</summary>
        internal const float HalfHeight = 4.6f;
        private const float ZoneRadius = 7.5f, ZoneOffset = 5.6f;

        internal static readonly Vector3 Well = new Vector3(410f, 10.28f, 10.53f), PaleSide = new Vector3(-.42f, 0f, -.91f);
        internal static readonly Vector3[] Views = { new Vector3(400.6f, 17.3f, 32.6f), new Vector3(398.1f, 7f, -4.2f), new Vector3(409.2f, 10.3f, 8.9f) };
        private static readonly Vector3 Archive = new Vector3(413.34f, 7.99f, -9.58f);

        // Rumo de cada marca, visto do ponto certo: telhado, muro, encosta.
        private static readonly float[][] Bearings = { new[] { 215f, 330f, 95f }, new[] { 270f, 30f, 150f }, new[] { 300f, 60f, 180f } };
        internal static readonly string[] Captions =
        {
            "Gente desce pedra por uma escada, de mão em mão.", "Crianças em fila, cada uma com um balde.", "Homens erguem uma borda redonda, pedra por pedra."
        };
        internal static readonly string[] Marks =
        {
            "Marcas: a ponta de uma torre, um muro alto, a queda da encosta.", "Marcas: um telhado com toldo, a beira de pedra da fonte, o largo aberto.",
            "Marcas: um telhado baixo, o muro da escada, a subida da encosta."
        };
        private static readonly string[] Names = { "Foto da escada", "Foto da fila", "Foto da borda" }, Places = { "Escada da horta", "Largo", "Cisterna" };
        private static readonly string[] Changes =
        {
            "A pedra da cisterna descia por esta escada, de mão em mão. Onde havia a fila, hoje passa um caminho.",
            "As crianças faziam fila no largo. Uma mulher enchia os baldes, com um bicho pequeno no ombro.",
            "Os homens assentavam a borda da cisterna. Embaixo faltava uma pedra. Hoje há uma, mais clara que as outras."
        };

        private readonly bool[] matched = new bool[3];
        private Transform pale;
        private GameObject photosOnDesk;
        private int pulls = 3, near = -1, fits;
        private bool pulling;

        internal static string Record(int photo) => "M03_Foto" + photo;
        internal bool Matched(int photo) => matched[photo];
        private int Solved => Array.FindAll(matched, done => done).Length;

        /// <summary>Quais marcas coincidem de onde Nilo está: um bit para telhado, um para muro, um para encosta.</summary>
        internal static int Fits(int photo, Vector3 from)
        {
            if (Mathf.Abs(from.y - Views[photo].y) > 3.5f) return 0;
            int bits = 0;
            for (int i = 0; i < 3; i++)
                if (Flat(from, Views[photo] + Quaternion.Euler(0f, Bearings[photo][i], 0f) * Vector3.forward * ZoneOffset) <= ZoneRadius) bits |= 1 << i;
            return bits;
        }

        internal static string Say(int bits) => bits == 7 ? "Tudo bate!" : bits == 0 ? "Nada bate aqui"
            : "Bate: " + string.Join(", ", new[] { "telhado", "muro", "encosta" }.Where((_, i) => (bits & 1 << i) != 0));

        internal override MissionMeter? Meter => near < 0 ? (MissionMeter?)null
            : new MissionMeter("Item_" + Photos, $"{Names[near]} · {Say(fits)}", share: Ones(fits) / 3f);

        private static int Ones(int bits) => (bits & 1) + (bits >> 1 & 1) + (bits >> 2 & 1);

        protected override void Prepare()
        {
            photosOnDesk = Item(Photos, "Três fotografias antigas", "Pegar as fotografias", Archive, 20f, "Três fotos da obra da cisterna. No verso, um nome.", "Pagina_Folha",
                () => !Dialogue.Has(Photos) && Dialogue.HasEntry(Count), Receive, 1.8f);
            Dialogue.Examinable(Photos, () => Dialogue.OpenScreen(new PhotoScreen(this)));
            Dialogue.Examinable(Receipt, ReadReceipt);
            Spot(() => Player.position, .5f, () => fits == 7 ? "Erguer a foto" : null, Raise, reaching: true);
            pale = Put("Pedra_Clara", Ground(Well + PaleSide * 1.6f) + Vector3.up * .12f - PaleSide * .62f, Mathf.Atan2(PaleSide.x, PaleSide.z) * Mathf.Rad2Deg).transform;
            Spot(Well + PaleSide * .95f + Vector3.up * .2f, 1.7f, () => pulling || pulls <= 0 || fits == 7 ? null : pulls == 3 ? "Examinar a pedra clara" : "Puxar a pedra", Pull, reaching: true)
                .Thing = () => pale;
            PrepareTalk();
        }

        private void PrepareTalk()
        {
            Func<bool> asking = () => Dialogue.KnowsNoticeAuthor || Dialogue.HasEntry("TiraAzul") || Dialogue.HasEntry("BlueRibbon") || Dialogue.HasEntry("M01_Tira") || Dialogue.HasEntry("IvoDeparture") || Dialogue.HasEntry("NextBoat");
            bool UnknownMark() => Dialogue.NoticeRead && !Dialogue.KnowsNoticeAuthor;
            const string mark = "Quem fez essa marca no aviso?";
            Talk("Nuno Pires", mark, IslandDialogue.NoticeReaction, "E05", UnknownMark,
                () => Dialogue.Memory.Once("Nuno Pires", IslandDialogue.NoticeReaction));
            Talk("Luana Batista", mark, IslandDialogue.LuanaReaction, "VistoLuana", UnknownMark,
                () => Dialogue.Memory.Once("Luana Batista", IslandDialogue.LuanaReaction));
            Talk("Nuno Pires", "O que quer dizer o seu visto no aviso?",
                "Tecnicamente? Que o Ivo recebeu. Entreguei de manhã, antes da rede, e marquei a hora. Receber não é concordar. Eu devia ter escrito isso do lado, seu Nilo. Tinha espaço.", Seen, () => Dialogue.KnowsNoticeAuthor);
            Talk("Rita Nogueira", "Você estava na reunião que escolheu Ivo?",
                "Servi vinte e duas xícaras. Pra pegar o café, todo mundo tinha mão. Sobraram duas cheias: a do Ivo e a da Helena. Os dois saíram antes da conta. Se quer ver quem sempre fez conta aqui, a Amélia guarda fotografia de tudo.",
                Count, asking, Follow);
            Talk("Luana Batista", "Como foi a reunião sobre o seu pai?",
                "Perguntaram quem era contra. Ninguém levantou a mão. Nem meu pai. “Então tá aprovado.” Quem disse que mão abaixada é sim? Eu também saí de lá achando que ele tinha concordado.", Hall, asking,
                plain: "Perguntaram quem era contra. Ninguém levantou a mão. Nem meu pai. Eu saí de lá achando que ele tinha concordado.");
            Talk("Amélia Faria", "Tem alguma foto antiga da cisterna?",
                "Da obra da cisterna, só três. Mãos limpas? Então pode levar por uns dias. O ano eu sei. Os lugares, perdi. Se o senhor achar de onde foram tiradas, eu quero por escrito.",
                null, () => !Dialogue.Has(Photos), () =>
                {
                    photosOnDesk.SetActive(false);
                    Dialogue.Give(Photos, "Três fotografias antigas", "Três fotos da obra da cisterna. No verso, um nome.");
                    Receive();
                });
        }

        private void Receive()
        {
            Dialogue.Note(Back, false, "Verso das fotografias", "Salão comunitário", "Três fotos da obra da cisterna. No verso das três, a mesma letra escreveu um nome: Maura.");
            Follow();
        }

        private void Follow()
        {
            string next = Dialogue.Has(Photos) ? Solved == 3 ? pulls > 0 ? "Olhar a pedra clara na borda da cisterna." : null
                    : Solved == 0 ? "Achar na ilha o lugar de cada fotografia. Olhar as marcas na bolsa." : $"Achar o lugar das fotografias que faltam: {3 - Solved}."
                : Dialogue.HasEntry(Count) ? "Amélia guarda fotografias antigas. Elas ficam na mesa ao lado dela, no salão." : null;
            Dialogue.SetLead(Lead, next);
        }

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null
            : !Dialogue.Has(Photos) ? CompanionHints.Make("M03-amelia", CompanionHints.Says("Lara", "A Amélia fica no salão, no largo. Se não estiver, olha a mesa dela. Mão limpa."))
            : !matched[1] ? CompanionHints.Make("M03-fila", CompanionHints.Says("Lara", "Ninguém faz fila de balde por esporte. Onde tem água no meio da vila?")).Toward(Views[1] + Vector3.up)
            : !matched[2] ? CompanionHints.Make("M03-borda", CompanionHints.Says("Breno", "Borda redonda de pedra… é poço. Ou bolo. Tem um lá em cima, passando a oficina.")).Toward(Well)
            : !matched[0] ? CompanionHints.Make("M03-escada", CompanionHints.Says("Lara", "Aquela ponta é a torre da igreja. A escada fica atrás dela, junto da horta."))
            : CompanionHints.Make("M03-pedra", CompanionHints.Says("Breno", "Uma pedra mais clara que as outras. Puxa. Não, você puxa. Eu olho.")).Toward(Well);

        // As fotos

        private void Update()
        {
            near = -1;
            fits = 0;
            if (Solved == 3 || !Dialogue.Has(Photos) || Scenes.Staged || Board.Running) return;
            for (int i = 0; i < 3; i++)
            {
                if (matched[i]) continue;
                int bits = Fits(i, Player.position);
                if (bits == 0 || Ones(bits) <= Ones(fits)) continue;
                near = i;
                fits = bits;
            }
        }

        private void Raise()
        {
            int photo = near;
            if (photo < 0) return;
            MissionBoard.Sound("Foto_Revelar");
            Dialogue.OpenScreen(new OverlayScreen(photo, Changes[photo]) { Closed = () => Place(photo) });
        }

        private void Place(int photo)
        {
            if (matched[photo]) return;
            matched[photo] = true;
            near = -1;
            fits = 0;
            Dialogue.Note(Record(photo), false, Names[photo], Places[photo], Changes[photo]);
            // Quem desceu a pedra e quem ergueu a borda usavam a mesma encosta.
            if (photo != 1 && Dialogue.Note(Passage, false, "Subida da cisterna", "Cisterna",
                    "A pedra da cisterna veio da encosta. A subida ao lado da borda ainda existe: chega à boca da mina sem passar pelo largo."))
                Dialogue.Reveal("Entrada da mina");
            Board.Win(Solved == 3 ? "As três fotografias" : "O lugar da foto", Solved == 3 ? "No verso, o mesmo nome: Maura" : Places[photo], Player.position);
            Follow();
        }

        // A pedra clara

        private void Pull()
        {
            if (pulls == 3 && !matched[2]) Dialogue.Tell("Esta pedra é mais clara. Foi posta depois das outras.");
            StartCoroutine(Drag());
        }

        // Dois puxões curtos, e no último ela sai.
        private static Vector3 Pulled(int left) => left > 0 ? PaleSide * .1f : PaleSide * .55f + Vector3.down * .1f;

        internal override void Capture(SavedPage page)
        {
            for (int i = 0; i < matched.Length; i++) page.Write("foto" + i, matched[i]);
            // O papel só vai para a bolsa quando a pedra para: antes disso, falta um puxão.
            page.Write("puxoes", pulls > 0 || Dialogue.HasEntry(Holes) ? pulls : 1);
        }

        internal override void Restore(SavedPage page)
        {
            for (int i = 0; i < matched.Length; i++) matched[i] = page.Is("foto" + i);
            int left = Mathf.Clamp(page.Count("puxoes", pulls), 0, pulls);
            while (pulls > left) pale.position += Pulled(--pulls);
        }

        private IEnumerator Drag()
        {
            pulling = true;
            pulls--;
            MissionBoard.Sound("Pedra_Solta", .7f);
            Vector3 from = pale.position, to = from + Pulled(pulls);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 3f)
            {
                pale.position = Vector3.Lerp(from, to, t) + Vector3.right * (.02f * Mathf.Sin(t * 30f) * (1f - t));
                yield return null;
            }
            pale.position = to;
            MissionBurst.Dust(to, pulls > 0 ? 6 : 14);
            pulling = false;
            if (pulls > 0) yield break;
            Dialogue.Give(Receipt, "Papel de dois furos", "Um papel dobrado, com dois furos na margem.");
            ReadReceipt();
            Dialogue.Note(Holes, false, "Papel de dois furos", "Cisterna",
                "Atrás da pedra clara havia um recibo com dois furos: a vasilha da casa da água foi recolhida e entregue. Quem assina é um Seixas.");
            Dialogue.Wonder("Por que esconderam o recibo na cisterna?");
            Board.Win("Papel escondido", "Dois furos e o nome dos Seixas", pale.position);
            Follow();
        }

        private void ReadReceipt() => Dialogue.OpenScreen(new PaperScreen("Recibo", "Dois furos na margem. Saiu de um maço de folhas iguais.",
            "Recolhida a vasilha da casa da água.", "Levada fechada, como mandado.", "Assentar pedra nova na borda.", "~Entregue a M.", "Recebeu e assina: Seixas."));

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("M03: fotografias na bolsa", () =>
                {
                    if (Dialogue.Has(Photos)) return;
                    photosOnDesk.SetActive(false);
                    Dialogue.Give(Photos, "Três fotografias antigas", "Três fotos da obra da cisterna.");
                    Receive();
                });
            }
        }
    }

    /// <summary>As três fotos na mão, uma por vez.</summary>
    internal sealed class PhotoScreen : MissionScreen
    {
        private readonly PhotoMission mission;
        private int shown;

        internal PhotoScreen(PhotoMission mission) => this.mission = mission;

        internal override void Draw(float width, float height)
        {
            var sheet = new Rect(width * .5f - 300f, 16f, 600f, height - 84f);
            Owner.ScreenSheet(width, height, sheet, mission.Matched(shown) ? "Lugar encontrado" : $"Fotografia {shown + 1} de 3");
            float tall = sheet.height - 218f, wide = tall * 4f / 3f;
            var photo = new Rect(width * .5f - wide * .5f, sheet.y + 90f, wide, tall);
            Print(photo, shown, 1f);
            float y = photo.yMax + 16f;
            y += Owner.ScreenText(new Rect(sheet.x + 44f, y, sheet.width - 88f, 0f), PhotoMission.Captions[shown]) + 4f;
            Owner.ScreenText(new Rect(sheet.x + 44f, y, sheet.width - 88f, 0f), PhotoMission.Marks[shown], small: true);
            float row = sheet.yMax + 14f;
            Owner.ScreenOption(new Rect(width * .5f - 300f, row, 180f, 34f), "‹  Outra foto", () => Turn(2));
            Owner.ScreenBack(width, row);
            Owner.ScreenOption(new Rect(width * .5f + 120f, row, 180f, 34f), "Outra foto  ›", () => Turn(1));
        }

        internal void Turn(int step)
        {
            shown = (shown + step) % 3;
            MissionBoard.Sound("Pagina_Folha", .5f);
        }

        private static readonly Texture2D[] prints = new Texture2D[3];

        internal static void Print(Rect area, int photo, float alpha)
        {
            if (prints[photo] == null) prints[photo] = Resources.Load<Texture2D>("Missions/Foto_" + photo);
            Color old = GUI.color;
            GUI.color = new Color(.95f, .91f, .82f, alpha);
            GUI.DrawTexture(new Rect(area.x - 8f, area.y - 8f, area.width + 16f, area.height + 16f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            if (prints[photo] != null) GUI.DrawTexture(area, prints[photo], ScaleMode.StretchToFill);
            GUI.color = old;
        }
    }

    /// <summary>A foto antiga sobre a paisagem de hoje, no lugar exato em que foi tirada.</summary>
    internal sealed class OverlayScreen : MissionScreen
    {
        private readonly int photo;
        private readonly string change;
        private readonly float openedAt = Time.unscaledTime;

        internal OverlayScreen(int photo, string change)
        {
            this.photo = photo;
            this.change = change;
        }

        /// <summary>Onde a foto cai na tela, em pixels da tela, com a origem em cima.</summary>
        internal static Rect Frame(int photo, Camera camera)
        {
            Vector3 center = camera.WorldToScreenPoint(CampaignMission.Ground(PhotoMission.Views[photo]) + Vector3.up);
            float tall = PhotoMission.HalfHeight / camera.orthographicSize * camera.pixelHeight, wide = tall * 4f / 3f;
            return new Rect(center.x - wide * .5f, camera.pixelHeight - center.y - tall * .5f, wide, tall);
        }

        internal override void Draw(float width, float height)
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            Rect frame = Frame(photo, camera);
            float scale = width / camera.pixelWidth, age = Time.unscaledTime - openedAt;
            // Entra devagar e depois respira entre ontem e hoje.
            float alpha = age < 1.6f ? Mathf.SmoothStep(0f, 1f, age / 1.6f) : .62f + .38f * Mathf.Cos((age - 1.6f) * 1.3f);
            PhotoScreen.Print(new Rect(frame.x * scale, frame.y * scale, frame.width * scale, frame.height * scale), photo, alpha);
            if (age < 1.2f) return;
            float tall = Owner.ScreenTextHeight(change, 540f) + 36f;
            var note = new Rect(width * .5f - 300f, height - tall - 66f, 600f, tall);
            IslandUiArt.Page(note, false);
            Owner.ScreenText(new Rect(note.x + 36f, note.y + 18f, 540f, 0f), change);
            Owner.ScreenBack(width, note.yMax + 14f, "Guardar a foto");
        }

        internal override bool Back() => Time.unscaledTime - openedAt > 1.2f;
    }
}
