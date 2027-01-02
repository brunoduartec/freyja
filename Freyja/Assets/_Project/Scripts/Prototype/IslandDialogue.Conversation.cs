using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Freyja.Prototype
{
    // Coluna de conversa sobre a vista elevada (spec 215).
    public sealed partial class IslandDialogue
    {
        private enum LineKind { Speech, Observation, Question, Gesture }

        private sealed class ConversationLine
        {
            public LineKind Kind;
            public string Text;
            /// <summary>O que a fala deixou no caderno; nulo, nada.</summary>
            public string Stamp;
            public float AddedAt;
        }

        private const float ColumnMargin = 23f;
        private const float ColumnMaxRight = 331f;
        private const float ColumnMaxShare = 0.345f;
        private const float PortraitWidth = 57f;
        private const float PortraitHeight = 66f;
        private const float PortraitGutter = 65f;
        private const float LineGap = 8f;
        private const float PaddingX = 10f;
        private const float PaddingY = 6f;

        private static readonly Color SpeechPaper = new Color32(241, 224, 189, 255);
        private static readonly Color ObservationPaper = new Color32(219, 230, 230, 255);
        private static readonly Color QuestionInk = new Color32(41, 64, 80, 255);
        private static readonly Color ChoiceInk = new Color32(20, 31, 39, 238);
        private static readonly Color FocusInk = new Color32(53, 89, 108, 255);
        private static readonly Color StampInk = new Color32(138, 59, 38, 255);

        internal readonly DialogueMemory Memory = new();
        private readonly List<ConversationLine> conversationLines = new();
        private readonly HashSet<Topic> askedTopics = new();
        private readonly HashSet<Topic> thisVisit = new();
        private readonly Dictionary<string, Texture2D> portraits = new();
        private int currentExchange;
        private int focusedChoice;
        private Vector2 conversationScroll;
        private bool followLatestLine;
        private GUIStyle lineName, lineText, lineQuestion, lineStamp, choiceText, choiceAsked, choiceNumber, choiceExit;
        private Texture2D columnShade;

        private static float ColumnRight(float width) => Mathf.Min(ColumnMaxRight, width * ColumnMaxShare);

        // Centro da área livre à direita da coluna, em fração da largura da tela.
        private static float ClearScreenCenter
        {
            get
            {
                float scale = Mathf.Min(Screen.width / 900f, Screen.height / 560f);
                float width = Screen.width / Mathf.Max(0.01f, scale);
                return (ColumnRight(width) / width + 1f) * 0.5f;
            }
        }

        private void StartConversationLines()
        {
            conversationLines.Clear();
            thisVisit.Clear();
            conversationScroll = Vector2.zero;
            IslandInput.IgnoreHeldDirection();
            BeginExchange();
            string opening = OpenExchange(speaker);
            bool silent = opening.Length == 0;
            AddLine(silent ? LineKind.Gesture : LineKind.Speech, silent ? ResidentGestures.Waiting[speaker.Name] : opening,
                MeetSpeaker() ? "Rosto anotado no caderno" : null);
            FocusNextTopic();
        }

        private void BeginExchange() => currentExchange = conversationLines.Count;

        private void AddLine(LineKind kind, string text, bool registered) => AddLine(kind, text, !registered ? null :
            kind == LineKind.Observation ? "Registrado no caderno" : "Registrado no caderno · depoimento");

        private void AddLine(LineKind kind, string text, string stamp = null)
        {
            conversationLines.Add(new ConversationLine
            {
                Kind = kind, Text = text, Stamp = stamp, AddedAt = Time.unscaledTime
            });
            followLatestLine = true;
        }

        private void FocusNextTopic()
        {
            int index = 0;
            foreach (var topic in speaker.Topics)
            {
                if (!IsAvailable(topic)) continue;
                if (!askedTopics.Contains(topic))
                {
                    focusedChoice = index;
                    return;
                }
                index++;
            }
            focusedChoice = index + (MannerToNote != null ? 2 : 1); // Encerrar, depois de Anotar e Mostrar.
        }

        private Topic AvailableTopic(int index)
        {
            foreach (var topic in speaker.Topics)
                if (IsAvailable(topic) && index-- == 0) return topic;
            return null;
        }

        private int CountTopics()
        {
            int count = 0;
            foreach (var topic in speaker.Topics)
                if (IsAvailable(topic)) count++;
            return count;
        }

        private void HandleChoiceInput()
        {
            int topics = CountTopics();
            bool manner = MannerToNote != null;
            int show = topics + (manner ? 1 : 0), leave = show + 1, count = show + 2;
            Vector2Int step = IslandInput.Step;
            if (step.y != 0) focusedChoice = (focusedChoice - step.y + count) % count;
            // Mostrar e Encerrar ficam lado a lado.
            else if (step.x != 0 && focusedChoice >= show) focusedChoice = step.x > 0 ? leave : show;
            if (IslandInput.Scroll != 0f) ScrollConversation(IslandInput.Scroll * 420f * Time.unscaledDeltaTime);

            Keyboard keyboard = Keyboard.current;
            for (int i = 0; keyboard != null && i < topics && i < 9; i++)
            {
                KeyControl digit = keyboard[Key.Digit1 + i];
                KeyControl numpad = keyboard[Key.Numpad1 + i];
                if (!digit.wasPressedThisFrame && !numpad.wasPressedThisFrame) continue;
                SelectTopic(AvailableTopic(i));
                return;
            }

            if (!IslandInput.Confirm) return;
            IslandInput.Use();
            if (focusedChoice == leave) ClosePanel();
            else if (focusedChoice == show) OpenEvidencePicker();
            else if (focusedChoice == topics) WriteManner();
            else SelectTopic(AvailableTopic(focusedChoice));
        }

        private static bool Hovered(Rect row) => !IslandInput.GamepadActive && row.Contains(Event.current.mousePosition);

        private void ScrollConversation(float amount)
        {
            followLatestLine = false;
            conversationScroll.y = Mathf.Max(0f, conversationScroll.y + amount);
        }

        private void DrawConversationColumn(float width, float height)
        {
            float text = IslandInterfacePanels.SubtitleScale;
            lineText.fontSize = Mathf.RoundToInt(15f * text);
            lineQuestion.fontSize = choiceText.fontSize = choiceAsked.fontSize = choiceNumber.fontSize =
                Mathf.RoundToInt(14f * text);
            lineName.fontSize = lineStamp.fontSize = Mathf.RoundToInt(11.5f * text);
            choiceExit.fontSize = Mathf.RoundToInt(13f * text);

            float right = ColumnRight(width);
            GUI.DrawTexture(new Rect(0f, 0f, right * 1.3f, height), columnShade);

            float choicesTop = DrawChoices(new Rect(ColumnMargin, 0f, right - ColumnMargin, height - ColumnMargin));
            if (speaker == null || choicesTop < 0f) return;
            DrawLines(new Rect(ColumnMargin, 14f, right - ColumnMargin + 4f, choicesTop - LineGap - 14f));
        }

        // Devolve o topo do bloco, ou -1 quando uma ação alterou a conversa neste evento.
        private float DrawChoices(Rect area)
        {
            const float inset = 5f;
            const float numberWidth = 24f;
            int topics = CountTopics();
            float rowWidth = area.width - inset * 2f;
            float textWidth = rowWidth - numberWidth - 6f;
            float actionHeight = choiceExit.lineHeight + 9f;
            bool manner = MannerToNote != null;
            int show = topics + (manner ? 1 : 0);
            float blockHeight = inset * 2f + actionHeight * (manner ? 2f : 1f) + 5f;
            for (int i = 0; i < topics; i++) blockHeight += ChoiceHeight(AvailableTopic(i), textWidth);

            var block = new Rect(area.x, area.yMax - blockHeight, area.width, blockHeight);
            DrawCard(block, ChoiceInk);
            float y = block.y + inset;
            for (int i = 0; i < topics; i++)
            {
                Topic topic = AvailableTopic(i);
                var row = new Rect(block.x + inset, y, rowWidth, ChoiceHeight(topic, textWidth));
                bool asked = askedTopics.Contains(topic);
                if (!asked && (i == focusedChoice || Hovered(row)))
                    IslandUiArt.Fill(row, FocusInk);
                GUI.Label(new Rect(row.x, row.y, numberWidth, row.height), (i + 1).ToString(), choiceNumber);
                GUI.Label(new Rect(row.x + numberWidth, row.y, textWidth, row.height), topic.Question,
                    asked ? choiceAsked : choiceText);
                if (!asked && GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    SelectTopic(topic);
                    return -1f;
                }
                y += row.height;
            }

            IslandUiArt.Fill(new Rect(block.x + inset, y + 2f, rowWidth, 1f), new Color(0.98f, 0.93f, 0.85f, 0.2f));
            y += 5f;
            if (manner)
            {
                var note = new Rect(block.x + inset, y, rowWidth, actionHeight);
                if (focusedChoice == topics || Hovered(note)) IslandUiArt.Fill(note, FocusInk);
                choiceExit.alignment = TextAnchor.MiddleLeft;
                if (GUI.Button(note, NoteManner, choiceExit))
                {
                    WriteManner();
                    return -1f;
                }
                y += actionHeight;
            }
            var evidence = new Rect(block.x + inset, y, rowWidth * 0.5f, actionHeight);
            var exit = new Rect(evidence.xMax, y, rowWidth * 0.5f, actionHeight);
            if (focusedChoice == show || Hovered(evidence))
                IslandUiArt.Fill(evidence, FocusInk);
            if (focusedChoice == show + 1 || Hovered(exit))
                IslandUiArt.Fill(exit, FocusInk);
            choiceExit.alignment = TextAnchor.MiddleLeft;
            if (GUI.Button(evidence, "Mostrar algo", choiceExit))
            {
                OpenEvidencePicker();
                return -1f;
            }
            choiceExit.alignment = TextAnchor.MiddleRight;
            float keyHeight = choiceExit.lineHeight * .95f, keyWidth = KeyGlyph.Width(IslandInput.Button.Back, keyHeight);
            choiceExit.padding.right = Mathf.RoundToInt(keyWidth + 14f);
            bool leave = GUI.Button(exit, "Encerrar", choiceExit);
            choiceExit.padding.right = 8;
            KeyGlyph.Draw(new Vector2(exit.xMax - 8f - keyWidth, exit.center.y - keyHeight * .5f), keyHeight, IslandInput.Button.Back);
            if (leave)
            {
                ClosePanel();
                return -1f;
            }
            return block.y;
        }

        private float ChoiceHeight(Topic topic, float textWidth) =>
            choiceText.CalcHeight(new GUIContent(topic.Question), textWidth) + 7f;

        private void DrawLines(Rect area)
        {
            float innerWidth = area.width - 4f;
            float contentHeight = 4f;
            int latestSpeech = -1;
            for (int i = 0; i < conversationLines.Count; i++)
            {
                if (conversationLines[i].Kind is LineKind.Speech or LineKind.Gesture) latestSpeech = i;
            }
            for (int i = 0; i < conversationLines.Count; i++)
                contentHeight += LineHeight(conversationLines[i], innerWidth, i == latestSpeech) + LineGap;
            contentHeight -= LineGap;

            float overflow = Mathf.Max(0f, contentHeight - area.height);
            if (Event.current.type == EventType.ScrollWheel && area.Contains(Event.current.mousePosition))
            {
                ScrollConversation(Event.current.delta.y * 14f);
                Event.current.Use();
            }
            if (followLatestLine && Event.current.type == EventType.Repaint)
                conversationScroll.y = Mathf.Lerp(conversationScroll.y, overflow,
                    1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            conversationScroll.y = Mathf.Min(conversationScroll.y, overflow);

            GUI.BeginGroup(area);
            float y = Mathf.Max(0f, area.height - contentHeight) - conversationScroll.y;
            for (int i = 0; i < conversationLines.Count; i++)
            {
                ConversationLine line = conversationLines[i];
                float lineHeight = LineHeight(line, innerWidth, i == latestSpeech);
                if (y + lineHeight > 0f && y < area.height)
                    DrawLine(line, y, innerWidth, i < currentExchange, i == latestSpeech);
                y += lineHeight + LineGap;
            }
            GUI.EndGroup();

            if (overflow <= 1f) return;
            float thumb = Mathf.Max(24f, area.height * area.height / contentHeight);
            float offset = (area.height - thumb) * (conversationScroll.y / overflow);
            IslandUiArt.Fill(new Rect(area.x - 9f, area.y + offset, 2f, thumb), new Color(0.98f, 0.93f, 0.85f, 0.6f));
        }

        private float LineHeight(ConversationLine line, float width, bool portrait)
        {
            float inner = width - PortraitGutter - PaddingX * 2f;
            if (line.Kind == LineKind.Question)
                return lineQuestion.CalcHeight(new GUIContent(line.Text), inner - 22f) + PaddingY * 1.5f;

            float height = PaddingY * 2f + lineName.lineHeight + 2f
                + lineText.CalcHeight(new GUIContent(line.Text), inner);
            if (line.Stamp != null) height += lineStamp.lineHeight + 9f;
            return portrait ? Mathf.Max(height, PortraitHeight) : height;
        }

        private void DrawLine(ConversationLine line, float y, float width, bool past, bool portrait)
        {
            Color previous = GUI.color;
            float shown = Mathf.Clamp01((Time.unscaledTime - line.AddedAt) / 0.2f);
            float light = past ? 0.7f : 1f;
            var tint = new Color(light, light, light, shown);
            GUI.color = IslandUiArt.Tone(tint);
            float height = LineHeight(line, width, portrait);

            if (line.Kind == LineKind.Question)
            {
                var bubble = new Rect(PortraitGutter + 22f, y, width - PortraitGutter - 22f, height);
                DrawCard(bubble, QuestionInk * tint);
                GUI.Label(new Rect(bubble.x + PaddingX, y, bubble.width - PaddingX * 2f, height), line.Text, lineQuestion);
                GUI.color = previous;
                return;
            }

            bool observation = line.Kind == LineKind.Observation;
            var card = new Rect(PortraitGutter, y, width - PortraitGutter, height);
            bool spoken = line.Kind == LineKind.Speech;
            DrawCard(card, (spoken ? SpeechPaper : ObservationPaper) * tint);
            if (!spoken)
                IslandUiArt.Fill(new Rect(card.x, card.y, 3.5f, card.height), IslandUiArt.Blue * tint);

            float x = card.x + PaddingX;
            float inner = card.width - PaddingX * 2f;
            float nameHeight = lineName.lineHeight + 2f;
            GUI.Label(new Rect(x, y + PaddingY - 1f, inner, nameHeight), observation ? "Observação" : speaker.Name, lineName);
            float textHeight = lineText.CalcHeight(new GUIContent(line.Text), inner);
            GUI.Label(new Rect(x, y + PaddingY + nameHeight - 1f, inner, textHeight), line.Text, lineText);
            if (line.Stamp != null)
            {
                float stampY = y + PaddingY + nameHeight + textHeight + 3f;
                IslandUiArt.Fill(new Rect(x, stampY, inner, 1f), new Color(0.25f, 0.38f, 0.46f, 0.5f) * tint);
                GUI.Label(new Rect(x, stampY + 3f, inner, lineStamp.lineHeight + 3f), line.Stamp, lineStamp);
            }

            Texture2D face = portrait ? PortraitOf(speaker) : null;
            if (face != null) DrawPortrait(new Rect(0f, card.y, PortraitWidth, PortraitHeight), face, tint);
            GUI.color = previous;
        }

        private static void DrawCard(Rect rect, Color color)
        {
            IslandUiArt.Fill(new Rect(rect.x + 1.5f, rect.y + 2.5f, rect.width, rect.height),
                new Color(0f, 0f, 0f, 0.38f * color.a));
            IslandUiArt.Fill(rect, color);
        }

        private Texture2D PortraitOf(Resident resident)
        {
            if (!portraits.TryGetValue(resident.Portrait, out Texture2D portrait))
                portraits[resident.Portrait] = portrait = IslandUiArt.Image(resident.Portrait);
            return portrait;
        }

        private void InitializeConversationStyles()
        {
            GUIStyle Label(Color color, TextAnchor alignment = TextAnchor.UpperLeft, bool wrap = true)
            {
                var style = new GUIStyle { font = IslandUiArt.Serif, alignment = alignment, wordWrap = wrap };
                IslandUiArt.SetInk(style, color);
                return style;
            }

            lineText = Label(IslandUiArt.Ink);
            lineName = Label(new Color32(35, 71, 91, 255), TextAnchor.UpperLeft, false);
            lineName.fontStyle = FontStyle.Bold;
            lineStamp = Label(StampInk, TextAnchor.UpperLeft, false);
            lineQuestion = Label(IslandUiArt.Ivory, TextAnchor.MiddleLeft);
            choiceText = Label(IslandUiArt.Ivory, TextAnchor.MiddleLeft);
            choiceAsked = Label(new Color32(169, 179, 181, 255), TextAnchor.MiddleLeft);
            choiceNumber = Label(new Color32(141, 190, 211, 255), TextAnchor.MiddleCenter, false);
            choiceExit = Label(IslandUiArt.Ivory, TextAnchor.MiddleLeft, false);
            choiceExit.padding = new RectOffset(8, 8, 0, 0);

            const int size = 64;
            columnShade = new Texture2D(size, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < size; x++)
                columnShade.SetPixel(x, 0, IslandUiArt.Tone(new Color(0.055f, 0.086f, 0.11f,
                    0.6f * (1f - Mathf.SmoothStep(0f, 1f, x / (size - 1f))))));
            columnShade.Apply(false, true);
        }
    }
}
