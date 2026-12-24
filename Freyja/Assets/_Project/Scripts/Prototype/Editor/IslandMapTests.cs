using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class IslandMapTests
    {
        [Test]
        public void MapUsesTheSameProjectionAsTheGameCamera()
        {
            var holder = new GameObject("Câmera do teste");
            try
            {
                var camera = holder.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = IslandMapView.Height / 2f;
                camera.aspect = IslandMapView.Width / IslandMapView.Height;
                camera.nearClipPlane = 1f;
                camera.farClipPlane = 600f;
                holder.transform.SetPositionAndRotation(IslandMapView.Middle - IslandMapView.Forward * 250f, IslandMapView.Rotation);

                foreach (var place in new[] { new Vector3(363f, 1.4f, -57f), new Vector3(426f, 23f, 50f), new Vector3(406f, 3f, 95f) })
                {
                    Vector3 expected = camera.WorldToViewportPoint(place);
                    Vector2 actual = IslandMapView.Project(place);
                    Assert.That(actual.x, Is.EqualTo(expected.x).Within(0.001f));
                    Assert.That(actual.y, Is.EqualTo(expected.y).Within(0.001f));
                    Assert.That(actual.x, Is.InRange(0f, 1f));
                    Assert.That(actual.y, Is.InRange(0f, 1f));
                }
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        [TestCase("Mapa_Ilha")]
        [TestCase("Mapa_Ilhota")]
        public void DrawingKeepsTheProportionOfTheView(string drawing)
        {
            var texture = Resources.Load<Texture2D>("IslandUI/" + drawing);
            Assert.That(texture, Is.Not.Null);
            Assert.That((float)texture.width / texture.height, Is.EqualTo(IslandMapView.Width / IslandMapView.Height).Within(0.002f));
        }
    }
}
