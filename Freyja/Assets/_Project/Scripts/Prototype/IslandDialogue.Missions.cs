using System.Collections.Generic;
using Freyja.Prototype.Missions;
using UnityEngine;

namespace Freyja.Prototype
{
    // O que as missões da campanha (spec 243) usam da exploração: agir, conversar, anotar, guardar e abrir telas.
    public sealed partial class IslandDialogue
    {
        private const string ItemIcon = "Item_";
        private readonly Dictionary<string, Texture2D> itemIcons = new();
        private readonly Dictionary<string, System.Action> itemUses = new();
        private MissionSpot nearbySpot;
        private MissionScreen openScreen;

        internal MissionBoard Missions => cinematics != null ? cinematics.Missions : null;
        internal bool ScreenOpen => openScreen != null;

        /// <summary>A primeira leitura do rastro passa à frente da isca.</summary>
        internal bool TaskNearer(Vector3 clue, string id) => nearbySpot?.Label != null && !nearbySpot.Idle &&
            nearbySpot.WinsAgainst(player.position, clue, nearbySpot.Bait && id != null && !HasEntry(id) ? id : null);

        // Uma pessoa mais à frente do que o objeto fica com o botão.
        private MissionSpot FindMissionSpot(bool alone)
        {
            if (Missions == null || !Missions.isActiveAndEnabled) return null;
            MissionSpot spot = Missions.Nearest(player.position, player.forward, ClearInteractionPath, out float cost);
            return spot == null || !alone && !spot.Once && LizardCost(nearby.Anchor.position) < cost ? null : spot;
        }

        /// <summary>Acrescenta um assunto a um morador, antes dos que ele já tem.</summary>
        internal void AddTalk(MissionTalk talk)
        {
            int index = System.Array.FindIndex(residents, resident => resident.Name == talk.Resident);
            if (index < 0)
            {
                Debug.LogError("Morador sem conversa: " + talk.Resident);
                return;
            }
            Resident old = residents[index];
            var topics = new List<Topic>(old.Topics);
            // Depois dos assuntos de missão já postos, para a ordem de leitura ser a de escrita.
            int place = topics.FindLastIndex(topic => topic.FromMission) + 1;
            topics.Insert(place, new Topic(talk.Question, talk.Answer, kind: talk.Observation ? EntryKind.Observação : EntryKind.Depoimento,
                when: talk.When) { Record = talk.Record, Then = talk.Then, Do = talk.Do, Plain = talk.Plain, FromMission = true });
            residents[index] = new Resident(old.Anchor, old.Name, old.Portrait, old.Greeting, topics.ToArray()) { Mood = old.Mood };
        }

        /// <summary>Saudação que muda com a missão; nula, vale a anterior.</summary>
        internal void AddMood(string name, System.Func<string> mood)
        {
            Resident resident = System.Array.Find(residents, r => r.Name == name);
            if (resident == null) return;
            System.Func<string> before = resident.Mood;
            resident.Mood = () => mood() ?? before?.Invoke();
        }

        // Caderno

        internal bool Note(string id, bool testimony, string source, string place, string text) =>
            RegisterEntry(id, testimony ? EntryKind.Depoimento : EntryKind.Observação, source, place, text);

        /// <summary>No epílogo, só este próximo passo continua valendo.</summary>
        internal string OnlyLead { get; set; }

        internal void CloseMissionLeads()
        {
            foreach (string id in leads.ConvertAll(lead => lead.Scene)) CloseLead(id);
        }

        /// <summary>Troca o próximo passo de uma missão; nulo, encerra.</summary>
        internal void SetLead(string id, string text)
        {
            if (OnlyLead != null && id != OnlyLead) text = null;
            if (text != null && leads.Exists(lead => lead.Scene == id && lead.Text == text)) return;
            CloseLead(id);
            AddLead(id, text);
            // O aviso que a missão acabou de dar já conta o que houve.
            if (Time.unscaledTime < explorationNoticeUntil) pendingNotebookNotice = false;
        }

        /// <summary>Uma pergunta na página de hipóteses. Quem responde é o jogador.</summary>
        internal void Wonder(string question)
        {
            if (wondered.Contains(question)) return;
            wondered.Add(question);
            pendingNotebookNotice = true;
        }

        internal bool HasLead(string id) => leads.Exists(lead => lead.Scene == id);
        internal void Reveal(string place) => NamePlace(place);

        // Inventário

