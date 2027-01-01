using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Foco de uma tela desenhada por OnGUI (spec 241). Cada opção se apresenta ao ser desenhada, e o foco vai
    /// para a mais próxima na direção pedida. Clique e confirmação guardam a mesma ação, executada em
    /// <see cref="Tick"/>, para a tela nunca mudar no meio do próprio desenho.
    /// </summary>
    public sealed class FocusRing
    {
        private readonly struct Option
        {
            public readonly Action Choose;
            public readonly Action<int> Adjust;

            public Option(Action choose, Action<int> adjust)
            {
                Choose = choose;
                Adjust = adjust;
            }
        }

        private readonly bool wrap;
        private readonly List<Option> options = new();
        private readonly List<Rect> areas = new();
        private readonly List<bool> headers = new();
        private Vector2 lastPointer;
        private Action clicked;
        private int cursor;
        private bool reveal, pointerKnown, pointerMoved;

        internal FocusRing(bool wrap = false) => this.wrap = wrap;

        internal int Focused { get; private set; }

        /// <summary>Um clique espera o próximo <see cref="Tick"/>.</summary>
        internal bool HasClick => clicked != null;

        /// <summary>Quantas vezes o foco mudou de opção, em qualquer tela. O diretor de áudio acompanha.</summary>
        internal static int Moves { get; private set; }

        /// <summary>Recomeça para uma tela nova. A confirmação que a abriu não vale para ela.</summary>
        internal void Reset(int first = 0)
        {
            options.Clear();
            areas.Clear();
            headers.Clear();
            clicked = null;
            Focused = first;
            reveal = true;
            pointerKnown = false;
            IslandInput.IgnoreHeldDirection();
        }

        internal void Focus(int option)
        {
            Focused = option;
            reveal = true;
        }

        /// <summary>A próxima opção a se apresentar neste desenho fica com o foco.</summary>
        internal void FocusNext() => Focus(cursor);

        /// <summary>Chamar no Update enquanto a tela estiver aberta. Verdadeiro quando uma ação foi executada.</summary>
        internal bool Tick()
        {
            if (clicked != null)
            {
                Action action = clicked;
                clicked = null;
                IslandInput.Use();
                action();
                return true;
            }
            if (options.Count == 0) return false;

            Focused = Mathf.Clamp(Focused, 0, options.Count - 1);
            Vector2Int step = IslandInput.Step;
            if (step.x != 0 && options[Focused].Adjust != null)
            {
                options[Focused].Adjust(step.x);
                return true;
            }
            if (step != Vector2Int.zero)
            {
                int next = Next(areas, Focused, step, wrap, headers);
                if (next != Focused)
                {
                    Focused = next;
                    reveal = true;
                    Moves++;
                }
            }
            if (!IslandInput.Confirm || options[Focused].Choose == null) return false;
            IslandInput.Use();
            options[Focused].Choose();
            return true;
        }

        /// <summary>Chamar no começo do desenho da tela, em todo evento de OnGUI.</summary>
        internal void Begin()
        {
            cursor = 0;
            if (Event.current.type != EventType.Repaint) return;
            // O foco só segue o ponteiro quando ele se mexe, para não brigar com as setas.
            Vector2 pointer = Event.current.mousePosition;
            pointerMoved = pointerKnown && (pointer - lastPointer).sqrMagnitude > .01f;
            pointerKnown = true;
            lastPointer = pointer;
            options.Clear();
            areas.Clear();
            headers.Clear();
        }

        /// <summary>Registra uma opção na área dada. Verdadeiro se ela está com o foco.</summary>
        /// <param name="adjust">Recebe -1 ou 1 quando o jogador pede esquerda ou direita sobre a opção.</param>
        /// <param name="header">Abas e fechar: de lado, o foco não sai do cabeçalho nem entra nele.</param>
        /// <param name="clickable">Falso para campos que tratam o próprio clique.</param>
        internal bool Add(Rect area, Action choose, Action<int> adjust = null, bool clickable = true, bool header = false)
        {
            int index = cursor++;
            if (Event.current.type == EventType.Repaint)
            {
                options.Add(new Option(choose, adjust));
                headers.Add(header);
                // Medida a partir do ponteiro, que é o mesmo ponto dentro e fora das áreas com rolagem.
                // GUIToScreenPoint erra ali quando a tela está em escala.
                areas.Add(new Rect(area.position - Event.current.mousePosition, area.size));

                if (pointerMoved && Focused != index && !IslandInput.GamepadActive && area.Contains(Event.current.mousePosition))
                {
                    Focused = index;
                    Moves++;
                }
                if (index == Focused && reveal)
                {
                    reveal = false;
                    GUI.ScrollTo(new Rect(area.x, area.y - 6f, 1f, area.height + 12f));
                }
            }
            if (clickable && choose != null && GUI.Button(area, GUIContent.none, GUIStyle.none))
            {
                Focused = index;
                clicked = choose;
            }
            return index == Focused;
        }

        /// <summary>
        /// Opção mais próxima na direção pedida, com y para baixo. Vizinhas alinhadas
        /// ganham de vizinhas em diagonal. Sem ninguém adiante, fica onde está ou dá a volta.
        /// </summary>
        public static int Next(IReadOnlyList<Rect> areas, int from, Vector2Int step, bool wrap,
            IReadOnlyList<bool> headers = null)
        {
            bool horizontal = step.x != 0;
            int sign = horizontal ? step.x : -step.y;
            int best = from, farthest = from;
            float lowest = float.PositiveInfinity, longest = 1f;
            Rect origin = areas[from];
            for (int i = 0; i < areas.Count; i++)
            {
                if (i == from || (horizontal && headers != null && headers[i] != headers[from])) continue;
                Rect area = areas[i];
                Vector2 offset = area.center - origin.center;
                float ahead = (horizontal ? offset.x : offset.y) * sign;
                float gap = horizontal ? Gap(origin.yMin, origin.yMax, area.yMin, area.yMax)
                    : Gap(origin.xMin, origin.xMax, area.xMin, area.xMax);
                if (ahead < -longest && gap <= 0f)
                {
                    longest = -ahead;
                    farthest = i;
                }
                float edge = horizontal ? Gap(origin.xMin, origin.xMax, area.xMin, area.xMax)
                    : Gap(origin.yMin, origin.yMax, area.yMin, area.yMax);
                if (ahead <= 1f || edge < -1f) continue;
                float aside = Mathf.Abs(horizontal ? offset.y : offset.x);
                float cost = Mathf.Max(0f, edge) + Mathf.Max(0f, gap) * 3f + aside * .15f;
                if (cost >= lowest) continue;
                lowest = cost;
                best = i;
            }
            return best != from || !wrap ? best : farthest;
        }

        // Espaço entre dois intervalos; negativo quando se sobrepõem.
        private static float Gap(float a0, float a1, float b0, float b1) => Mathf.Max(a0, b0) - Mathf.Min(a1, b1);
    }
}
