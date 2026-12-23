using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>Caminho do foco entre as opções de uma tela (spec 241), em coordenadas com y para baixo.</summary>
    public sealed class FocusRingTests
    {
        private static readonly Vector2Int Up = Vector2Int.up, Down = Vector2Int.down,
            Left = Vector2Int.left, Right = Vector2Int.right;

        private static readonly Rect[] Menu =
        {
            new(64, 200, 340, 42), new(64, 246, 340, 42), new(64, 292, 340, 42)
        };

        // Fechar, três abas à esquerda, duas à direita, duas entradas na lista e o botão da página direita.
        private static readonly Rect[] Notebook =
        {
            new(649, 22, 89, 30), new(30, 65, 106, 28), new(141, 65, 106, 28), new(252, 65, 106, 28),
            new(410, 65, 106, 28), new(521, 65, 106, 28), new(30, 118, 331, 32), new(30, 190, 331, 32),
            new(410, 406, 331, 32)
        };

        private static readonly bool[] Headers = { true, true, true, true, true, true, false, false, false };

        [Test]
        public void MenuWalksInOrderAndWraps()
        {
            Assert.AreEqual(1, FocusRing.Next(Menu, 0, Down, true));
            Assert.AreEqual(2, FocusRing.Next(Menu, 1, Down, true));
            Assert.AreEqual(0, FocusRing.Next(Menu, 2, Down, true));
            Assert.AreEqual(2, FocusRing.Next(Menu, 0, Up, true));
            Assert.AreEqual(1, FocusRing.Next(Menu, 1, Right, true));
        }

        [Test]
        public void WithoutWrapTheLastOptionHoldsTheFocus() =>
            Assert.AreEqual(2, FocusRing.Next(Menu, 2, Down, false));

        [Test]
        public void TabsFollowTheRowAcrossTheSpine()
        {
            Assert.AreEqual(2, FocusRing.Next(Notebook, 1, Right, false, Headers));
            Assert.AreEqual(4, FocusRing.Next(Notebook, 3, Right, false, Headers));
            Assert.AreEqual(3, FocusRing.Next(Notebook, 4, Left, false, Headers));
        }

        [Test]
        public void EveryNotebookOptionIsReachable()
        {
            var reached = new System.Collections.Generic.HashSet<int> { 1 };
            var open = new System.Collections.Generic.Queue<int>(reached);
            while (open.Count > 0)
            {
                int from = open.Dequeue();
                foreach (Vector2Int step in new[] { Up, Down, Left, Right })
                    if (reached.Add(FocusRing.Next(Notebook, from, step, false, Headers)))
                        open.Enqueue(FocusRing.Next(Notebook, from, step, false, Headers));
            }
            Assert.AreEqual(Notebook.Length, reached.Count);
        }

        [Test]
        public void ListReachesThePageAction()
        {
            Assert.AreEqual(6, FocusRing.Next(Notebook, 1, Down, false, Headers));
            Assert.AreEqual(7, FocusRing.Next(Notebook, 6, Down, false, Headers));
            Assert.AreEqual(8, FocusRing.Next(Notebook, 7, Right, false, Headers));
        }
    }
}
