using System.Collections;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    // Parado na beira do mar e virado para a água, Nilo atira uma pedra. Vale em qualquer praia e no píer.
    public sealed partial class IslandTouches
    {
        private const float StillSeconds = .9f, Deep = .25f, LookSeconds = .25f;
        private const int MostSkips = 7;

        private Terrain seabed;
        private MissionSpot shore;
        private float sea, stillSince;
        private Vector3 stoodAt;
        private bool facesSea, throwing;
        private int record;

        private void PrepareShore()
        {
            Transform water = Board.Locate("Mar (mesmo da ilha atual)"), ground = Board.Locate("Terreno v3 (heightmap)");
            seabed = ground != null ? ground.GetComponent<Terrain>() : null;
            if (water == null || seabed == null) return;
            sea = water.position.y;
            shore = new MissionSpot(() => Player.position, 1f, () => facesSea && !throwing ? "Atirar uma pedra no mar" : null,
                () => StartCoroutine(Skip())) { Idle = true, Reaching = true };
        }

        private MissionSpot Shore(Vector3 feet, Vector3 forward)
        {
            if (shore == null || throwing) return null;
            if ((feet - stoodAt).sqrMagnitude > .0025f)
            {
                stoodAt = feet;
                stillSince = Time.time;
                facesSea = false;
            }
            if (Time.time - stillSince < StillSeconds) return null;
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + LookSeconds;
                Vector3 way = Way(forward);
                facesSea = feet.y > sea - .5f && feet.y < sea + 3.2f && Water(feet + way * 4.5f) && Water(feet + way * 8f) && Water(feet + way * 14f) &&
                    BuildingReveal.At(feet) == null &&
                    !Physics.Raycast(feet + Vector3.up * Eye, way, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            return facesSea ? shore : null;
        }

        private static Vector3 Way(Vector3 forward)
        {
            forward.y = 0f;
            return forward.sqrMagnitude > .001f ? forward.normalized : Vector3.forward;
        }

        private bool Water(Vector3 place) => seabed.SampleHeight(place) + seabed.transform.position.y < sea - Deep;

        private IEnumerator Skip()
        {
            throwing = true;
            Vector3 way = Way(Player.forward), from = Player.position + Vector3.up * 1.2f + way * .4f;
            Transform stone = Put("Pedra_Redonda", from).transform;
            stone.localScale *= .3f;
            foreach (Collider part in stone.GetComponentsInChildren<Collider>()) Destroy(part);
            MissionBoard.Sound("Item_Pano", .4f);
            // Quase sempre poucos saltos: os muitos têm de ser raros para valer a pena tentar de novo.
            int skips = Mathf.Min(MostSkips, 1 + Mathf.FloorToInt(Mathf.Pow(Random.value, 1.8f) * MostSkips));
            float stride = 4.6f;
            for (int hop = 0; hop <= skips; hop++)
            {
                Vector3 to = from + way * stride;
                to.y = sea;
                float high = hop == 0 ? .3f : .16f * stride, seconds = hop == 0 ? .5f : .14f + stride * .05f;
                for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
                {
                    stone.position = Vector3.Lerp(from, to, t) + Vector3.up * (high * 4f * t * (1f - t));
                    yield return null;
                }
                MissionBurst.Splash(to, hop == skips ? 12 : 6);
                MissionBoard.Sound("Remada", hop == skips ? .5f : .28f, .2f);
                if (!Water(to + way * stride)) skips = hop;
                from = to;
                stride *= .78f;
            }
            Destroy(stone.gameObject);
            string told = skips <= 1 ? "Um salto só, e fundo." : $"{skips} saltos na água.";
            Dialogue.Announce(skips > record && skips > 1 ? told + " É o seu recorde." : told);
            record = Mathf.Max(record, skips);
            throwing = false;
        }
    }
}