        internal int Quantity(string item) => inventory != null ? inventory.GetQuantity(item) : 0;
        internal bool Has(string item) => Quantity(item) > 0;

        /// <summary>Guarda um item e avisa. Durante uma conversa, o aviso espera ela acabar.</summary>
        internal void Give(string item, string name, string notice = null)
        {
            if (inventory != null) inventory.Give(item, name, ItemOrigin);
            Tell(notice ?? "Guardado: " + name);
        }

        internal void Take(string item)
        {
            if (inventory != null) inventory.Remove(item);
        }

        /// <summary>O que "Examinar" faz com um item na bolsa.</summary>
        internal void Examinable(string item, System.Action examine) => itemUses[item] = examine;

        /// <summary>Aviso curto na tela, agora ou ao fim da conversa.</summary>
        internal void Tell(string message)
        {
            pendingNotebookNotice = false;
            NameCited(message);
            if (HasLocalModal) noticeAfterTalk = message;
            else Announce(message);
        }

        private Texture2D IconOf(string item)
        {
            if (itemIcons.TryGetValue(item, out Texture2D icon)) return icon;
            return itemIcons[item] = Resources.Load<Texture2D>("IslandUI/" + ItemIcon + item) != null ? IslandUiArt.Image(ItemIcon + item) : null;
        }

        // Telas de missão: fotos, papéis e encaixes.

        internal void OpenScreen(MissionScreen screen)
        {
            if (screen == null || speaker != null || readingNotebook) return;
            openScreen = screen;
            screen.Focus = screenFocus;
            screen.Owner = this;
            screenFocus.Reset();
            session.SetModalOpen(true);
        }

        internal void CloseScreen()
        {
            if (openScreen == null) return;
            MissionScreen closing = openScreen;
            openScreen = null;
            // Aberta pela bolsa, volta para ela.
            if (readingInventory) RestoreInventoryFocus();
            else
            {
                screenFocus.Reset();
                ClosePanel();
            }
            closing.Closed?.Invoke();
        }

        private void UpdateScreen(bool back)
        {
            if (back && openScreen.Back()) CloseScreen();
            else if (!screenFocus.Tick()) openScreen?.Tick();
        }

        /// <summary>Botão de papel com foco, igual aos do caderno.</summary>
        internal void ScreenOption(Rect area, string label, System.Action choose, bool chosen = false)
        {
            InitializeNotebookStyles();
            PaperOption(area, label, chosen, choose);
        }

        /// <summary>Escurece o jogo e põe a folha com o título.</summary>
        internal void ScreenSheet(float width, float height, Rect sheet, string heading)
        {
            InitializeNotebookStyles();
            Fill(new Rect(0f, 0f, width, height), new Color(.03f, .05f, .065f, .82f));
            IslandUiArt.Page(sheet, false);
            GUI.Label(new Rect(sheet.x + 40f, sheet.y + 28f, sheet.width - 80f, 44f), heading, paperTitle);
            NotebookArt.Thread(sheet.x + 44f, sheet.y + 76f, sheet.width - 88f);
        }

        internal float ScreenTextHeight(string text, float width, bool small = false)
        {
            InitializeNotebookStyles();
            return (small ? paperSmall : paperBody).CalcHeight(new GUIContent(text), width);
        }

        /// <summary>Escreve e devolve a altura usada.</summary>
        internal float ScreenText(Rect area, string text, bool small = false, bool struck = false)
        {
            GUIStyle style = small ? paperSmall : paperBody;
            area.height = style.CalcHeight(new GUIContent(text), area.width);
            GUI.Label(area, text, style);
            if (struck)
                Fill(new Rect(area.x, area.y + style.lineHeight * .55f, Mathf.Min(area.width, style.CalcSize(new GUIContent(text)).x), 2f), PaperInk);
            return area.height;
        }

        internal void ScreenBack(float width, float y, string label = "Voltar")
        {
            var back = new Rect(width * .5f - 90f, y, 180f, 34f);
            ScreenOption(back, "‹  " + label, CloseScreen);
            KeyGlyph.Draw(new Vector2(back.xMax - 10f - KeyGlyph.Width(IslandInput.Button.Back, 22f), back.y + 6f), 22f, IslandInput.Button.Back);
        }

        private void DestroyMissionArt()
        {
            foreach (Texture2D icon in itemIcons.Values) Destroy(icon);
            foreach (Texture2D edge in itemEdges.Values) Destroy(edge);
        }
    }
}
