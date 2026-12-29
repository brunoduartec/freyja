using UnityEngine;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue
    {
        private sealed class IslandUse
        {
            public readonly string Label;
            public readonly string Notice;
            public readonly Transform Point;
            public readonly Transform Prop;
            public readonly Vector3 Rest;
            public Transform Page;
            public GameObject Water;

            public IslandUse(Transform point, string label, string notice, Vector3 rest)
            {
                Point = point;
                Label = label;
                Notice = notice;
                Rest = rest;
                Prop = new GameObject(label).transform;
                Prop.SetParent(point, false);
                Prop.localPosition = rest;
            }
        }

        private readonly System.Collections.Generic.List<IslandUse> islandUses = new();
        private IslandUse nearbyUse, activeUse, drawing;
        private int drawingDay = -1, useDay;
        private float useStarted;
        private Vector3 useOrigin;
        private int IslandDay => calendar != null ? calendar.CurrentGameTime?.AbsoluteDay ?? 1 : 1;

        public static void MarkDrawingReady()
        {
            var dialogue = FindFirstObjectByType<IslandDialogue>();
            if (dialogue != null) dialogue.drawingDay = dialogue.IslandDay;
        }

        private void Start()
        {
            SetUpHouses();
            var table = Vector3.up * .829f;
            AddUse("Vida_Registro", "Consultar registro", "Entradas e saídas de barcos.", table);
            AddUse("Vida_Mural", "Ler mural", "Aviso de troca de livros no largo.", Vector3.up * 1.45f);
            AddUse("Vida_Livro", "Folhear livro", "Há desenhos de peixes nas margens.", table);
            drawing = AddUse("Vida_Desenho", "Examinar desenho", "O mesmo barco desenhado a lápis.", Vector3.up * .77f);
            if (drawing != null) drawing.Prop.gameObject.SetActive(false);
            AddUse("Vida_Pao", "Manusear pão", "A casca ainda está quente.", Vector3.up * 1.105f);
            AddUse("Vida_Mudas", "Regar mudas", "A água escorre entre as folhas.", new Vector3(.42f, .2f, 0));
        }

        private IslandUse AddUse(string id, string label, string notice, Vector3 rest)
        {
            var point = GameObject.Find(id);
            if (point == null) return null;
            var use = new IslandUse(point.transform, label, notice, rest);
            BuildUseProp(id, use);
            islandUses.Add(use);
            return use;
        }

        private const float UseRange = 1.9f;

        private bool InUseRange(IslandUse use) => use.Prop != null && use.Prop.gameObject.activeInHierarchy &&
            (use.Point.position - player.position).sqrMagnitude <= UseRange * UseRange &&
            ClearInteractionPath(use.Point.position);

        private IslandUse FindNearbyUse()
        {
            IslandUse best = null;
            float score = nearby == null || IsCompanion(nearby) ? float.PositiveInfinity : PlayerInteractionSelector.ConversationCost(
                player.position, player.forward, talkDistance, nearby.Anchor.position);
            foreach (var use in islandUses)
            {
                if (!InUseRange(use)) continue;
                float cost = PlayerInteractionSelector.ConversationCost(player.position, player.forward,
                    UseRange, use.Point.position);
                if (cost >= score) continue;
                best = use;
                score = cost;
            }
            return best;
        }

        private bool BeginUse(IslandUse use)
        {
            if (!InUseRange(use)) return false;
            activeUse = use;
            useStarted = Time.time;
            useOrigin = player.position;
            useDay = IslandDay;
            ShowExplorationNotice(use.Notice);
            return true;
        }

        private void UpdateIslandUses()
        {
            if (drawing?.Prop != null && drawing.Prop.gameObject.activeSelf != (drawingDay == IslandDay))
                drawing.Prop.gameObject.SetActive(drawingDay == IslandDay);

            var use = activeUse;
            if (use == null) return;
            float t = (Time.time - useStarted) / ExplorationNoticeDuration;
            if (!CanExplore || !session.HasFocus || !InUseRange(use) || useDay != IslandDay ||
                (player.position - useOrigin).sqrMagnitude > .09f || t >= 1f)
            {
                EndUse();
                return;
            }

            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) * 5f);
            if (use.Water != null)
            {
                float tilt = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) * 6f - 1f);
                use.Prop.localPosition = use.Rest + Vector3.up * (.67f * lift);
                use.Prop.localRotation = Quaternion.Euler(0, 0, 68f * tilt);
                use.Water.SetActive(tilt > .8f);
            }
            else
            {
                use.Prop.localPosition = use.Rest + new Vector3(0, .22f, .15f) * lift;
                use.Prop.localRotation = Quaternion.Euler(18f * lift, 0, 0);
                if (use.Page != null)
                    use.Page.localRotation = Quaternion.Euler(0, 0, 179f * Mathf.SmoothStep(0, 1, (t - .2f) / .6f));
            }
        }

        private void EndUse()
        {
            var use = activeUse;
            if (use == null) return;
            activeUse = null;
            explorationNoticeUntil = 0;
            if (use.Prop == null) return;
            use.Prop.SetLocalPositionAndRotation(use.Rest, Quaternion.identity);
            if (use.Page != null) use.Page.localRotation = Quaternion.identity;
            if (use.Water != null) use.Water.SetActive(false);
        }
        // Os pontos do Studio ficam no piso. Só os elementos de apresentação se movem.
        private static void BuildUseProp(string id, IslandUse use)
        {
            var prop = use.Prop;
            var ink = new Color32(35, 58, 76, 255);
            var paper = new Color32(248, 225, 173, 255);
            var wood = new Color32(120, 63, 33, 255);
            var blue = new Color32(75, 170, 202, 255);
            var colors = new MaterialPropertyBlock();
            Transform Part(Transform parent, Vector3 at, Vector3 size, Color color,
                PrimitiveType shape = PrimitiveType.Cube)
            {
                var part = GameObject.CreatePrimitive(shape);
                var collider = part.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                part.transform.SetParent(parent, false);
                part.transform.localPosition = at;
                part.transform.localScale = size;
                colors.SetColor("_Color", color);
                part.GetComponent<Renderer>().SetPropertyBlock(colors);
                return part.transform;
            }

            switch (id)
            {
                case "Vida_Pao":
                    Part(prop, Vector3.zero, new Vector3(.47f, .21f, .26f),
                        new Color32(213, 123, 44, 255), PrimitiveType.Sphere);
                    for (int i = -1; i <= 1; i++)
                        Part(prop, new Vector3(i * .1f, .088f, 0), new Vector3(.03f, .035f, .14f),
                            paper, PrimitiveType.Sphere).localRotation = Quaternion.Euler(0, 22, 0);
                    break;
                case "Vida_Mudas":
                    Part(use.Point, new Vector3(-.1f, .09f, 0), new Vector3(.6f, .18f, .45f), wood);
                    for (int i = -1; i <= 1; i++)
                    for (int side = -1; side <= 1; side += 2)
                        Part(use.Point, new Vector3(i * .19f - .1f, .26f, side * .05f),
                            new Vector3(.1f, .24f, .07f), new Color32(104, 163, 65, 255),
                            PrimitiveType.Sphere).localRotation = Quaternion.Euler(side * 36, 0, i * -15);
                    Part(prop, Vector3.zero, new Vector3(.34f, .19f, .34f), ink, PrimitiveType.Cylinder);
                    Part(prop, Vector3.up * .195f, new Vector3(.31f, .008f, .31f), blue, PrimitiveType.Cylinder);
                    use.Water = Part(use.Point, new Vector3(.16f, .56f, 0),
                        new Vector3(.055f, .48f, .055f), blue).gameObject;
                    use.Water.SetActive(false);
                    break;
                case "Vida_Mural":
                    Part(prop, Vector3.zero, new Vector3(.52f, .59f, .018f), paper);
                    for (int i = 0; i < 4; i++)
                        Part(prop, new Vector3(0, .16f - .1f * i, .011f),
                            new Vector3(i == 3 ? .24f : .4f, .026f, .01f), ink);
                    break;
                case "Vida_Desenho":
                    Part(prop, Vector3.zero, new Vector3(.57f, .015f, .45f), paper);
                    Part(prop, Vector3.forward * .09f + Vector3.up * .011f, new Vector3(.36f, .009f, .06f), ink);
                    Part(prop, new Vector3(0, .011f, -.04f), new Vector3(.02f, .009f, .22f), ink);
                    Part(prop, new Vector3(.075f, .011f, -.045f), new Vector3(.115f, .009f, .15f), blue);
                    break;
                default:
                    Part(prop, Vector3.zero, new Vector3(.62f, .055f, .43f), id == "Vida_Livro" ? ink : wood);
                    for (int side = -1; side <= 1; side += 2)
                        Part(prop, new Vector3(.15f * side, .043f, 0), new Vector3(.28f, .035f, .4f), paper);
                    use.Page = new GameObject("Página").transform;
                    use.Page.SetParent(prop, false);
                    use.Page.localPosition = Vector3.up * .072f;
                    Part(use.Page, Vector3.right * .14f, new Vector3(.28f, .01f, .4f), paper);
                    for (int i = -2; i <= 2; i++)
                        Part(use.Page, new Vector3(.14f, .006f, .06f * i), new Vector3(.21f, .003f, .012f), ink);
                    break;
            }
        }
    }
}
