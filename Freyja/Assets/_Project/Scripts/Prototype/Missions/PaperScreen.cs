using System.Linq;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>Um papel aberto na tela: título, linhas e o que Nilo repara nele.</summary>
    internal sealed class PaperScreen : MissionScreen
    {
        private readonly string heading, remark;
        private readonly string[] lines;

        /// <param name="lines">Com ~ na frente, sai riscada.</param>
        internal PaperScreen(string heading, string remark, params string[] lines)
        {
            this.heading = heading;
            this.remark = remark;
            this.lines = lines;
        }

        internal override void Draw(float width, float height)
        {
            var sheet = new Rect(width * .5f - 270f, 34f, 540f, height - 128f);
            float note = remark != null ? Owner.ScreenTextHeight(remark, sheet.width - 88f, true) + 40f : 26f;
            float gap = (sheet.height - 92f - note - lines.Sum(line => Owner.ScreenTextHeight(line.TrimStart('~'), sheet.width - 88f))) / lines.Length;
            // Papel comprido numa janela baixa: a folha alarga antes de apertar as linhas.
            if (gap < 6f)
            {
                sheet = new Rect(width * .5f - 380f, 22f, 760f, height - 100f);
                note = remark != null ? Owner.ScreenTextHeight(remark, sheet.width - 88f, true) + 30f : 20f;
                gap = (sheet.height - 92f - note - lines.Sum(line => Owner.ScreenTextHeight(line.TrimStart('~'), sheet.width - 88f))) / lines.Length;
            }
            gap = Mathf.Clamp(gap, 0f, 9f);
            Owner.ScreenSheet(width, height, sheet, heading);
            float y = sheet.y + 92f;
            foreach (string line in lines)
            {
                bool struck = line.StartsWith("~");
                y += Owner.ScreenText(new Rect(sheet.x + 44f, y, sheet.width - 88f, 0f), struck ? line[1..] : line, struck: struck) + gap;
            }
            if (remark != null)
            {
                float tall = Owner.ScreenTextHeight(remark, sheet.width - 88f, true);
                Owner.ScreenText(new Rect(sheet.x + 44f, sheet.yMax - tall - 26f, sheet.width - 88f, 0f), remark, small: true);
            }
            Owner.ScreenBack(width, sheet.yMax + 18f);
        }
    }
}
