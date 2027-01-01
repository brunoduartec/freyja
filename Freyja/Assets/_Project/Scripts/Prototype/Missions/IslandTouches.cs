using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Freyja.Audio;
using Freyja.Environment;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// Mexer na ilha sem missão nenhuma: sentar, acender, abrir, balançar, olhar pela luneta. As peças são achadas pelo
    /// nome na cena e cada regra (IslandTouches.Rules) vale para todas as iguais, em qualquer casa. Nada daqui é pista:
    /// pessoas, pistas, itens e missões sempre ficam com o botão primeiro.
    /// </summary>
    public sealed partial class IslandTouches : CampaignMission
    {
        private const float Tall = 2.3f, PostTall = 4.5f, Below = .25f, Eye = 1.35f, Behind = .1f, AtHand = .45f;
        private const string Island = "Ilha v3";

        private sealed class Touch
        {
            internal Rule Rule;
            internal Transform Thing;
            internal Bounds Box;
            internal MissionSpot Spot;
            internal Light Lamp;
            internal VillageNightLights Lights;
            internal bool Busy, Outlined;
            internal int Told;
        }

        private readonly List<Touch> touches = new List<Touch>();
        private readonly List<Touch> shells = new List<Touch>();
        private readonly Dictionary<Light, (VillageNightLights Lights, bool Lit)> forced = new Dictionary<Light, (VillageNightLights, bool)>();
        private PlayerInteractionController seat;
        private HearthFire hearths;
        private AudioSource radio;
        private Transform radioBody;
        private AudioClip purr;
        private Rule pet;
        private float nextLook, nextCats;
        private int cats;

        protected override void Prepare()
        {
            seat = Player.GetComponent<PlayerInteractionController>();
            hearths = FindFirstObjectByType<HearthFire>();
            VillageNightLights[] lights = FindObjectsByType<VillageNightLights>(FindObjectsSortMode.None);
            var byName = new Dictionary<string, Rule>();
            foreach (Rule rule in Rules())
            {
                if (rule.Does == Act.Cat) pet = rule;
                foreach (string name in rule.Names) byName.Add(name, rule);
            }

            var found = new Dictionary<Transform, Rule>();
            foreach (Transform thing in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (byName.TryGetValue(Key(thing.name), out Rule rule) && OnIsland(thing.root.name)) found[thing] = rule;
            foreach (var (thing, rule) in found)
                // O modelo dentro da peça costuma ter o mesmo nome dela.
                if (!Ancestors(thing).Any(above => found.TryGetValue(above, out Rule other) && other == rule)) Add(thing, rule, lights);

            shells.AddRange(touches.Where(touch => touch.Rule.Does == Act.Shell).OrderBy(touch => touch.Box.center.x).ThenBy(touch => touch.Box.center.z));
            PrepareShore();
        }

        // Os gatos nascem depois da cena.
        private void SeekCats()
        {
            if (cats > 0 || Time.time < nextCats) return;
            nextCats = Time.time + 2f;
            foreach (CatWander cat in FindObjectsByType<CatWander>(FindObjectsSortMode.None))
            {
                Add(cat.transform, pet, Array.Empty<VillageNightLights>());
                cats++;
            }
        }

        private static bool OnIsland(string root) => root.StartsWith(Island, StringComparison.Ordinal) || root.StartsWith("Poço", StringComparison.Ordinal) ||
            root.StartsWith("StoneWell", StringComparison.Ordinal) || root.StartsWith("Galinhas", StringComparison.Ordinal);

        private static IEnumerable<Transform> Ancestors(Transform thing)
        {
            for (Transform above = thing.parent; above != null; above = above.parent) yield return above;
        }

        /// <summary>“INT-045_poltrona (2)” e “poltrona_01” são a mesma peça: “poltrona”.</summary>
        internal static string Key(string name)
        {
            int from = 0, to = name.Length;
            if (name.StartsWith("INT-", StringComparison.Ordinal) && name.Length > 8) from = 8;
            while (to > from && (char.IsDigit(name[to - 1]) || name[to - 1] is ' ' or '_' or '(' or ')')) to--;
            return name.Substring(from, to - from).Replace('_', ' ').ToLowerInvariant();
        }

        private void Add(Transform thing, Rule rule, VillageNightLights[] lights)
        {
            if (thing.GetComponentInChildren<Renderer>() == null) return;
            var touch = new Touch { Rule = rule, Thing = thing, Box = TouchMotion.Box(thing), Told = touches.Count, Outlined = !TouchMotion.Fixed(thing) };
            if (rule.Does == Act.Lamp)
            {
                float reach = 2.8f;
                foreach (VillageNightLights group in lights)
                {
                    Light near = group.Nearest(touch.Box.center, reach);
                    if (near == null) continue;
                    reach = Vector3.Distance(near.transform.position, touch.Box.center);
                    touch.Lamp = near;
                    touch.Lights = group;
                }
                if (touch.Lamp == null) touch.Lamp = OwnLight(touch.Box);
            }
            touch.Spot = new MissionSpot(() => Center(touch), rule.Reach, () => Offer(touch), () => Do(touch))
            {
                Idle = true, Reaching = true, Thing = () => touch.Outlined ? touch.Thing : null
            };
            touches.Add(touch);
        }

        private static Vector3 Center(Touch touch) => touch.Rule.Alive ? touch.Thing.position : touch.Box.center;

        private string Offer(Touch touch)
        {
            if (touch.Busy || touch.Thing == null || !touch.Thing.gameObject.activeInHierarchy) return null;
            switch (touch.Rule.Does)
            {
                case Act.Lamp: return Burns(touch) ? "Apagar o lampião" : "Acender o lampião";
                case Act.Radio: return radio != null && radio.isPlaying ? "Desligar o rádio" : "Ligar o rádio";
                case Act.Stove: return hearths != null && hearths.BurnsNear(touch.Box.center, 1.6f) ? "Atiçar o fogo" : "Examinar o fogão";
                case Act.Cat: return "Fazer carinho em " + touch.Thing.name;
                case Act.Sit: return seat != null && !Dialogue.SomeoneAt(Seat(touch, out _), .6f) ? touch.Rule.Label : null;
                default: return touch.Rule.Label;
            }
        }

        /// <summary>O que dá para mexer ao alcance, o mais à frente de Nilo, ou nulo.</summary>
        internal MissionSpot Nearest(Vector3 feet, Vector3 forward)
        {
            Touch best = null;
            float lowest = float.PositiveInfinity;
            foreach (Touch touch in touches)
            {
                Rule rule = touch.Rule;
                Vector3 at;
                if (rule.Alive)
                {
                    if (touch.Thing == null) continue;
                    at = touch.Thing.position;
                    if (Mathf.Abs(at.y - feet.y) > 1f) continue;
                }
                else
                {
                    Bounds box = touch.Box;
                    if (box.min.y > feet.y + (rule.High ? PostTall : Tall) || box.max.y < feet.y - Below) continue;
                    at = new Vector3(Mathf.Clamp(feet.x, box.min.x, box.max.x), box.center.y, Mathf.Clamp(feet.z, box.min.z, box.max.z));
                }
                float far = Flat(at, feet);
                if (far > rule.Reach) continue;
                Vector3 way = at - feet;
                way.y = 0f;
                if (far > AtHand && Vector3.Dot(forward, way / far) < Behind) continue;
                // Dentro da caixa da peça, a direção vem do centro dela.
                float price = PlayerInteractionSelector.ConversationCost(feet, forward, rule.Reach, far > .05f ? at : Center(touch)) + rule.Weight;
                if (price >= lowest || Offer(touch) == null || !Sees(touch, feet, at)) continue;
                best = touch;
                lowest = price;
            }
            return best != null ? best.Spot : Shore(feet, forward);
        }

        private static bool Sees(Touch touch, Vector3 feet, Vector3 at)
        {
            if (!BuildingReveal.SameInterior(feet, new Vector3(at.x, feet.y, at.z))) return false;
            Vector3 eye = feet + Vector3.up * Eye;
            Vector3 target = touch.Rule.Alive ? at + Vector3.up * .3f
                : new Vector3(at.x, Mathf.Clamp(eye.y, touch.Box.min.y, touch.Box.max.y), at.z);
            return !Physics.Linecast(eye, target, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                hit.transform.IsChildOf(touch.Thing) || (hit.point - target).sqrMagnitude < .09f;
        }

        // O que cada toque faz

        private void Do(Touch touch)
        {
            Rule rule = touch.Rule;
            Vector3 place = Center(touch);
            string line = rule.Lines.Length > 0 ? rule.Lines[touch.Told++ % rule.Lines.Length] : null;
            if (rule.Sound != null) MissionBoard.Sound(rule.Sound, rule.Volume);
            if (rule.Move != TouchMotion.Kind.None) StartCoroutine(Move(touch));
            switch (rule.Burst)
            {
                case Puff.Water: MissionBurst.Splash(place, 10); break;
                case Puff.Dust: MissionBurst.Dust(place, 8); break;
                case Puff.Gold: MissionBurst.Sparks(place, 8); break;
            }
            switch (rule.Does)
            {
                case Act.Sit:
                    Vector3 feet = Seat(touch, out Quaternion facing);
                    seat.SitAt(feet, facing);
                    return;
                case Act.Lamp:
                    Toggle(touch);
                    return;
                case Act.Radio:
                    ToggleRadio(touch, ref line);
                    break;
                case Act.Stove:
                    if (hearths != null && hearths.BurnsNear(place, 1.6f))
                    {
                        MissionBoard.Sound("Lampiao_Acender", .6f);
                        MissionBurst.Sparks(place + Vector3.up * .5f, 12);
                        line = "As brasas estalam e o fogo cresce.";
                    }
                    else
                    {
                        MissionBoard.Sound("Item_Metal", .5f);
                        line = "Apagado. As cinzas ainda estão mornas.";
                    }
                    break;
                case Act.Clock:
                    int minute = Mathf.FloorToInt(Clock.Hour * 60f);
                    line = $"O ponteiro marca {minute / 60}h{minute % 60:00}.";
                    break;
                case Act.Cat:
                    touch.Thing.GetComponent<CatWander>().Pet(Player.position, 5f);
                    Purr();
                    MissionBurst.Sparks(place + Vector3.up * .5f, 5);
                    line = touch.Thing.name + line;
                    break;
                case Act.Hens:
                    foreach (Touch hen in touches)
                        if (hen.Rule.Does == Act.Hens && Flat(hen.Thing.position, Player.position) < 6f) hen.Thing.GetComponent<CoopChicken>().Peck(6f);
                    MissionBurst.Sparks(place + Vector3.up * .3f, 10);
                    break;
                case Act.Spyglass:
                    Dialogue.OpenScreen(new SpyglassScreen(Eyepiece(touch), new Vector3(396f, 7f, -5f)));
                    return;
                case Act.Shell:
                    Pick(touch);
                    return;
            }
            if (line != null) Dialogue.Announce(line);
        }

        private IEnumerator Move(Touch touch)
        {
            touch.Busy = true;
            yield return TouchMotion.Play(touch.Thing, touch.Rule.Move, Center(touch) - Player.position);
            touch.Busy = false;
        }

        // Na frente do tubo, para ele não aparecer na própria vista.
        private static Vector3 Eyepiece(Touch touch)
        {
            Vector3 top = touch.Box.center;
            top.y = touch.Box.max.y;
            return top + Vector3.up * .15f;
        }

        // Sentar

        /// <summary>Onde ficam os pés de quem senta: na beira do assento, de costas para o encosto ou para longe do meio do banco.</summary>
        private Vector3 Seat(Touch touch, out Quaternion facing)
        {
            Bounds box = touch.Box;
            Vector3 toNilo = Player.position - box.center, front;
            toNilo.y = 0f;
            bool wide = box.size.x > box.size.z * 1.4f, deep = box.size.z > box.size.x * 1.4f;
            Vector3 back = touch.Thing.forward;
            if (touch.Rule.Backed && Mathf.Abs(back.y) < .3f) front = -back;
            else if (wide) front = new Vector3(0f, 0f, Mathf.Sign(toNilo.z));
            else if (deep) front = new Vector3(Mathf.Sign(toNilo.x), 0f, 0f);
            else front = toNilo.sqrMagnitude > .01f ? toNilo.normalized : -Player.forward;
            front.y = 0f;
            front.Normalize();

            float half = Mathf.Abs(front.x) * box.extents.x + Mathf.Abs(front.z) * box.extents.z;
            Vector3 place = box.center + front * Mathf.Max(0f, half - .03f);
            // Num banco comprido, senta do lado em que chegou.
            if (wide) place.x = Mathf.Clamp(Player.position.x, box.min.x + .35f, box.max.x - .35f);
            else if (deep) place.z = Mathf.Clamp(Player.position.z, box.min.z + .35f, box.max.z - .35f);
            place.y = box.min.y + .01f;
            facing = Quaternion.LookRotation(front);
            return place;
        }

        // Lampiões

        private readonly List<Light> own = new List<Light>();

        private static bool Burns(Touch touch) => touch.Lights != null ? touch.Lights.IsLit(touch.Lamp) : touch.Lamp.enabled;

        // Lampião que a iluminação da vila não acende: ganha uma luz pequena, só de quem mexer nele.
        private Light OwnLight(Bounds box)
        {
            var light = new GameObject("Luz do lampião — Nilo").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.position = box.center;
            light.type = LightType.Point;
            light.color = new Color(1f, .62f, .28f);
            light.intensity = 1.4f;
            light.range = 4.5f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            own.Add(light);
            return light;
        }

        private void Toggle(Touch touch)
        {
            bool lit = !Burns(touch);
            if (touch.Lights == null) touch.Lamp.enabled = lit;
            else
            {
                touch.Lights.Force(touch.Lamp, lit);
                forced[touch.Lamp] = (touch.Lights, lit);
            }
            MissionBoard.Sound("Lampiao_Acender", lit ? .7f : .35f);
            if (lit) MissionBurst.Sparks(touch.Box.center, 6);
        }

        private readonly List<Light> settled = new List<Light>();

        // Quando o relógio chega ao mesmo estado, o lampião volta a ser dele.
        private void SettleLamps()
        {
            // De manhã o óleo acabou.
            if (Clock.Hour >= 6f && Clock.Hour < 6.2f)
                foreach (Light light in own) light.enabled = false;
            if (forced.Count == 0) return;
            settled.Clear();
            foreach (var (lamp, mine) in forced)
                if (mine.Lights.ClockLights(lamp) == mine.Lit) settled.Add(lamp);
            foreach (Light lamp in settled)
            {
                forced[lamp].Lights.Force(lamp, null);
                forced.Remove(lamp);
            }
        }

        // Rádio e ronrom

        private void ToggleRadio(Touch touch, ref string line)
        {
            if (radio == null)
            {
                radioBody = touch.Thing;
                radio = gameObject.AddComponent<AudioSource>();
                radio.playOnAwake = false;
                radio.loop = true;
                radio.clip = FreyjaAudio.Clip("Titulo_SpookyWaltz");
                radio.volume = 0f;
            }
            if (radio.isPlaying)
            {
                radio.Stop();
                line = "Silêncio. O ouvido ainda segue a valsa.";
                return;
            }
            radio.Play();
        }

        private void Purr()
        {
            if (purr == null)
            {
                const int rate = 22050, length = rate * 2;
                var wave = new float[length];
                float low = 0f;
                for (int i = 0; i < length; i++)
                {
                    float t = (float)i / rate, breath = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 1.1f));
                    low += (UnityEngine.Random.Range(-1f, 1f) - low) * .09f;
                    wave[i] = low * breath * Mathf.Pow(.5f + .5f * Mathf.Sin(t * Mathf.PI * 2f * 26f), 3f) * Mathf.Min(1f, (2f - t) * 4f);
                }
                purr = AudioClip.Create("Ronrom", length, 1, rate, false);
                purr.SetData(wave, 0);
            }
            Camera ear = Camera.main;
            if (ear != null) AudioSource.PlayClipAtPoint(purr, ear.transform.position, FreyjaAudio.EffectsVolume);
        }

        private void Update()
        {
            SettleLamps();
            SeekCats();
            if (radio == null || !radio.isPlaying) return;
            float near = Mathf.Clamp01(1f - Vector3.Distance(Player.position, radioBody.position) / 11f);
            float wall = BuildingReveal.Shares(Player.position, radioBody.position) ? 1f : .35f;
            float target = Scenes.Staged ? 0f : near * wall * .38f * FreyjaAudio.MusicVolume;
            radio.volume = Mathf.MoveTowards(radio.volume, target, Time.unscaledDeltaTime);
        }

        // Conchas

        private int Picked => shells.Count(shell => !shell.Thing.gameObject.activeSelf);

        private void Pick(Touch touch)
        {
            touch.Thing.gameObject.SetActive(false);
            MissionBoard.Sound("Pedra_Encaixe", .4f);
            MissionBurst.Sparks(touch.Box.center, 6);
            int count = Picked;
            if (count == shells.Count) Board.Win("Todas as conchas", $"{count} conchas da praia nos bolsos", touch.Box.center);
            else Dialogue.Announce($"Concha {count} de {shells.Count}. {ShellLines[count % ShellLines.Length]}");
        }

        internal override void Capture(SavedPage page)
        {
            for (int i = 0; i < shells.Count; i++) page.Write("concha" + i, !shells[i].Thing.gameObject.activeSelf);
            page.Write("saltos", record);
        }

        internal override void Restore(SavedPage page)
        {
            for (int i = 0; i < shells.Count; i++) shells[i].Thing.gameObject.SetActive(!page.Is("concha" + i));
            record = page.Count("saltos");
            foreach (var (lamp, mine) in forced) mine.Lights.Force(lamp, null);
            forced.Clear();
            foreach (Light light in own) light.enabled = false;
            if (radio != null) radio.Stop();
        }

        private void OnDestroy()
        {
            if (purr != null) Destroy(purr);
        }
    }
}
