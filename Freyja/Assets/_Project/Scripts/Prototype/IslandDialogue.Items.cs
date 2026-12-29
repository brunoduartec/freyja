using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // Escolher um item da bolsa, com contorno, e mostrá-lo a quem conversa (spec 245).
    public sealed partial class IslandDialogue
    {
        private const int EdgeSize = 144, EdgeWidth = 4;
        private readonly Dictionary<string, Texture2D> itemEdges = new();

        /// <summary>Mostrar mantém o item na bolsa. Entregar continua sendo uma escolha à parte.</summary>
        private void ShowItem(string id, string name)
        {
            choosingEvidence = false;
            Reply("Item mostrado · " + name, id);
        }

        private void Reply(string shown, string item)
        {
            string answer = ItemReactions.Of(item, speaker.Name, cinematics != null && cinematics.HasPlayed("M04_MesmoPier"));
            string record = ItemReactions.RecordOf(item, speaker.Name);
            bool registered = answer != null && record != null && RegisterEntry(record, EntryKind.Depoimento, speaker.Name, TalkPlace, answer);
            BeginExchange();
            AddLine(LineKind.Question, shown);
            RespondToEvidence(answer, registered, null);
        }

        /// <param name="gesture">O que a pessoa faz se aquilo não lhe diz nada.</param>
        private void RespondToEvidence(string answer, bool registered, string gesture)
        {
            RememberReply(speaker.Name, null);
            if (answer == null)
                AddLine(LineKind.Gesture, gesture ?? ResidentGestures.Waiting[speaker.Name]);
            else if (Memory.Once(speaker.Name, answer) != null)
                AddLine(LineKind.Speech, answer, registered);
            else
                AddLine(LineKind.Observation, "Já conversamos sobre isso.");
        }

        private void DrawItemChoices(float width)
        {
            if (inventory == null || inventory.ItemTypeCount == 0) return;
            InitializeInventoryStyles();
            GUILayout.Label("Na bolsa", paperHeading);
            foreach (var item in inventory.Items)
            {
                string id = item.Key, name = item.Value.Name;
                string note = InventoryCatalog.ById.TryGetValue(id, out InventoryCatalog.Look look) ? look.Description : "";
                float inner = width - 84f;
                float title = recordTitle.CalcHeight(new GUIContent(name), inner), body = recordMeta.CalcHeight(new GUIContent(note), inner);
                Rect row = GUILayoutUtility.GetRect(width, Mathf.Max(68f, title + body + 14f), GUILayout.ExpandWidth(false));
                bool focused = screenFocus.Add(row, () => ShowItem(id, name));
                NotebookArt.Card(row, focused ? BlueInk : CardInk, focused ? 2f : 1f);
                DrawItemImage(new Rect(row.x + 8f, row.center.y - 28f, 56f, 56f), id, focused);
                float y = row.center.y - (title + body) * .5f;
                GUI.Label(new Rect(row.x + 74f, y, inner, title), name, recordTitle);
                GUI.Label(new Rect(row.x + 74f, y + title, inner, body), note, recordMeta);
                GUILayout.Space(8f);
            }
            GUILayout.Label("No caderno", paperHeading);
        }

        /// <summary>O desenho do item; escolhido, com o contorno.</summary>
        private void DrawItemImage(Rect area, string id, bool chosen)
        {
            Texture2D image = ItemImage(id);
            if (image == null) return;
            if (chosen && EdgeOf(id) is Texture2D edge)
            {
                // A folha do contorno tem uma margem a mais em volta do desenho.
                float side = Mathf.Min(area.width, area.height), grown = side * EdgeSize / (EdgeSize - 4f * EdgeWidth);
                Color before = GUI.color;
                GUI.color = BlueInk;
                GUI.DrawTexture(new Rect(area.center.x - grown * .5f, area.center.y - grown * .5f, grown, grown), edge);
                GUI.color = before;
            }
            GUI.DrawTexture(area, image, ScaleMode.ScaleToFit);
        }

        private Texture2D EdgeOf(string id)
        {
            if (itemEdges.TryGetValue(id, out Texture2D edge)) return edge;
            string file = InventoryCatalog.ById.TryGetValue(id, out InventoryCatalog.Look look) ? look.Image : ItemIcon + id;
            var source = Resources.Load<Texture2D>("IslandUI/" + file);
            return itemEdges[id] = source != null ? Edge(source) : null;
        }

        /// <summary>A silhueta do desenho, engordada: por baixo dele, só a borda aparece.</summary>
        private static Texture2D Edge(Texture2D source)
        {
            const int margin = 2 * EdgeWidth, inside = EdgeSize - 2 * margin;
            // Desenho que não é quadrado entra centrado, como o ScaleToFit o mostra.
            float longest = Mathf.Max(source.width, source.height);
            float spanX = source.width / longest, spanY = source.height / longest;
            var solid = new float[EdgeSize * EdgeSize];
            for (int y = 0; y < inside; y++)
            for (int x = 0; x < inside; x++)
            {
                float u = ((x + .5f) / inside - .5f) / spanX + .5f, v = ((y + .5f) / inside - .5f) / spanY + .5f;
                if (u >= 0f && u <= 1f && v >= 0f && v <= 1f)
                    solid[(y + margin) * EdgeSize + x + margin] = source.GetPixelBilinear(u, v).a;
            }
            var pixels = new Color32[solid.Length];
            for (int y = 0; y < EdgeSize; y++)
            for (int x = 0; x < EdgeSize; x++)
            {
                float most = 0f;
                for (int dy = -EdgeWidth; dy <= EdgeWidth; dy++)
                for (int dx = -EdgeWidth; dx <= EdgeWidth; dx++)
                {
                    int px = x + dx, py = y + dy;
                    if (px < 0 || py < 0 || px >= EdgeSize || py >= EdgeSize) continue;
                    float reach = Mathf.Clamp01(EdgeWidth + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                    most = Mathf.Max(most, solid[py * EdgeSize + px] * reach);
                }
                pixels[y * EdgeSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(most * 255f));
            }
            var edge = new Texture2D(EdgeSize, EdgeSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            edge.SetPixels32(pixels);
            edge.Apply(false, true);
            return edge;
        }
    }
}
