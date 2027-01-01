using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Freyja.Prototype.Missions
{
    /// <summary>O objeto de perto, onde ele está. O pequeno sobe um palmo e gira; no grande, é o olhar que dá a volta.</summary>
    internal sealed class LookScreen : MissionScreen
    {
        private const float Degrees = 110f, MouseDegrees = .25f, Lift = .2f, HeldTurn = 150f, AroundTurn = 45f;

        private readonly Camera view;
        private readonly Transform thing;
        private readonly bool held;
        private readonly HouseSearch.Look look;
        private readonly Action found;
        private readonly Vector3 rest, center;
        private readonly Quaternion still;
        private readonly float far, yaw;
        private float around, tilt = 32f, turned;
        private bool told;

        internal LookScreen(Transform thing, bool held, Vector3 place, Vector3 player, HouseSearch.Look look, Action found)
        {
            this.thing = thing;
            this.held = held && thing != null;
            this.look = look;
            this.found = found;
            float size = .35f;
            center = place;
            if (thing != null)
            {
                rest = thing.position;
                still = thing.rotation;
                Renderer[] parts = thing.GetComponentsInChildren<Renderer>();
                if (parts.Length > 0)
                {
                    Bounds whole = parts[0].bounds;
                    foreach (Renderer part in parts) whole.Encapsulate(part.bounds);
                    center = whole.center;
                    size = whole.extents.magnitude;
                }
                if (this.held)
                {
                    thing.position += Vector3.up * Lift;
                    center += Vector3.up * Lift;
                }
            }
            far = Mathf.Max(.42f, size * 3f);
            Vector3 way = center - player;
            yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            Camera main = Camera.main;
            view = new GameObject("Olhar de perto — vista").AddComponent<Camera>();
            if (main != null) view.CopyFrom(main);
            view.targetTexture = null;
            view.orthographic = false;
            view.ResetProjectionMatrix();
            view.rect = new Rect(0f, 0f, 1f, 1f);
            view.fieldOfView = 34f;
            view.nearClipPlane = .04f;
            view.farClipPlane = 60f;
            view.depth = (main != null ? main.depth : 0f) + 5f;
            Aim();
            Closed = Dropped;
        }

        private void Aim()
        {
            Quaternion facing = Quaternion.Euler(tilt, yaw + around, 0f);
            view.transform.SetPositionAndRotation(center - facing * Vector3.forward * far, facing);
        }

        internal override void Dropped()
        {
            if (view != null) Object.Destroy(view.gameObject);
            if (thing != null) thing.SetPositionAndRotation(rest, still);
        }

        internal override void Tick()
        {
            if (!told && look.Then == null) Tell();
            Vector2 turn = Vector2.zero;
            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                turn.x += (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f);
                turn.y += (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1f : 0f);
            }
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue() + pad.rightStick.ReadValue();
                if (stick.sqrMagnitude > .04f) turn += stick;
            }
            turn = Vector2.ClampMagnitude(turn, 1f) * (Degrees * Time.unscaledDeltaTime);
            if (Mouse.current != null) turn += Mouse.current.delta.ReadValue() * MouseDegrees;
            if (held)
            {
                thing.RotateAround(center, Vector3.up, -turn.x);
                thing.RotateAround(center, view.transform.right, turn.y);
                turned += turn.magnitude;
            }
            else
            {
                float before = around, leaning = tilt;
                around = Mathf.Clamp(around + turn.x * .6f, -62f, 62f);
                tilt = Mathf.Clamp(tilt + turn.y * .5f, 6f, 68f);
                turned += Mathf.Abs(around - before) + Mathf.Abs(tilt - leaning);
                Aim();
            }
            if (!told && turned >= (held ? HeldTurn : AroundTurn)) Tell();
        }

        private void Tell()
        {
            told = true;
            found();
        }

        internal override void Draw(float width, float height)
        {
            string caption = told && look.Then != null ? look.Then : look.First;
            float tall = Owner.ScreenTextHeight(caption, 520f) + 24f;
            var note = new Rect(width * .5f - 290f, height - tall - 62f, 580f, tall);
            IslandUiArt.Page(note, false);
            Owner.ScreenText(new Rect(note.x + 30f, note.y + 12f, 520f, 0f), caption);
            if (!told)
            {
                const string help = "Vire para ver o outro lado.";
                var tip = new Rect(width * .5f - 150f, 26f, 300f, 40f);
                IslandUiArt.Page(tip, false);
                Owner.ScreenText(new Rect(tip.x + 30f, tip.y + 10f, 240f, 0f), held ? help : "Olhe por outro ângulo.", small: true);
            }
            KeyGlyph.Draw(new Vector2(width * .5f - 11f, height - 46f), 22f, IslandInput.Button.Back);
        }
    }

    /// <summary>Uma folha com o que se lê nela e, no fim, o que Nilo repara.</summary>
    internal abstract class HandScreen : MissionScreen
    {
        protected readonly HouseSearch.Look Look;
        private readonly string heading;
        private readonly Action found;
        protected bool Solved { get; private set; }

        protected HandScreen(string heading, HouseSearch.Look look, Action found)
        {
            this.heading = heading;
            this.found = found;
            Look = look;
        }

        protected void Solve()
        {
            if (Solved) return;
            Solved = true;
            found();
        }

        protected abstract void Sheet(Rect area);

        internal override void Draw(float width, float height)
        {
            var sheet = new Rect(width * .5f - 300f, 28f, 600f, height - 104f);
            Owner.ScreenSheet(width, height, sheet, heading);
            string note = Solved ? Look.Then : Look.First;
            float tall = Owner.ScreenTextHeight(note, sheet.width - 88f) + 22f;
            Sheet(new Rect(sheet.x + 44f, sheet.y + 92f, sheet.width - 88f, sheet.height - 104f - tall));
            Owner.ScreenText(new Rect(sheet.x + 44f, sheet.yMax - tall, sheet.width - 88f, 0f), note);
            Owner.ScreenBack(width, sheet.yMax + 16f);
        }
    }

    /// <summary>Tiras ou folhas fora de ordem: escolher duas troca uma pela outra.</summary>
    internal sealed class OrderScreen : HandScreen
    {
        private readonly int[] order;
        private int picked = -1;

        internal OrderScreen(string heading, HouseSearch.Look look, Action found) : base(heading, look, found) => order = Mixed(look.Pieces.Length);

        /// <summary>Embaralhado sempre do mesmo jeito: as ímpares primeiro, de trás para a frente.</summary>
        internal static int[] Mixed(int count) =>
            Enumerable.Range(0, count).Where(i => i % 2 == 1).Reverse().Concat(Enumerable.Range(0, count).Where(i => i % 2 == 0)).ToArray();

        /// <summary>O que está escrito é que vale: com folhas iguais, qualquer ordem serve.</summary>
        internal static bool Right(IReadOnlyList<int> order, IReadOnlyList<string> pieces) => !order.Where((piece, i) => pieces[piece] != pieces[i]).Any();

        private void Pick(int row)
        {
            if (Solved) return;
            if (picked < 0 || picked == row)
            {
                picked = picked == row ? -1 : row;
                return;
            }
            (order[picked], order[row]) = (order[row], order[picked]);
            picked = -1;
            MissionBoard.Sound("Pagina_Folha", .5f);
            if (Right(order, Look.Pieces)) Solve();
        }

        protected override void Sheet(Rect area)
        {
            float step = Mathf.Min(46f, area.height / order.Length);
            for (int i = 0; i < order.Length; i++)
            {
                int row = i;
                Owner.ScreenOption(new Rect(area.x, area.y + i * step, area.width, step - 6f), Look.Pieces[order[i]], () => Pick(row), row == picked);
            }
        }
    }

    /// <summary>Puxar o fio da rede, nó por nó.</summary>
    internal sealed class ThreadScreen : HandScreen
    {
        private int pulls;

        internal ThreadScreen(string heading, HouseSearch.Look look, Action found) : base(heading, look, found) { }

        private void Pull()
        {
            if (pulls >= Look.Pieces.Length) return;
            pulls++;
            MissionBoard.Sound("Item_Pano", .5f);
            if (pulls == Look.Pieces.Length) Solve();
        }

        protected override void Sheet(Rect area)
        {
            Color old = GUI.color;
            GUI.color = new Color(.45f, .33f, .22f);
            float gap = area.width / (Look.Pieces.Length + 1);
            GUI.DrawTexture(new Rect(area.x, area.y + 9f, gap * (pulls + 1), 3f), Texture2D.whiteTexture);
            for (int i = 0; i < pulls; i++) GUI.DrawTexture(new Rect(area.x + gap * (i + 1) - 6f, area.y + 4f, 13f, 13f), Texture2D.whiteTexture);
            GUI.color = old;
            float y = area.y + 34f;
            for (int i = 0; i < pulls; i++) y += Owner.ScreenText(new Rect(area.x, y, area.width, 0f), Look.Pieces[i]) + 6f;
            if (!Solved) Owner.ScreenOption(new Rect(area.x, Mathf.Min(y + 10f, area.yMax - 38f), 200f, 36f), "Puxar o fio", Pull);
        }
    }

    /// <summary>Folhear: ler a última página é que conta.</summary>
    internal sealed class PagesScreen : HandScreen
    {
        private int page;

        internal PagesScreen(string heading, HouseSearch.Look look, Action found) : base(heading, look, found) { }

        private void Flip(int way)
        {
            int next = Mathf.Clamp(page + way, 0, Look.Pieces.Length - 1);
            if (next == page) return;
            page = next;
            MissionBoard.Sound("Pagina_Folha", .5f);
            if (page == Look.Pieces.Length - 1) Solve();
        }

        protected override void Sheet(Rect area)
        {
            Owner.ScreenText(new Rect(area.x, area.y + 8f, area.width, 0f), Look.Pieces[page]);
            float y = area.yMax - 44f;
            // Sempre as duas, na mesma ordem, para o foco não pular.
            Owner.ScreenOption(new Rect(area.x, y, 210f, 36f), "Virar a página  ›", () => Flip(1));
            Owner.ScreenOption(new Rect(area.x + 230f, y, 210f, 36f), "‹  Voltar uma página", () => Flip(-1));
        }
    }
}
