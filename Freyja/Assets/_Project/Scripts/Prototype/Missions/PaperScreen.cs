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
            Owner.ScreenSheet(width, height, sheet, heading);
            float y = sheet.y + 92f;
            foreach (string line in lines)
            {
                bool struck = line.StartsWith("~");
                y += Owner.ScreenText(new Rect(sheet.x + 44f, y, sheet.width - 88f, 0f), struck ? line[1..] : line, struck: struck) + 9f;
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
