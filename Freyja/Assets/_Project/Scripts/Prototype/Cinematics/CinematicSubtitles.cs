using UnityEngine;

namespace Freyja.Prototype.Cinematics
{
    /// <summary>Legenda das cinematics: nome em azul e fala em marfim, com sombra, no terço inferior.</summary>
    public static class CinematicSubtitles
    {
        private static readonly Color Night = new Color(.003f, .005f, .008f, 1f);
        private static GUIStyle speaker, speech, hint, card;

        /// <param name="lift">Fração da tela que a legenda sobe, para não cobrir a ação do jogador nas cenas ao vivo.</param>
        internal static void Draw(CinematicScript.Line[] lines, float elapsed, float lift = 0f, DialogueMemory memory = null)
        {
            foreach (CinematicScript.Line line in lines)
            {
                if (line.Card) DrawCard(line.Text, elapsed - line.Start, line.Seconds);
                else
                {
                    Draw(line.Speaker, line.Text, elapsed - line.Start, line.Seconds, lift);
                    memory?.Witness(line, elapsed);
                }
            }
        }

        private static void DrawCard(string text, float age, float seconds)
        {
            if (age < 0f || age > seconds) return;
            card ??= new GUIStyle { font = IslandUiArt.Serif, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            card.fontSize = Mathf.RoundToInt(Screen.height * .085f);
            ShadowLabel(new Rect(Screen.width * .08f, Screen.height * .34f, Screen.width * .84f, Screen.height * .3f), text, card,
                IslandUiArt.Ivory, Mathf.Clamp01(age / .5f) * Mathf.Clamp01((seconds - age) / .4f));
        }

        /// <param name="age">Segundos desde o começo da fala.</param>
        public static void Draw(string name, string text, float age, float seconds, float lift = 0f)
        {
            if (age < 0f || age > seconds) return;
            float alpha = Mathf.Clamp01(age / .2f) * Mathf.Clamp01((seconds - age) / .25f);
            float unit = Screen.height / 100f;
            float scale = IslandInterfacePanels.SubtitleScale;
            speaker ??= new GUIStyle { font = IslandUiArt.Serif, alignment = TextAnchor.LowerCenter };
            speech ??= new GUIStyle { font = IslandUiArt.Serif, alignment = TextAnchor.UpperCenter, wordWrap = true };
            speaker.fontSize = Mathf.RoundToInt(unit * 3.6f * scale);
            speech.fontSize = Mathf.RoundToInt(unit * 5.2f * scale);
            float left = Screen.width * .14f, width = Screen.width * .72f, middle = Screen.height * (1f - lift) - unit * 15f * scale;
            ShadowLabel(new Rect(left, middle - unit * 8f, width, unit * 8f), name, speaker, IslandUiArt.Blue, alpha);
            ShadowLabel(new Rect(left, middle, width, unit * 15f * scale), text, speech, IslandUiArt.Ivory, alpha);
        }

        /// <param name="age">Segundos desde o começo da cena.</param>
        public static void DrawSkipHint(float age)
        {
            float visible = Mathf.Clamp01((age - 1.5f) / .6f) * Mathf.Clamp01((6f - age) / .6f) * .95f;
            if (visible <= 0f) return;
            hint ??= new GUIStyle { font = IslandUiArt.Serif, alignment = TextAnchor.LowerRight };
            hint.fontSize = Mathf.RoundToInt(Screen.height * .03f);
            Color ivory = IslandUiArt.Ivory;
            hint.normal.textColor = IslandUiArt.Tone(new Color(ivory.r, ivory.g, ivory.b, visible));
            float margin = Screen.height * .04f;
            const string text = "pular";
            Vector2 size = hint.CalcSize(new GUIContent(text));
            float key = size.y * .95f, gap = key * .3f;
            float left = Screen.width - margin - size.x - gap - KeyGlyph.Width(IslandInput.Button.Skip, key);
            KeyGlyph.Draw(new Vector2(left, Screen.height - margin - (size.y + key) * .5f), key, IslandInput.Button.Skip, visible);
            GUI.Label(new Rect(0f, 0f, Screen.width - margin, Screen.height - margin), text, hint);
        }

        private static void ShadowLabel(Rect area, string text, GUIStyle style, Color color, float alpha)
        {
            float offset = Mathf.Max(1f, Screen.height * .003f);
            style.normal.textColor = IslandUiArt.Tone(new Color(Night.r, Night.g, Night.b, alpha * .85f));
            GUI.Label(new Rect(area.x + offset, area.y + offset, area.width, area.height), text, style);
            style.normal.textColor = IslandUiArt.Tone(new Color(color.r, color.g, color.b, alpha));
            GUI.Label(area, text, style);
        }
    }
}
