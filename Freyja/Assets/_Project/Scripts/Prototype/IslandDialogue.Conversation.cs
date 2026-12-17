using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Freyja.Prototype
{
    // Coluna de conversa sobre a vista elevada (spec 215).
    public sealed partial class IslandDialogue
    {
        private enum LineKind { Speech, Observation, Question }

        private sealed class ConversationLine
        {
            public LineKind Kind;
            public string Text;
            public Resident Speaker;
            public bool Registered;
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

        private readonly List<ConversationLine> conversationLines = new();
        private readonly HashSet<Topic> askedTopics = new();
        private readonly Dictionary<string, Texture2D> portraits = new();
        private readonly List<Texture2D> tonedPortraits = new();
        private int currentExchange;
        private int focusedChoice;
        private Vector2 conversationScroll;
        private bool followLatestLine;
        private GUIStyle lineName, lineText, lineQuestion, lineStamp, choiceText, choiceAsked, choiceNumber, choiceExit;
        private Texture2D columnShade;
        private bool linearProject;

        // No espaço linear a IMGUI sai codificada duas vezes e clareia; compensa só nesta coluna.
        private Color Tone(Color color) => linearProject ? color.linear : color;

        private static float ColumnRight(float width) => Mathf.Min(ColumnMaxRight, width * ColumnMaxShare);

        // Centro da área livre à direita da coluna, em fração da largura da tela.
        internal static float ClearScreenCenter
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
            conversationScroll = Vector2.zero;
            BeginExchange();
            AddLine(LineKind.Speech, speaker.Greeting);
            FocusNextTopic();
        }

        private void BeginExchange() => currentExchange = conversationLines.Count;

        private void AddLine(LineKind kind, string text, bool registered = false)
        {
            conversationLines.Add(new ConversationLine
            {
                Kind = kind, Text = text, Registered = registered, AddedAt = Time.unscaledTime
            });
            followLatestLine = true;
        }

        // Cenas sem controle usam a mesma coluna, com rosto em todas as falas, e cuidam do próprio tempo.
        internal void SayInScene(string name, string portrait, string text)
        {
            BeginExchange();
            AddLine(LineKind.Speech, text);
            conversationLines[^1].Speaker = new Resident(null, name, portrait, null);
        }

        internal void ClearSceneLines()
        {
            conversationLines.Clear();
            conversationScroll = Vector2.zero;
        }

        internal void DrawSceneLines()
        {
            if (conversationLines.Count == 0) return;
            InitializeStyles();
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 900f, Screen.height / 560f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float height = Screen.height / scale;
            float right = ColumnRight(Screen.width / scale);
            ScaleLineFonts();
            GUI.DrawTexture(new Rect(0f, 0f, right * 1.3f, height), columnShade);
            DrawLines(new Rect(ColumnMargin, 14f, right - ColumnMargin + 4f, height - ColumnMargin - 14f));
            GUI.matrix = previous;
        }

        private void ScaleLineFonts()
        {
            float text = IslandInterfacePanels.SubtitleScale;
            lineText.fontSize = Mathf.RoundToInt(15f * text);
            lineName.fontSize = lineStamp.fontSize = Mathf.RoundToInt(11.5f * text);
        }

        private void FocusNextTopic()
        {
            focusedChoice = 0;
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

        private void HandleChoiceInput(Keyboard keyboard)
        {
            int topics = CountTopics();
            int count = topics + 1;
            if (keyboard.downArrowKey.wasPressedThisFrame) focusedChoice = (focusedChoice + 1) % count;
            if (keyboard.upArrowKey.wasPressedThisFrame) focusedChoice = (focusedChoice + count - 1) % count;
            if (keyboard.pageUpKey.wasPressedThisFrame) ScrollConversation(-120f);
            if (keyboard.pageDownKey.wasPressedThisFrame) ScrollConversation(120f);

            for (int i = 0; i < topics && i < 9; i++)
            {
                KeyControl digit = keyboard[Key.Digit1 + i];
                KeyControl numpad = keyboard[Key.Numpad1 + i];
                if (!digit.wasPressedThisFrame && !numpad.wasPressedThisFrame) continue;
                SelectTopic(AvailableTopic(i));
                return;
            }

            if (!keyboard.enterKey.wasPressedThisFrame && !keyboard.numpadEnterKey.wasPressedThisFrame) return;
            if (focusedChoice >= topics) OpenEvidencePicker();
            else SelectTopic(AvailableTopic(focusedChoice));
        }

        private void ScrollConversation(float amount)
        {
            followLatestLine = false;
            conversationScroll.y = Mathf.Max(0f, conversationScroll.y + amount);
        }

        private void DrawConversationColumn(float width, float height)
        {
            float text = IslandInterfacePanels.SubtitleScale;
            ScaleLineFonts();
            lineQuestion.fontSize = choiceText.fontSize = choiceAsked.fontSize = choiceNumber.fontSize =
                Mathf.RoundToInt(14f * text);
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
            float blockHeight = inset * 2f + actionHeight + 5f;
            for (int i = 0; i < topics; i++) blockHeight += ChoiceHeight(AvailableTopic(i), textWidth);

            var block = new Rect(area.x, area.yMax - blockHeight, area.width, blockHeight);
            DrawCard(block, Tone(ChoiceInk));
            float y = block.y + inset;
            for (int i = 0; i < topics; i++)
            {
                Topic topic = AvailableTopic(i);
                var row = new Rect(block.x + inset, y, rowWidth, ChoiceHeight(topic, textWidth));
                if (i == focusedChoice || row.Contains(Event.current.mousePosition))
                    IslandUiArt.Fill(row, Tone(FocusInk));
                GUI.Label(new Rect(row.x, row.y, numberWidth, row.height), (i + 1).ToString(), choiceNumber);
                GUI.Label(new Rect(row.x + numberWidth, row.y, textWidth, row.height), topic.Question,
                    askedTopics.Contains(topic) ? choiceAsked : choiceText);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    SelectTopic(topic);
                    return -1f;
                }
                y += row.height;
            }

            IslandUiArt.Fill(new Rect(block.x + inset, y + 2f, rowWidth, 1f), Tone(new Color(0.98f, 0.93f, 0.85f, 0.2f)));
            y += 5f;
            var evidence = new Rect(block.x + inset, y, rowWidth * 0.5f, actionHeight);
            var exit = new Rect(evidence.xMax, y, rowWidth * 0.5f, actionHeight);
            if (focusedChoice >= topics || evidence.Contains(Event.current.mousePosition))
                IslandUiArt.Fill(evidence, Tone(FocusInk));
            if (exit.Contains(Event.current.mousePosition)) IslandUiArt.Fill(exit, Tone(FocusInk));
            choiceExit.alignment = TextAnchor.MiddleLeft;
            if (GUI.Button(evidence, "Mostrar pista", choiceExit))
            {
                OpenEvidencePicker();
                return -1f;
            }
            choiceExit.alignment = TextAnchor.MiddleRight;
            if (GUI.Button(exit, "Encerrar · Esc", choiceExit))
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
                if (conversationLines[i].Kind == LineKind.Speech) latestSpeech = i;
            }
            for (int i = 0; i < conversationLines.Count; i++)
                contentHeight += LineHeight(conversationLines[i], innerWidth, ShowsFace(i, latestSpeech)) + LineGap;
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
                float lineHeight = LineHeight(line, innerWidth, ShowsFace(i, latestSpeech));
                if (y + lineHeight > 0f && y < area.height)
                    DrawLine(line, y, innerWidth, i < currentExchange, ShowsFace(i, latestSpeech));
                y += lineHeight + LineGap;
            }
            GUI.EndGroup();

            if (overflow <= 1f) return;
            float thumb = Mathf.Max(24f, area.height * area.height / contentHeight);
            float offset = (area.height - thumb) * (conversationScroll.y / overflow);
            IslandUiArt.Fill(new Rect(area.x - 9f, area.y + offset, 2f, thumb), Tone(new Color(0.98f, 0.93f, 0.85f, 0.6f)));
        }

        private bool ShowsFace(int index, int latestSpeech) =>
            index == latestSpeech || conversationLines[index].Speaker != null;

        private float LineHeight(ConversationLine line, float width, bool portrait)
        {
            float inner = width - PortraitGutter - PaddingX * 2f;
            if (line.Kind == LineKind.Question)
                return lineQuestion.CalcHeight(new GUIContent(line.Text), inner - 22f) + PaddingY * 1.5f;

            float height = PaddingY * 2f + lineName.lineHeight + 2f
                + lineText.CalcHeight(new GUIContent(line.Text), inner);
            if (line.Registered) height += lineStamp.lineHeight + 9f;
            return portrait ? Mathf.Max(height, PortraitHeight) : height;
        }

        private void DrawLine(ConversationLine line, float y, float width, bool past, bool portrait)
        {
            Color previous = GUI.color;
            float shown = Mathf.Clamp01((Time.unscaledTime - line.AddedAt) / 0.2f);
            float light = past ? 0.7f : 1f;
            Color tint = Tone(new Color(light, light, light, shown));
            GUI.color = tint;
            float height = LineHeight(line, width, portrait);

            if (line.Kind == LineKind.Question)
            {
                var bubble = new Rect(PortraitGutter + 22f, y, width - PortraitGutter - 22f, height);
                DrawCard(bubble, Tone(QuestionInk) * tint);
                GUI.Label(new Rect(bubble.x + PaddingX, y, bubble.width - PaddingX * 2f, height), line.Text, lineQuestion);
                GUI.color = previous;
                return;
            }

            bool observation = line.Kind == LineKind.Observation;
            var card = new Rect(PortraitGutter, y, width - PortraitGutter, height);
            DrawCard(card, Tone(observation ? ObservationPaper : SpeechPaper) * tint);
            if (observation)
                IslandUiArt.Fill(new Rect(card.x, card.y, 3.5f, card.height), Tone(IslandUiArt.Blue) * tint);

            float x = card.x + PaddingX;
            float inner = card.width - PaddingX * 2f;
            float nameHeight = lineName.lineHeight + 2f;
            GUI.Label(new Rect(x, y + PaddingY - 1f, inner, nameHeight), observation ? "Observação" : (line.Speaker ?? speaker).Name, lineName);
            float textHeight = lineText.CalcHeight(new GUIContent(line.Text), inner);
            GUI.Label(new Rect(x, y + PaddingY + nameHeight - 1f, inner, textHeight), line.Text, lineText);
            if (line.Registered)
            {
                float stampY = y + PaddingY + nameHeight + textHeight + 3f;
                IslandUiArt.Fill(new Rect(x, stampY, inner, 1f), Tone(new Color(0.25f, 0.38f, 0.46f, 0.5f)) * tint);
                GUI.Label(new Rect(x, stampY + 3f, inner, lineStamp.lineHeight + 3f), "Registrado no caderno"
                    + (observation ? string.Empty : " · depoimento"), lineStamp);
            }

            Texture2D face = portrait ? PortraitOf(line.Speaker ?? speaker) : null;
            if (face != null)
            {
                var frame = new Rect(0f, y, PortraitWidth, PortraitHeight);
                DrawCard(frame, Tone(IslandUiArt.Ivory) * tint);
                GUI.DrawTexture(new Rect(frame.x + 2.5f, frame.y + 2.5f, frame.width - 5f, frame.height - 5f),
                    face, ScaleMode.ScaleAndCrop);
            }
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
                portraits[resident.Portrait] = portrait = LoadPortrait(resident.Portrait);
            return portrait;
        }

        private Texture2D LoadPortrait(string resource)
        {
            var source = Resources.Load<Texture2D>("IslandUI/" + resource);
            if (source == null || !linearProject) return source;

            Color[] pixels = source.GetPixels();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Tone(pixels[i]);
            var toned = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            toned.SetPixels(pixels);
            toned.Apply(false, true);
            tonedPortraits.Add(toned);
            return toned;
        }

        private void InitializeConversationStyles()
        {
            linearProject = QualitySettings.activeColorSpace == ColorSpace.Linear;
            GUIStyle Label(Color color, TextAnchor alignment = TextAnchor.UpperLeft, bool wrap = true)
            {
                var style = new GUIStyle { font = IslandUiArt.Serif, alignment = alignment, wordWrap = wrap };
                style.normal.textColor = Tone(color);
                return style;
            }

            lineText = Label(IslandUiArt.Ink);
            lineName = Label(new Color32(52, 94, 115, 255), TextAnchor.UpperLeft, false);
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
                columnShade.SetPixel(x, 0, Tone(new Color(0.055f, 0.086f, 0.11f,
                    0.6f * (1f - Mathf.SmoothStep(0f, 1f, x / (size - 1f))))));
            columnShade.Apply(false, true);
        }
    }
}
